namespace FinanceApp.Web.Services;

public interface IStockPriceService
{
    Task<decimal?> GetPriceAsync( // decimal? means the method can return either a price or null if a quote is unavailable
        string symbol,
        CancellationToken cancellationToken = default);
}