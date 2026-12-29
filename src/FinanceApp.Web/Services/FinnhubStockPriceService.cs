using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace FinanceApp.Web.Services;

public sealed class FinnhubStockPriceService : IStockPriceService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FinnhubStockPriceService> _logger;

    public FinnhubStockPriceService(
        HttpClient httpClient,
        IMemoryCache cache,
        IConfiguration configuration,
        ILogger<FinnhubStockPriceService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<decimal?> GetPriceAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return null;

        symbol = symbol.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(symbol))
            return null;

        var cacheKey = $"stock-price:{symbol}"; // This creates a unique cache key for each stock:

        if (_cache.TryGetValue(cacheKey, out decimal cachedPrice)) // This is called a cache lookup. If MSFT is already cached, the method immediately returns its price. No HTTP request is sent to Finnhub.
        {
            _logger.LogInformation(
                "Cache HIT for {Symbol}: {Price}",
                symbol,
                cachedPrice);

            return cachedPrice;
        }

        _logger.LogInformation(
            "Cache MISS for {Symbol}. Requesting price from Finnhub.",
            symbol);

        // If the symbol isn't cached, execution continues to the Finnhub API request below...
        var apiKey = _configuration["Finnhub:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException(
                "Finnhub API key is not configured.");

        var url =
            $"quote?symbol={Uri.EscapeDataString(symbol)}" +
            $"&token={Uri.EscapeDataString(apiKey)}";

        try
        {
            using var response = await _httpClient.GetAsync(
                url, cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _logger.LogWarning(
                    "Finnhub rate limit reached for {Symbol}", symbol);
                return null;
            }

            response.EnsureSuccessStatusCode();

            var quote = await response.Content
                .ReadFromJsonAsync<FinnhubQuote>(
                    cancellationToken: cancellationToken);

            if (quote is null || quote.CurrentPrice <= 0)
                return null;

            _cache.Set(
                cacheKey,
                quote.CurrentPrice,
                TimeSpan.FromSeconds(60)); // This stores the price for 60 seconds.

            return quote.CurrentPrice;
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Finnhub request timed out for {Symbol}", symbol);
            return null;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(
                "Finnhub request failed for {Symbol}: {Message}",
                symbol, ex.Message);
            return null;
        }
    }

    private sealed class FinnhubQuote
    {
        [JsonPropertyName("c")]
        public decimal CurrentPrice { get; set; }
    }
}