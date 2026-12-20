using FinancialWords.Core;
using Xunit;

namespace FinancialWords.Tests;

public class LocalizationTests
{
    [Theory]
    [InlineData("80", WordsLanguage.French, "quatre-vingts euros")]
    [InlineData("80000", WordsLanguage.French, "quatre-vingt mille euros")]
    [InlineData("71,25", WordsLanguage.French, "soixante et onze euros et vingt-cinq centimes")]
    [InlineData("2000000", WordsLanguage.French, "deux millions d\u2019euros")]
    [InlineData("21.26", WordsLanguage.Spanish, "veintiún euros y veintiséis céntimos")]
    [InlineData("1001000000", WordsLanguage.Spanish, "mil un millones de euros")]
    public void FormatsReferenceExamples(string amount, WordsLanguage language, string expected) =>
        Assert.Equal(expected, AmountFormatter.ToWords(amount, "EUR", language));

    [Theory]
    [InlineData(WordsLanguage.Arabic)]
    [InlineData(WordsLanguage.English)]
    [InlineData(WordsLanguage.French)]
    [InlineData(WordsLanguage.Spanish)]
    public void RoundTripsAllCurrencies(WordsLanguage language)
    {
        Assert.Equal(10, AmountFormatter.CurrencyOptions.Count);
        foreach (var currency in AmountFormatter.CurrencyOptions)
        {
            var fraction = currency.FractionDigits switch { 0 => "", 2 => ".05", _ => ".005" };
            var zero = currency.FractionDigits == 0 ? "" : "." + new string('0', currency.FractionDigits);
            foreach (var amount in new[] { "0" + zero, "1" + zero, "21" + fraction,
                "80" + fraction, "1000" + zero, "2000000" + zero, "1001000000" + zero,
                "999999999999" + fraction, "-1" + fraction })
            {
                var text = AmountFormatter.ToWords(amount, currency.Code, language, formal: !amount.StartsWith('-'));
                Assert.Equal(amount, AmountFormatter.FromWords(text, currency.Code, language));
            }
        }
    }

    [Fact]
    public void ValidatesPrecisionAndComparesLocalizedInput()
    {
        Assert.Throws<FormatException>(() => AmountFormatter.ToWords("10.01", "JPY", WordsLanguage.Spanish));
        Assert.Equal("0.01", AmountFormatter.Compare("1,01", "un euro", "EUR", WordsLanguage.French).Difference);
        Assert.Equal("2000000.00", AmountFormatter.FromWords("deux millions d'euros", "EUR", WordsLanguage.French));
    }
}
