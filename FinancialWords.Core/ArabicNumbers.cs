namespace FinancialWords.Core;

internal static class ArabicNumbers
{
    private static readonly string[] Masculine =
        ["", "واحد", "اثنان", "ثلاثة", "أربعة", "خمسة", "ستة", "سبعة", "ثمانية", "تسعة"];

    private static readonly string[] Feminine =
        ["", "واحدة", "اثنتان", "ثلاث", "أربع", "خمس", "ست", "سبع", "ثماني", "تسع"];

    private static readonly string[] Tens =
        ["", "", "عشرون", "ثلاثون", "أربعون", "خمسون", "ستون", "سبعون", "ثمانون", "تسعون"];

    private static readonly string[] Hundreds =
        ["", "مئة", "مئتان", "ثلاثمئة", "أربعمئة", "خمسمئة", "ستمئة", "سبعمئة", "ثمانمئة", "تسعمئة"];

    public static string WithUnit(long value, ArabicUnit unit)
    {
        if (value == 0)
            return $"صفر {unit.Singular}";

        var groups = new Stack<string>();
        var remainder = (int)(value % 1000);
        if (remainder != 0)
            groups.Push(WithGroupUnit(remainder, unit));

        value /= 1000;
        for (var scale = 0; value > 0; scale++, value /= 1000)
        {
            var group = (int)(value % 1000);
            if (group != 0)
                groups.Push(FormatScale(group, scale, remainder == 0 && groups.Count == 0));
        }

        var words = string.Join(" و", groups);
        if (remainder != 0)
            return words;

        return $"{words} {unit.Singular}";
    }

    internal static string FormatScale(int group, int scale, bool constructDual)
    {
        var unit = Scales[scale];
        return group switch
        {
            1 => unit.Singular,
            2 when constructDual => unit.Dual[..^1],
            _ => WithGroupUnit(group, unit)
        };
    }

    private static string WithGroupUnit(int value, ArabicUnit unit)
    {
        var remainder = value % 100;
        var hundreds = Hundreds[value / 100];

        if (remainder == 0)
        {
            if (value == 200)
                hundreds = "مئتا";
            return $"{hundreds} {unit.Singular}";
        }

        var ending = remainder switch
        {
            1 => $"{unit.Singular} {(unit.Feminine ? "واحدة" : "واحد")}",
            2 => unit.Dual,
            <= 10 => $"{BelowHundred(remainder, unit.Feminine)} {unit.Plural}",
            _ => $"{BelowHundred(remainder, unit.Feminine)} {unit.Accusative}"
        };
        return hundreds.Length == 0 ? ending : $"{hundreds} و{ending}";
    }

    private static string BelowHundred(int value, bool feminine)
    {
        var ones = feminine ? Feminine : Masculine;
        if (value < 10)
            return ones[value];
        if (value == 10)
            return feminine ? "عشر" : "عشرة";
        if (value < 20)
        {
            var teenUnit = value switch
            {
                11 => feminine ? "إحدى" : "أحد",
                12 => feminine ? "اثنتا" : "اثنا",
                18 when feminine => "ثماني",
                _ => ones[value % 10]
            };
            return $"{teenUnit} {(feminine ? "عشرة" : "عشر")}";
        }

        var tens = Tens[value / 10];
        return value % 10 == 0 ? tens : $"{ones[value % 10]} و{tens}";
    }

    private static readonly ArabicUnit[] Scales =
    [
        new("ألف", "ألفان", "آلاف", "ألفًا", false),
        new("مليون", "مليونان", "ملايين", "مليونًا", false),
        new("مليار", "ملياران", "مليارات", "مليارًا", false)
    ];
}

internal sealed record ArabicUnit(string Singular, string Dual, string Plural, string Accusative, bool Feminine);


