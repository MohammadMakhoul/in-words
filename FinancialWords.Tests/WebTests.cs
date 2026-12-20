using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FinancialWords.Tests;

public sealed class WebTests : IClassFixture<FinancialWordsFactory>
{
    private readonly HttpClient client;

    public WebTests(FinancialWordsFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task RendersHomeAndServesConverterAssets()
    {
        var page = await client.GetStringAsync("/");
        Assert.Contains("id=\"conversion\"", page);
        Assert.Contains("src=\"/converter.js?v=4\"", page);
        Assert.Contains("href=\"/app.css?v=4\"", page);
        var module = await client.GetStringAsync("/converter.js");
        Assert.Contains("api/v1/", module);
        var css = await client.GetStringAsync("/app.css");
        Assert.Contains("@media print", css);
        Assert.Contains("#FF5A4E", css);
    }

    [Fact]
    public async Task PublishesThreeOpenApiOperations()
    {
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/format", out _));
        Assert.True(paths.TryGetProperty("/api/v1/parse", out _));
        Assert.True(paths.TryGetProperty("/api/v1/compare", out _));
    }

    [Fact]
    public async Task FormatsParsesAndComparesArabicAmounts()
    {
        var format = await Post("format", new { amount = "125.500", currency = "JOD", language = "ar", formal = true });
        var text = format.GetProperty("text").GetString();
        Assert.StartsWith("فقط ", text);

        var parse = await Post("parse", new { text, currency = "JOD", language = "ar" });
        Assert.Equal("125.500", parse.GetProperty("amount").GetString());

        var compare = await Post("compare", new
        {
            amount = "125.500", text = "مئة وخمسة وعشرون دينارًا", currency = "JOD", language = "ar"
        });
        Assert.Equal("mismatch", compare.GetProperty("status").GetString());
        Assert.Equal("0.500", compare.GetProperty("difference").GetString());

        var review = await Post("parse", new { text = "unclear amount", currency = "USD", language = "en" });
        Assert.Equal("review", review.GetProperty("status").GetString());
    }

    [Fact]
    public async Task RespondsWithBadRequestForInvalidPrecision()
    {
        using var response = await client.PostAsJsonAsync("/api/v1/format",
            new { amount = "1.005", currency = "USD", language = "en" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SupportsNewLanguagesAndCurrenciesFromTheApi()
    {
        var html = await client.GetStringAsync("/");
        Assert.Contains("value=\"fr\"", html);
        Assert.Contains("value=\"es\"", html);
        Assert.Contains("value=\"JPY\" data-precision=\"0\"", html);

        var format = await Post("format", new { amount = "80", currency = "EUR", language = "fr" });
        Assert.Equal("quatre-vingts euros", format.GetProperty("text").GetString());
        var parse = await Post("parse", new { text = "cien yenes japoneses", currency = "JPY", language = "es" });
        Assert.Equal("100", parse.GetProperty("amount").GetString());
    }

    private async Task<JsonElement> Post(string endpoint, object input)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/" + endpoint, input);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}

public sealed class FinancialWordsFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider());
    }
}






