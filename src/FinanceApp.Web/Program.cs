var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Sample portfolio data
var investments = new[]
{
    new { Symbol = "MSFT", Shares = 10, Price = 425.00m },
    new { Symbol = "AAPL", Shares = 20, Price = 195.00m },
    new { Symbol = "AMNZ", Shares = 51, Price = 600.00m },
    new { Symbol = "NVDA", Shares = 15, Price = 130.00m }
};

// JSON API endpoint
app.MapGet("/api/portfolio", () =>
{
    return investments.Select(x => new
    {
        x.Symbol,
        x.Shares,
        x.Price,
        MarketValue = x.Shares * x.Price
    });
});

// HTML portfolio page
app.MapGet("/", () =>
{
    var rows = string.Join("", investments.Select(x => $"""
        <tr>
            <td>{x.Symbol}</td>
            <td>{x.Shares}</td>
            <td>${x.Price:N2}</td>
            <td>${x.Shares * x.Price:N2}</td>
        </tr>
        """));

    var total = investments.Sum(x => x.Shares * x.Price);

    var html = $$"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
            <meta charset="UTF-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>FinanceApp Portfolio</title>
            <style>
                body {
                    font-family: Arial, sans-serif;
                    background: #1a427f;
                    padding: 40px;
                }

                .container {
                    max-width: 900px;
                    margin: auto;
                    background: white;
                    padding: 30px;
                    border-radius: 10px;
                    box-shadow: 0 2px 10px #00000015;
                }

                h1 { color: #183153; }

                table {
                    width: 100%;
                    border-collapse: collapse;
                    margin-top: 20px;
                }

                th, td {
                    padding: 14px;
                    border-bottom: 1px solid #ddd;
                    text-align: left;
                }

                th {
                    background: #183153;
                    color: white;
                }

                tfoot {
                    font-weight: bold;
                    background: #eef2f7;
                }
            </style>
        </head>
        <body>
            <div class="container">
                <h1>Investment Portfolio</h1>
                <p>FinanceApp running on ASP.NET Core</p>

                <table>
                    <thead>
                        <tr>
                            <th>Symbol</th>
                            <th>Shares</th>
                            <th>Price</th>
                            <th>Market Value</th>
                        </tr>
                    </thead>
                    <tbody>
                        {{rows}}
                    </tbody>
                    <tfoot>
                        <tr>
                            <td colspan="3">Total Portfolio Value</td>
                            <td>${{total:N2}}</td>
                        </tr>
                    </tfoot>
                </table>
            </div>
        </body>
        </html>
        """;

    return Results.Content(html, "text/html");
});

app.Run();