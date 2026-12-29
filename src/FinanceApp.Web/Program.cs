using FinanceApp.Web.Pages;
using FinanceApp.Web.Services;

// Create the application builder
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(); // Register Razor Pages services
builder.Services.AddMemoryCache(); // Registers an in-memory caching service

builder.Services.AddHttpClient<IStockPriceService, FinnhubStockPriceService>(
    client =>
    {
        client.BaseAddress = new Uri("https://finnhub.io/api/v1/");
        client.Timeout = TimeSpan.FromSeconds(10);
    });

var app = builder.Build(); // Build the application

app.UseStaticFiles(); // This enables ASP.NET Core to serve files from wwwroot
app.MapRazorPages(); // Map Razor Pages to HTTP endpoints

app.MapGet("/api/portfolio", async (
    IStockPriceService priceService,
    CancellationToken cancellationToken) =>
{
    var investments = PortfolioData.GetInvestments();

    var results = await Task.WhenAll(
        investments.Select(async investment =>
        {
            var price = await priceService.GetPriceAsync(
                investment.Symbol, cancellationToken);

            return new
            {
                investment.Symbol,
                investment.Shares,
                Price = price,
                MarketValue = price.HasValue
                    ? investment.Shares * price.Value
                    : (decimal?)null
            };
        }));

    return Results.Ok(results);
});

app.Run(); // Start the application