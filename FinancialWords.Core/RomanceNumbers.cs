namespace FinancialWords.Core;

internal sealed class RomanceNumbers
{
    public static readonly RomanceNumbers French = new(true);
    public static readonly RomanceNumbers Spanish = new(false);

    private static readonly string[] FrenchSmall =
        ["zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf",
         "dix", "onze", "douze", "treize", "quatorze", "quinze", "seize"];
    private static readonly string[] FrenchTens = ["", "", "vingt", "trente", "quarante", "cinquante", "soixante"];
    private static readonly string[] SpanishSmall =
        ["cero", "un", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve",
         "diez", "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve",
         "veinte", "veintiún", "veintidós", "veintitrés", "veinticuatro", "veinticinco", "veintiséis",
         "veintisiete", "veintiocho", "veintinueve"];
    private static readonly string[] SpanishTens =
        ["", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa"];
    private static readonly string[] SpanishHundreds =
        ["", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos",
         "setecientos", "ochocientos", "novecientos"];

    private readonly bool french;
    private readonly Lazy<Dictionary<string, int>[]> lookup;

    private RomanceNumbers(bool french)
    {
        this.french = french;
        lookup = new(() => Enumerable.Range(0, french ? 4 : 2).Select(scale =>
            Enumerable.Range(scale == 0 ? 0 : 1, scale == 0 ? 1000 : 999)
                .ToDictionary(n => FormatGroup(n, scale), n => n, StringComparer.Ordinal)).ToArray());
    }

    public string NegativePrefix => french ? "moins " : "menos ";
    public string Conjunction => french ? " et " : " y ";
    public string FormalSuffix => french ? " seulement" : " solamente";
    private bool ElidesBefore(string name) => french && name.StartsWith("euro", StringComparison.Ordinal);

    public string FormatUnit(long number, string[] forms)
    {
        var name = forms[(number == 1 || (french && number == 0)) ? 0 : 1];
        var link = number != 0 && number % 1_000_000 == 0 ? (ElidesBefore(name) ? " d\u2019" : " de ") : " ";
        return Format(number) + link + name;
    }

    public long? ParseUnit(string text, string[] forms)
    {
        foreach (var name in forms.Distinct().OrderByDescending(form => form.Length))
        {
            var elided = " d\u2019" + name;
            var suffix = ElidesBefore(name) && text.EndsWith(elided, StringComparison.Ordinal)
                ? elided : " " + name;
            if (!text.EndsWith(suffix, StringComparison.Ordinal))
                continue;

            var numberWords = text[..^suffix.Length];
            if (numberWords.EndsWith(" de", StringComparison.Ordinal))
                numberWords = numberWords[..^3];

            var number = Parse(numberWords);
            if (number.HasValue && FormatUnit(number.Value, forms) == text)
                return number;
        }
        return null;
    }

    private string Format(long number)
    {
        if (number == 0)
            return FormatGroup(0, 0);

        if (!french && number >= 1_000_000)
        {
            var millions = number / 1_000_000;
            var remainder = number % 1_000_000;
            var prefix = millions == 1 ? "un millón" : Format(millions) + " millones";
            return remainder == 0 ? prefix : prefix + " " + Format(remainder);
        }

        var groups = new Stack<string>();
        for (var scale = 0; number > 0; scale++, number /= 1000)
        {
            var group = (int)(number % 1000);
            if (group > 0)
                groups.Push(FormatGroup(group, scale));
        }
        return string.Join(" ", groups);
    }

    private long? Parse(string words)
    {
        if (!french)
        {
            const string singular = "un millón";
            const string plural = " millones";
            if (words == singular || words.StartsWith(singular + " ", StringComparison.Ordinal))
                return ParseSpanishRemainder(1, words[singular.Length..].TrimStart());

            var end = words.IndexOf(plural, StringComparison.Ordinal);
            if (end >= 0)
            {
                var millions = Parse(words[..end]);
                if (millions is null or < 2 or > 999_999)
                    return null;
                return ParseSpanishRemainder(millions.Value, words[(end + plural.Length)..].TrimStart());
            }
        }

        long total = 0;
        long magnitude = french ? 1_000_000_000 : 1000;
        var groups = lookup.Value;
        for (var scale = french ? 3 : 1; scale > 0; scale--, magnitude /= 1000)
        {
            // Take the longest valid group, including compound scales such as "mil millones".
            for (var end = words.Length; end >= 0; end = end == 0 ? -1 : words.LastIndexOf(' ', end - 1))
            {
                if (!groups[scale].TryGetValue(words[..end], out var part))
                    continue;
                total += part * magnitude;
                words = end == words.Length ? "" : words[(end + 1)..];
                break;
            }
        }

        if (words.Length == 0)
            return total;
        return groups[0].TryGetValue(words, out var units) ? total + units : null;
    }

    private long? ParseSpanishRemainder(long millions, string rest)
    {
        var remainder = rest.Length == 0 ? 0 : Parse(rest);
        return remainder is >= 0 and < 1_000_000 ? millions * 1_000_000 + remainder : null;
    }

    private string FormatGroup(int value, int scale)
    {
        var words = french ? FrenchGroup(value, scale == 1) : SpanishGroup(value);
        return (french, scale, value) switch
        {
            (_, 0, _) => words,
            (_, 1, 1) => french ? "mille" : "mil",
            (true, 1, _) => words + " mille",
            (true, 2, 1) => "un million",
            (true, 2, _) => words + " millions",
            (true, 3, 1) => "un milliard",
            (true, 3, _) => words + " milliards",
            _ => words + " mil"
        };
    }

    private static string FrenchGroup(int value, bool beforeMille)
    {
        if (value < 100)
            return FrenchBelowHundred(value, beforeMille);

        var hundreds = value / 100;
        var remainder = value % 100;
        var prefix = hundreds == 1 ? "cent" : FrenchSmall[hundreds] + " cent";
        if (remainder > 0)
            return prefix + " " + FrenchBelowHundred(remainder, beforeMille);
        return hundreds > 1 && !beforeMille ? prefix + "s" : prefix;
    }

    private static string FrenchBelowHundred(int value, bool beforeMille)
    {
        if (value < 17)
            return FrenchSmall[value];
        if (value < 20)
            return "dix-" + FrenchSmall[value - 10];
        if (value >= 80)
            return value == 80 ? (beforeMille ? "quatre-vingt" : "quatre-vingts")
                : "quatre-vingt-" + FrenchBelowHundred(value - 80, beforeMille);

        var tens = FrenchTens[Math.Min(value / 10, 6)];
        var remainder = value >= 70 ? value - 60 : value % 10;
        return remainder switch
        {
            0 => tens,
            1 or 11 => tens + " et " + FrenchSmall[remainder],
            _ => tens + "-" + FrenchBelowHundred(remainder, beforeMille)
        };
    }

    private static string SpanishGroup(int value)
    {
        if (value < 30)
            return SpanishSmall[value];
        if (value < 100)
        {
            var tens = SpanishTens[value / 10];
            return value % 10 == 0 ? tens : tens + " y " + SpanishSmall[value % 10];
        }
        if (value == 100)
            return "cien";

        var hundreds = SpanishHundreds[value / 100];
        return value % 100 == 0 ? hundreds : hundreds + " " + SpanishGroup(value % 100);
    }
}



