using System.Globalization;
using FinanceApp.Web.Services;
using Microsoft.AspNetCore.Mvc;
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

        await LoadPricesAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostUploadAsync(
        IFormFile? portfolioFile,
        CancellationToken cancellationToken)
    {
        // Step 1: Validate the uploaded file.
        if (portfolioFile == null || portfolioFile.Length == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Please select a CSV file.");

            return Page();
        }

        const long maxFileSize = 1024 * 1024;

        if (portfolioFile.Length > maxFileSize)
        {
            ModelState.AddModelError(
                string.Empty,
                "The CSV file must not exceed 1 MB.");

            return Page();
        }

        if (!string.Equals(
                Path.GetExtension(portfolioFile.FileName),
                ".csv",
                StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                string.Empty,
                "Only CSV files are supported.");

            return Page();
        }

        // Step 2: Parse the uploaded CSV.
        var holdings = new Dictionary<string, int>(
            StringComparer.OrdinalIgnoreCase);

        using var stream = portfolioFile.OpenReadStream();
        using var reader = new StreamReader(stream);

        var header = await reader.ReadLineAsync(cancellationToken);

        if (!string.Equals(
                header?.Trim(),
                "symbol,quantity",
                StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                string.Empty,
                "CSV must contain the headers: symbol,quantity.");

            return Page();
        }

        int lineNumber = 1;

        string? line;

        while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
                continue;

            var columns = line.Split(',');

            if (columns.Length != 2)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Invalid column count on line {lineNumber}.");

                return Page();
            }

            var symbol = columns[0].Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(symbol))
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Missing stock symbol on line {lineNumber}.");

                return Page();
            }

            if (!int.TryParse(
                    columns[1].Trim(),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var quantity) ||
                quantity <= 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Invalid quantity on line {lineNumber}. " +
                    "Quantity must be a positive whole number.");

                return Page();
            }

            // Combine duplicate symbols.
            if (holdings.TryGetValue(symbol, out var existingQuantity))
            {
                try
                {
                    holdings[symbol] = checked(existingQuantity + quantity);
                }
                catch (OverflowException)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Total quantity exceeds the supported limit " +
                        $"for {symbol}.");

                    return Page();
                }
            }
            else
            {
                holdings.Add(symbol, quantity);
            }
        }

        if (holdings.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "The CSV file contains no holdings.");

            return Page();
        }

        // Step 3: Convert CSV data into Investment objects.
        Investments = holdings.Select(holding => new Investment
        {
            Symbol = holding.Key,
            Shares = holding.Value
        }).ToList();

        // Step 4: Retrieve stock prices using Finnhub.
        await LoadPricesAsync(cancellationToken);

        return Page();
    }

    private async Task LoadPricesAsync(
        CancellationToken cancellationToken)
    {
        await Task.WhenAll(
            Investments.Select(async investment =>
            {
                investment.Price = await _priceService.GetPriceAsync(
                    investment.Symbol,
                    cancellationToken);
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
