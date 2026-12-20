using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace FinancialWords.Core;

public static partial class AmountFormatter
{
    private static readonly Dictionary<string, Currency> Currencies = LoadCurrencies();
    private const long MaximumWhole = 999_999_999_999;

    public static string ToEnglish(string amount, string currencyCode, bool formal = false) =>
        Format(amount, currencyCode, formal, arabic: false);

    public static string ToArabic(string amount, string currencyCode, bool formal = false) =>
        Format(amount, currencyCode, formal, arabic: true);

    private static string Format(string amount, string currencyCode, bool formal, bool arabic, RomanceNumbers? romance = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(amount);
        var currency = FindCurrency(currencyCode);

        var input = NormalizeAmount(amount, romance is not null);
        var negative = input.StartsWith('-');
        var digits = negative || input.StartsWith('+') ? input[1..] : input;
        if (digits.StartsWith('.'))
            digits = "0" + digits;
        var parts = digits.Split('.', 3);

        if (parts.Length > 2 || parts.Any(part => part.Length == 0 || !part.All(char.IsAsciiDigit)))
            throw new FormatException("Use decimal digits with a period as the decimal separator.");

        if (parts.Length == 2 && parts[1].Length > currency.FractionDigits)
            throw new FormatException($"This currency supports up to {currency.FractionDigits} decimal places.");

        if (!long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var whole)
            || whole > MaximumWhole)
            throw new ArgumentOutOfRangeException(nameof(amount), $"Whole amounts can be at most {MaximumWhole}.");

        var fraction = parts.Length == 2
            ? int.Parse(parts[1].PadRight(currency.FractionDigits, '0'), CultureInfo.InvariantCulture)
            : 0;

        negative = negative && (whole != 0 || fraction != 0);
        if (formal && negative)
            throw new ArgumentOutOfRangeException(nameof(amount), "Formal amounts must be non-negative.");

        if (romance is not null)
        {
            var (major, minor) = currency.LocalizedUnits(romance);
            var localized = romance.FormatUnit(whole, major);
            if (fraction != 0)
                localized += romance.Conjunction + romance.FormatUnit(fraction, minor);
            if (negative)
                localized = romance.NegativePrefix + localized;
            return formal ? localized + romance.FormalSuffix : localized;
        }

        if (arabic)
        {
            var arabicWords = ArabicNumbers.WithUnit(whole, currency.ArabicMajor);
            if (fraction != 0)
                arabicWords += " و" + ArabicNumbers.WithUnit(fraction, currency.ArabicMinor);
            if (negative)
                arabicWords = "سالب " + arabicWords;
            return formal ? $"فقط {arabicWords} لا غير" : arabicWords;
        }

        var words = FormatUnit(whole, currency.Major);
        if (fraction != 0)
            words += " and " + FormatUnit(fraction, currency.Minor);
        if (negative)
            words = "minus " + words;

        return formal ? words + " only" : words;
    }

    public static IReadOnlyList<CurrencyOption> CurrencyOptions { get; } = Array.AsReadOnly(Currencies
        .Select(pair => new CurrencyOption(pair.Key, pair.Value.Label, pair.Value.FractionDigits)).ToArray());

    private static string NormalizeAmount(string amount, bool acceptComma)
    {
        var input = new string(amount.Trim().Select(NormalizeDigit).ToArray());
        return acceptComma ? input.Replace(',', '.') : input;
    }

    private static char NormalizeDigit(char character) => character switch
    {
        >= '٠' and <= '٩' => (char)('0' + character - '٠'),
        >= '۰' and <= '۹' => (char)('0' + character - '۰'),
        '٫' => '.',
        _ => character
    };

    private static string FormatUnit(long value, string[] forms) =>
        $"{EnglishNumbers.Format(value)} {forms[value == 1 ? 0 : 1]}";

    private static Currency FindCurrency(string currencyCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);
        return Currencies.TryGetValue(currencyCode.Trim(), out var currency)
            ? currency
            : throw new ArgumentException("Unsupported currency.", nameof(currencyCode));
    }

    private static Dictionary<string, Currency> LoadCurrencies()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("FinancialWords.Core.currencies.json")
            ?? throw new InvalidOperationException("Currency definitions are missing.");

        var definitions = JsonSerializer.Deserialize<Dictionary<string, Currency>>(
            stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Currency definitions are empty.");

        return new Dictionary<string, Currency>(definitions, StringComparer.OrdinalIgnoreCase);
    }

    private sealed record Currency(int FractionDigits, string[] Major, string[] Minor,
        ArabicUnit ArabicMajor, ArabicUnit ArabicMinor, string Label,
        string[] FrenchMajor, string[] FrenchMinor, string[] SpanishMajor, string[] SpanishMinor)
    {
        public (string[] Major, string[] Minor) LocalizedUnits(RomanceNumbers romance) =>
            romance == RomanceNumbers.French ? (FrenchMajor, FrenchMinor) : (SpanishMajor, SpanishMinor);
    }

    public sealed record CurrencyOption(string Code, string Label, int FractionDigits);
}




