using FinancialWords.Core;

namespace FinancialWords.Web;

internal static class AmountEndpoints
{
    public static void MapAmountEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1").WithTags("Financial words");

        api.MapPost("/format", (FormatRequest request) => Handle(() =>
                new FormatResponse(AmountFormatter.ToWords(request.Amount, request.Currency,
                    ParseLanguage(request.Language), request.Formal))))
            .WithName("FormatAmount").Produces<FormatResponse>().ProducesProblem(400);

        api.MapPost("/parse", (ParseRequest request) => Handle(() =>
            {
                var amount = AmountFormatter.FromWords(request.Text, request.Currency, ParseLanguage(request.Language));
                return new ParseResponse(amount is null ? "review" : "parsed", amount);
            }))
            .WithName("ParseAmount").Produces<ParseResponse>().ProducesProblem(400);

        api.MapPost("/compare", (CompareRequest request) => Handle(() =>
                AmountFormatter.Compare(request.Amount, request.Text, request.Currency, ParseLanguage(request.Language))))
            .WithName("CompareAmount").Produces<AmountComparison>().ProducesProblem(400);
    }

    private static IResult Handle<T>(Func<T> operation)
    {
        try
        {
            return Results.Ok(operation());
        }
        catch (Exception error) when (error is ArgumentException or FormatException)
        {
            return Results.Problem(statusCode: 400, title: "Invalid input", detail: error.Message);
        }
    }

    private static WordsLanguage ParseLanguage(string language) => language?.Trim().ToLowerInvariant() switch
    {
        "ar" => WordsLanguage.Arabic,
        "en" or "en-us" => WordsLanguage.English,
        "fr" or "fr-fr" => WordsLanguage.French,
        "es" or "es-es" => WordsLanguage.Spanish,
        _ => throw new ArgumentException("Use ar, en, fr, or es for language.")
    };

    public sealed record FormatRequest(string Amount, string Currency, string Language, bool Formal = false);
    public sealed record ParseRequest(string Text, string Currency, string Language);
    public sealed record CompareRequest(string Amount, string Text, string Currency, string Language);
    public sealed record FormatResponse(string Text);
    public sealed record ParseResponse(string Status, string? Amount);
}

