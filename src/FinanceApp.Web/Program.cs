using FinanceApp.Web.Pages;

var builder = WebApplication.CreateBuilder(args);

// Register Razor Pages services
builder.Services.AddRazorPages();

var app = builder.Build();

// Enable routing to Razor Pages
app.MapRazorPages();

// Keep our JSON API endpoint
app.MapGet("/api/portfolio", () =>
{
    var investments = PortfolioData.GetInvestments();

    return investments.Select(x => new
    {
        x.Symbol,
        x.Shares,
        x.Price,
        MarketValue = x.Shares * x.Price
    });
});

app.Run();