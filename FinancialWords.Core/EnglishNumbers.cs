namespace FinancialWords.Core;

internal static class EnglishNumbers
{
    private static readonly string[] Small =
    [
        "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
        "ten", "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen",
        "seventeen", "eighteen", "nineteen"
    ];

    private static readonly string[] Tens =
        ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];

    private static readonly string[] Scales = ["", "thousand", "million", "billion"];

    public static string Format(long value)
    {
        if (value == 0)
            return Small[0];

        var groups = new Stack<string>();
        for (var scale = 0; value > 0; scale++, value /= 1000)
        {
            var group = (int)(value % 1000);
            if (group == 0)
                continue;

            groups.Push(scale == 0 ? FormatGroup(group) : FormatScale(group, scale - 1));
        }

        return string.Join(" ", groups);
    }

    internal static string FormatScale(int group, int scale) => $"{FormatGroup(group)} {Scales[scale + 1]}";

    private static string FormatGroup(int value)
    {
        var remainder = value % 100;
        if (value < 100)
            return FormatBelowHundred(remainder);

        var hundreds = $"{Small[value / 100]} hundred";
        return remainder == 0 ? hundreds : $"{hundreds} {FormatBelowHundred(remainder)}";
    }

    private static string FormatBelowHundred(int value)
    {
        if (value < 20)
            return Small[value];

        var tens = Tens[value / 10];
        return value % 10 == 0 ? tens : $"{tens}-{Small[value % 10]}";
    }
}

