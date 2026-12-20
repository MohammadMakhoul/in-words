using System.Globalization;

namespace FinancialWords.Core;

public enum WordsLanguage { Arabic, English, French, Spanish }

public sealed record AmountComparison(string Status, string ExpectedText, string? ParsedAmount, string? Difference);

public static partial class AmountFormatter
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Currency, bool), WordParser>
        Parsers = new();

    public static string ToWords(string amount, string currencyCode, WordsLanguage language, bool formal = false) =>
        Format(amount, currencyCode, formal, language == WordsLanguage.Arabic, GetRomance(language));

    public static string? FromWords(string text, string currencyCode, WordsLanguage language)
    {
        ArgumentNullException.ThrowIfNull(text);
        var currency = FindCurrency(currencyCode);
        var romance = GetRomance(language);
        var arabic = language == WordsLanguage.Arabic;
        if (text.Length > 1024)
            return null;

        if (romance is not null)
            return ParseRomance(text, currency, romance);

        var parser = Parsers.GetOrAdd((currency, arabic), key => new WordParser(key.Item1, key.Item2));
        return parser.Parse(text, currencyCode);
    }

    public static AmountComparison Compare(string amount, string text, string currencyCode, WordsLanguage language)
    {
        var expectedText = ToWords(amount, currencyCode, language);
        var expected = decimal.Parse(NormalizeAmount(amount, GetRomance(language) is not null),
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        var parsed = FromWords(text, currencyCode, language);
        if (parsed is null)
            return new("review", expectedText, null, null);

        var actual = decimal.Parse(parsed, CultureInfo.InvariantCulture);
        var difference = Math.Abs(actual - expected);
        var precision = FindCurrency(currencyCode).FractionDigits;
        return new(difference == 0 ? "match" : "mismatch", expectedText, parsed,
            difference.ToString($"F{precision}", CultureInfo.InvariantCulture));
    }

    private static RomanceNumbers? GetRomance(WordsLanguage language) => language switch
    {
        WordsLanguage.Arabic or WordsLanguage.English => null,
        WordsLanguage.French => RomanceNumbers.French,
        WordsLanguage.Spanish => RomanceNumbers.Spanish,
        _ => throw new ArgumentOutOfRangeException(nameof(language))
    };

    private static string? ParseRomance(string text, Currency currency, RomanceNumbers romance)
    {
        var words = string.Join(" ", text.ToLowerInvariant().Replace((char)39, (char)0x2019)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var formal = words.EndsWith(romance.FormalSuffix, StringComparison.Ordinal);
        if (formal)
            words = words[..^romance.FormalSuffix.Length];

        var negative = words.StartsWith(romance.NegativePrefix, StringComparison.Ordinal);
        if (negative)
            words = words[romance.NegativePrefix.Length..];
        if (formal && negative)
            return null;

        var (major, minor) = currency.LocalizedUnits(romance);
        var whole = romance.ParseUnit(words, major);
        if (whole.HasValue)
            return negative && whole == 0 ? null : NumberText(whole.Value, 0, currency.FractionDigits, negative);

        var limit = currency.FractionDigits switch { 0 => 1, 2 => 100, _ => 1000 };
        var join = romance.Conjunction;
        for (var split = words.IndexOf(join, StringComparison.Ordinal); split >= 0;
            split = words.IndexOf(join, split + join.Length, StringComparison.Ordinal))
        {
            if (limit == 1)
                break;
            var fraction = romance.ParseUnit(words[(split + join.Length)..], minor);
            if (fraction is null or 0 || fraction >= limit)
                continue;
            whole = romance.ParseUnit(words[..split], major);
            if (whole.HasValue)
                return NumberText(whole.Value, (int)fraction.Value, currency.FractionDigits, negative);
        }

        return null;
    }

    private static string NumberText(long whole, int fraction, int precision, bool negative)
    {
        var signedWhole = (negative ? "-" : "") + whole.ToString(CultureInfo.InvariantCulture);
        return precision == 0 ? signedWhole
            : signedWhole + "." + fraction.ToString($"D{precision}", CultureInfo.InvariantCulture);
    }

    private sealed class WordParser
    {
        private const string ArabicFormalPrefix = "فقط ";
        private const string ArabicFormalSuffix = " لا غير";
        private const string EnglishFormalSuffix = " only";

        private readonly Currency currency;
        private readonly bool arabic;
        private readonly string separator;
        private readonly Dictionary<string, int> majorGroups;
        private readonly Dictionary<string, int> minorGroups;
        private readonly Dictionary<string, int>[] scales;

        public WordParser(Currency currency, bool arabic)
        {
            this.currency = currency;
            this.arabic = arabic;
            separator = arabic ? " و" : " and ";
            majorGroups = MakeGroups(1000, n => arabic
                ? ArabicNumbers.WithUnit(n, currency.ArabicMajor) : FormatUnit(n, currency.Major));
            minorGroups = currency.FractionDigits == 0 ? new(StringComparer.Ordinal)
                : MakeGroups(currency.FractionDigits == 3 ? 1000 : 100, n => arabic
                ? ArabicNumbers.WithUnit(n, currency.ArabicMinor) : FormatUnit(n, currency.Minor));
            scales = Enumerable.Range(0, 3).Select(CreateScale).ToArray();
        }

        public string? Parse(string text, string currencyCode)
        {
            var original = NormalizeWords(text);
            var words = original;
            var formal = arabic
                ? words.StartsWith(ArabicFormalPrefix, StringComparison.Ordinal)
                    && words.EndsWith(ArabicFormalSuffix, StringComparison.Ordinal)
                : words.EndsWith(EnglishFormalSuffix, StringComparison.Ordinal);

            if (formal)
                words = arabic ? words[ArabicFormalPrefix.Length..^ArabicFormalSuffix.Length]
                    : words[..^EnglishFormalSuffix.Length];

            var negativePrefix = arabic ? "سالب " : "minus ";
            var negative = words.StartsWith(negativePrefix, StringComparison.Ordinal);
            if (negative)
                words = words[negativePrefix.Length..];

            if (!formal || !negative)
            {
                var fullAmount = TryCandidate(words, 0, negative, formal, original, currencyCode);
                if (fullAmount is not null)
                    return fullAmount;

                for (var split = words.IndexOf(separator, StringComparison.Ordinal); split >= 0;
                    split = words.IndexOf(separator, split + separator.Length, StringComparison.Ordinal))
                {
                    if (!minorGroups.TryGetValue(words[(split + separator.Length)..], out var fraction) || fraction == 0)
                        continue;

                    var amount = TryCandidate(words[..split], fraction, negative, formal, original, currencyCode);
                    if (amount is not null)
                        return amount;
                }
            }

            return null;
        }

        private string? TryCandidate(string words, int fraction, bool negative, bool formal, string original,
            string currencyCode)
        {
            var remaining = words;
            long whole = 0;
            long scaleValue = 1_000_000_000;

            for (var scale = scales.Length - 1; scale >= 0; scale--, scaleValue /= 1000)
            {
                if (TakeScale(ref remaining, scales[scale], out var group))
                    whole += group * scaleValue;
            }

            if (majorGroups.TryGetValue(remaining, out var units))
                whole += units;
            else if (!arabic && whole > 0 && remaining == NormalizeWords($"one {currency.Major[1]}"))
                whole++;
            else if (whole == 0 || remaining != NormalizeWords(arabic ? currency.ArabicMajor.Singular : currency.Major[1]))
                return null;

            var amount = NumberText(whole, fraction, currency.FractionDigits, negative);

            return NormalizeWords(Format(amount, currencyCode, formal, arabic)) == original ? amount : null;
        }

        private bool TakeScale(ref string words, Dictionary<string, int> scale, out int group)
        {
            // A scale ends at a word boundary. Arabic can attach the conjunction to the next word.
            for (var end = words.LastIndexOf(' '); end >= 0; end = end == 0 ? -1 : words.LastIndexOf(' ', end - 1))
            {
                if (!scale.TryGetValue(words[..end], out group))
                    continue;

                words = words[(end + 1)..];
                if (arabic && words.StartsWith('و'))
                    words = words[1..];
                return true;
            }

            group = 0;
            return false;
        }

        private Dictionary<string, int> CreateScale(int scale)
        {
            var groups = Enumerable.Range(1, 999).ToDictionary(
                n => NormalizeWords(arabic ? ArabicNumbers.FormatScale(n, scale, constructDual: false)
                    : EnglishNumbers.FormatScale(n, scale)), n => n, StringComparer.Ordinal);

            if (arabic)
                groups.Add(NormalizeWords(ArabicNumbers.FormatScale(2, scale, constructDual: true)), 2);
            return groups;
        }

        private static Dictionary<string, int> MakeGroups(int limit, Func<int, string> format) =>
            Enumerable.Range(0, limit).ToDictionary(n => NormalizeWords(format(n)), n => n, StringComparer.Ordinal);

        private static string NormalizeWords(string words)
        {
            var letters = words.Where(character =>
                CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark && character != 'ـ');
            var clean = new string(letters.ToArray()).ToLowerInvariant().Replace("مائة", "مئة", StringComparison.Ordinal);
            return string.Join(" ", clean.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }
    }
}




