using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace BOMCraft.Api.Services;

public interface ICurrencyConversionService
{
    bool IsSupported(string currencyCode);
    string Normalize(string currencyCode);
    Task<decimal> ConvertAsync(decimal amount, string fromCurrency, string toCurrency);
}

public class CurrencyConversionService : ICurrencyConversionService
{
    private static readonly HashSet<string> SupportedCurrencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "USD",
        "COP"
    };

    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly decimal? _usdToCopFallback;

    public CurrencyConversionService(HttpClient httpClient, IMemoryCache cache, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _cache = cache;
        var fallback = configuration["Currency:UsdToCopFallback"];
        if (decimal.TryParse(fallback, NumberStyles.Float, CultureInfo.InvariantCulture, out var rate) && rate > 0)
            _usdToCopFallback = rate;
    }

    public bool IsSupported(string currencyCode)
        => SupportedCurrencies.Contains(Normalize(currencyCode));

    public string Normalize(string currencyCode)
        => (currencyCode ?? string.Empty).Trim().ToUpperInvariant();

    public async Task<decimal> ConvertAsync(decimal amount, string fromCurrency, string toCurrency)
    {
        var from = Normalize(fromCurrency);
        var to = Normalize(toCurrency);
        if (from == to) return amount;
        if (!IsSupported(from) || !IsSupported(to))
            throw new InvalidOperationException($"Unsupported currency conversion {from} -> {to}");

        var rate = await GetRateAsync(from, to);
        return amount * rate;
    }

    private async Task<decimal> GetRateAsync(string fromCurrency, string toCurrency)
    {
        var cacheKey = $"fx:{fromCurrency}:{toCurrency}";
        if (_cache.TryGetValue(cacheKey, out decimal cachedRate))
            return cachedRate;

        try
        {
            var rate = await FetchRateFromProviderAsync(fromCurrency, toCurrency);
            _cache.Set(cacheKey, rate, TimeSpan.FromMinutes(30));
            return rate;
        }
        catch (Exception ex) when (TryGetConfiguredFallback(fromCurrency, toCurrency, out var fallbackRate))
        {
            // Log would go here in production; fallback keeps quotes usable offline.
            _ = ex;
            _cache.Set(cacheKey, fallbackRate, TimeSpan.FromMinutes(5));
            return fallbackRate;
        }
    }

    private bool TryGetConfiguredFallback(string fromCurrency, string toCurrency, out decimal rate)
    {
        rate = 0;
        if (_usdToCopFallback is not { } usdCop) return false;

        if (fromCurrency == "USD" && toCurrency == "COP")
        {
            rate = usdCop;
            return true;
        }

        if (fromCurrency == "COP" && toCurrency == "USD")
        {
            rate = 1m / usdCop;
            return true;
        }

        return false;
    }

    private async Task<decimal> FetchRateFromProviderAsync(string fromCurrency, string toCurrency)
    {
        using var response = await _httpClient.GetAsync(
            $"v6/latest/{Uri.EscapeDataString(fromCurrency)}");
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync();
        using var payload = await JsonDocument.ParseAsync(stream);

        if (payload.RootElement.TryGetProperty("result", out var resultNode)
            && resultNode.ValueKind == JsonValueKind.String
            && !string.Equals(resultNode.GetString(), "success", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Currency provider returned an error.");
        }

        if (!payload.RootElement.TryGetProperty("rates", out var ratesNode)
            || !ratesNode.TryGetProperty(toCurrency, out var rateNode))
        {
            throw new InvalidOperationException(
                $"Currency provider did not return a {fromCurrency} → {toCurrency} rate.");
        }

        if (TryReadDecimal(rateNode, out var rate) && rate > 0)
            return rate;

        throw new InvalidOperationException("Currency provider returned an invalid exchange rate.");
    }

    private static bool TryReadDecimal(JsonElement element, out decimal value)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out value))
            return true;

        if (element.ValueKind == JsonValueKind.String
            && decimal.TryParse(element.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return true;

        value = 0;
        return false;
    }
}
