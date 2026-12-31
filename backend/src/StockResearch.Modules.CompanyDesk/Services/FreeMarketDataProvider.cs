using System.Text.Json;
using StockResearch.Core.Domain;
using StockResearch.Core.Interfaces;

namespace StockResearch.Modules.CompanyDesk.Services;

public sealed class FreeMarketDataProvider(HttpClient httpClient) : IMarketDataProvider
{
    public string ProviderName => "YahooFinanceFree";

    public async Task<MarketQuoteResult> GetQuoteAsync(string ticker, CancellationToken ct = default)
    {
        try
        {
            var url = $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(ticker)}?interval=1d&range=5d";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.TryAddWithoutValidation("User-Agent", "StockResearchWorkbench/1.0");
            using var resp = await httpClient.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return new MarketQuoteResult(ticker, null, null, ProviderName, null, EvidenceGrade.C);
            }

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var meta = doc.RootElement
                .GetProperty("chart")
                .GetProperty("result")[0]
                .GetProperty("meta");

            decimal? price = meta.TryGetProperty("regularMarketPrice", out var pEl) && pEl.TryGetDecimal(out var p)
                ? p
                : null;
            DateTimeOffset? priceAt = meta.TryGetProperty("regularMarketTime", out var tEl) && tEl.TryGetInt64(out var unix)
                ? DateTimeOffset.FromUnixTimeSeconds(unix)
                : DateTimeOffset.UtcNow;

            return new MarketQuoteResult(ticker, price, priceAt, ProviderName, json, EvidenceGrade.B);
        }
        catch
        {
            return new MarketQuoteResult(ticker, null, null, ProviderName, null, EvidenceGrade.C);
        }
    }

    public async Task<IReadOnlyList<DailyPriceBarDto>> GetDailyPriceBarsAsync(
        string ticker,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default)
    {
        var results = new List<DailyPriceBarDto>();
        try
        {
            var period1 = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
            var period2 = new DateTimeOffset(to.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero).ToUnixTimeSeconds();
            var url = $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(ticker)}?interval=1d&period1={period1}&period2={period2}";

            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.TryAddWithoutValidation("User-Agent", "StockResearchWorkbench/1.0");
            using var resp = await httpClient.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                return results;
            }

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var result = doc.RootElement.GetProperty("chart").GetProperty("result")[0];
            var currency = result.GetProperty("meta").TryGetProperty("currency", out var curEl)
                ? curEl.GetString() ?? "USD"
                : "USD";

            var timestamps = result.GetProperty("timestamp");
            var closes = result.GetProperty("indicators").GetProperty("quote")[0].GetProperty("close");

            for (var i = 0; i < timestamps.GetArrayLength(); i++)
            {
                if (closes[i].ValueKind == JsonValueKind.Null || !closes[i].TryGetDecimal(out var close))
                {
                    continue;
                }

                var ts = timestamps[i].GetInt64();
                var tradeDate = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(ts).UtcDateTime);
                results.Add(new DailyPriceBarDto(tradeDate, Math.Round(close, 6), currency, ProviderName));
            }
        }
        catch
        {
            // Return whatever was parsed; callers fall back to Postgres cached bars
        }

        return results;
    }

    public Task<IReadOnlyList<ForwardEstimateDto>> GetForwardEstimatesAsync(string ticker, CancellationToken ct = default)
    {
        // Free endpoints do not reliably provide structured multi-year consensus EPS;
        // callers combine Postgres cached consensus + manual overrides + Grade M scenarios.
        return Task.FromResult<IReadOnlyList<ForwardEstimateDto>>(Array.Empty<ForwardEstimateDto>());
    }

    public Task<IReadOnlyList<HistoricalConsensusPointDto>> GetHistoricalConsensusAsync(
        string ticker,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default)
    {
        // Paid PIT adapter seam (Bloomberg/FactSet/CapIQ/Eulerpool PIT); returns empty for free provider.
        return Task.FromResult<IReadOnlyList<HistoricalConsensusPointDto>>(Array.Empty<HistoricalConsensusPointDto>());
    }
}
