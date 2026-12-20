using FinancialWords.Web;
using FinancialWords.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents();
builder.Services.AddOpenApi();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error", createScopeForErrors: true);

app.UseStaticFiles();
app.UseAntiforgery();

app.MapOpenApi();
app.MapAmountEndpoints();
app.MapRazorComponents<App>();
app.Run();

public partial class Program;

