using FinancialWords.Core;
using Xunit;

namespace FinancialWords.Tests;

public class AmountTests
{
    [Theory]
    [InlineData(".005", "JOD", WordsLanguage.Arabic, "صفر دينار وخمسة فلوس")]
    [InlineData("1.12", "SAR", WordsLanguage.Arabic, "ريال واحد واثنتا عشرة هللةً")]
    [InlineData("0.01", "USD", WordsLanguage.English, "zero US dollars and one cent")]
    [InlineData("2000", "JOD", WordsLanguage.Arabic, "ألفا دينار")]
    [InlineData("2001", "JOD", WordsLanguage.Arabic, "ألفان ودينار واحد")]
    [InlineData("1000010001", "USD", WordsLanguage.English, "one billion ten thousand one US dollars")]
    public void FormatsReferenceExamples(string amount, string currency, WordsLanguage language, string expected)
    {
        Assert.Equal(expected, AmountFormatter.ToWords(amount, currency, language));
    }

    [Theory]
    [InlineData(WordsLanguage.Arabic)]
    [InlineData(WordsLanguage.English)]
    public void RoundTripsCurrenciesAndScaleBoundaries(WordsLanguage language)
    {
        foreach (var currency in new[] { "JOD", "USD", "SAR" })
        {
            var digits = currency == "JOD" ? 3 : 2;
            var numbers = new long[] { 0, 1, 2, 3, 10, 11, 12, 18, 21, 100, 101, 102, 200, 999, 1000,
                2000, 2001, 2010, 3000, 11001, 101001, 1000000, 2000000, 2002000, 2200002, 1000000001, 999999999999 };
            foreach (var number in numbers)
            {
                AssertRoundTrip($"{number}.{new string('0', digits)}", currency, language, formal: false);
                AssertRoundTrip($"{number}.{(digits == 3 ? "005" : "05")}", currency, language, formal: true);
            }
            AssertRoundTrip(digits == 3 ? "-0.005" : "-0.05", currency, language, formal: false);
        }
    }

    [Fact]
    public void RecognizesArabicSpellingVariant()
    {
        Assert.Equal("100.000", AmountFormatter.FromWords("فقط  مائة دينار لا غير", "JOD", WordsLanguage.Arabic));
    }

    [Fact]
    public void ComparesAndReportsExactDifference()
    {
        var result = AmountFormatter.Compare("125.500", "مئة وخمسة وعشرون دينارًا", "JOD", WordsLanguage.Arabic);
        Assert.Equal("mismatch", result.Status);
        Assert.Equal("0.500", result.Difference);
        Assert.Equal("125.000", result.ParsedAmount);
    }

    [Fact]
    public void SeparatesMatchFromUnrecognizedText()
    {
        Assert.Equal("match", AmountFormatter.Compare("1.00", "one US dollar only", "USD", WordsLanguage.English).Status);
        Assert.Equal("review", AmountFormatter.Compare("1.00", "one banana", "USD", WordsLanguage.English).Status);
        Assert.Null(AmountFormatter.FromWords("one US dollars", "USD", WordsLanguage.English));
    }

    [Fact]
    public void RejectsPrecisionLoss()
    {
        Assert.Throws<FormatException>(() => AmountFormatter.ToWords("1.005", "USD", WordsLanguage.English));
    }

    private static void AssertRoundTrip(string amount, string currency, WordsLanguage language, bool formal)
    {
        var text = AmountFormatter.ToWords(amount, currency, language, formal);
        var parsed = AmountFormatter.FromWords(text, currency, language);
        Assert.True(amount == parsed, $"{currency} {amount} generated \"{text}\", parsed as \"{parsed}\".");
    }
}

