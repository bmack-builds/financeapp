using FinanceApp.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinanceApp.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IStockPriceService _priceService;

    public IndexModel(IStockPriceService priceService)
    {
        _priceService = priceService;
    }

    public List<Investment> Investments { get; private set; } = new();

    public decimal? TotalPortfolioValue =>
        Investments.All(x => x.MarketValue.HasValue)
            ? Investments.Sum(x => x.MarketValue!.Value)
            : null;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Investments = PortfolioData.GetInvestments();

        await Task.WhenAll(
            Investments.Select(async investment =>
            {
                investment.Price = await _priceService.GetPriceAsync(
                    investment.Symbol, cancellationToken);
            }));
    }
}

public class Investment
{
    public string Symbol { get; set; } = "";
    public int Shares { get; set; }
    public decimal? Price { get; set; }

    public decimal? MarketValue =>
        Price.HasValue ? Shares * Price.Value : null;
}

public static class PortfolioData
{
    public static List<Investment> GetInvestments() =>
    [
        new() { Symbol = "MSFT", Shares = 10 },
        new() { Symbol = "AAPL", Shares = 20 },
        new() { Symbol = "AMZN", Shares = 20 },
        new() { Symbol = "TEST", Shares = 20 },
        //new() { Symbol = "46641Q332", Shares = 20 }, //jepi
        new() { Symbol = "NVDA", Shares = 15 }
    ];
}