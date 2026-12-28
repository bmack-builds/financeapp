using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinanceApp.Web.Pages;

public class IndexModel : PageModel
{
    public List<Investment> Investments { get; private set; } = new();

    public decimal TotalPortfolioValue =>
        Investments.Sum(x => x.Shares * x.Price);

    public void OnGet()
    {
        Investments = PortfolioData.GetInvestments();
    }
}

public class Investment
{
    public string Symbol { get; set; } = "";
    public int Shares { get; set; }
    public decimal Price { get; set; }

    public decimal MarketValue => Shares * Price;
}

public static class PortfolioData
{
    public static List<Investment> GetInvestments()
    {
        return new List<Investment>
        {
            new() { Symbol = "MSFT", Shares = 10, Price = 425.00m },
            new() { Symbol = "AAPL", Shares = 20, Price = 195.00m },
            new() { Symbol = "NVDA", Shares = 15, Price = 130.00m }
        };
    }
}