var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/", () =>
{
    return "FinanceApp is running on Linux!";
});

app.MapGet("/portfolio", () =>
{
    var investments = new[]
    {
        new { Symbol = "MSFT", Shares = 10, Price = 425.00m },
        new { Symbol = "AAPL", Shares = 20, Price = 195.00m },
        new { Symbol = "NVDA", Shares = 15, Price = 130.00m }
    };

    return investments.Select(x => new
    {
        x.Symbol,
        x.Shares,
        x.Price,
        MarketValue = x.Shares * x.Price
    });
});

app.Run();