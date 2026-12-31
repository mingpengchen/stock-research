using System.Text.Json;
using StockResearch.Core.Domain;
using StockResearch.Core.Interfaces;

namespace StockResearch.Modules.CompanyDesk.Services;

public sealed class SecEdgarFilingProvider(HttpClient httpClient) : IFilingProvider
{
    private static readonly SemaphoreSlim RateLock = new(1, 1);
    private static DateTimeOffset _lastRequestAt = DateTimeOffset.MinValue;

    // SEC EDGAR requires a descriptive User-Agent and <= 10 req/sec; we enforce <= 5 req/sec.
    private static async Task ThrottleAsync(CancellationToken ct)
    {
        await RateLock.WaitAsync(ct);
        try
        {
            var elapsed = DateTimeOffset.UtcNow - _lastRequestAt;
            var minDelay = TimeSpan.FromMilliseconds(220);
            if (elapsed < minDelay)
            {
                await Task.Delay(minDelay - elapsed, ct);
            }
            _lastRequestAt = DateTimeOffset.UtcNow;
        }
        finally
        {
            RateLock.Release();
        }
    }

    public async Task<(string RawJson, IReadOnlyList<SecFilingSummary> Filings)> GetSubmissionsAsync(
        string cik,
        CancellationToken ct = default)
    {
        var paddedCik = cik.Trim().PadLeft(10, '0');
        await ThrottleAsync(ct);

        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://data.sec.gov/submissions/CIK{paddedCik}.json");
        req.Headers.TryAddWithoutValidation("User-Agent", "StockResearchWorkbench/1.0 (personal-research@localhost)");
        using var resp = await httpClient.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        var rawJson = await resp.Content.ReadAsStringAsync(ct);

        var filings = ParseSubmissions(paddedCik, rawJson);
        return (rawJson, filings);
    }

    public async Task<(string RawJson, IReadOnlyList<ParsedXbrlFact> Facts)> GetCompanyFactsAsync(
        string cik,
        CancellationToken ct = default)
    {
        var paddedCik = cik.Trim().PadLeft(10, '0');
        await ThrottleAsync(ct);

        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://data.sec.gov/api/xbrl/companyfacts/CIK{paddedCik}.json");
        req.Headers.TryAddWithoutValidation("User-Agent", "StockResearchWorkbench/1.0 (personal-research@localhost)");
        using var resp = await httpClient.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        var rawJson = await resp.Content.ReadAsStringAsync(ct);

        var facts = ParseCompanyFacts(rawJson);
        return (rawJson, facts);
    }

    public static IReadOnlyList<SecFilingSummary> ParseSubmissions(string paddedCik, string rawJson)
    {
        using var doc = JsonDocument.Parse(rawJson);
        var results = new List<SecFilingSummary>();

        if (!doc.RootElement.TryGetProperty("filings", out var filingsEl) ||
            !filingsEl.TryGetProperty("recent", out var recent))
        {
            return results;
        }

        var forms = recent.GetProperty("form");
        var accessions = recent.GetProperty("accessionNumber");
        var filingDates = recent.GetProperty("filingDate");
        var reportDates = recent.GetProperty("reportDate");
        var primaryDocs = recent.GetProperty("primaryDocument");

        var count = forms.GetArrayLength();
        var cikNoLeadingZero = long.Parse(paddedCik).ToString();

        for (var i = 0; i < count && results.Count < 30; i++)
        {
            var form = forms[i].GetString() ?? "";
            if (form is not ("10-K" or "10-Q" or "8-K"))
            {
                continue;
            }

            var acc = accessions[i].GetString() ?? "";
            var accNoDash = acc.Replace("-", "");
            var primaryDoc = primaryDocs[i].GetString() ?? "";
            var filingDateStr = filingDates[i].GetString();
            var reportDateStr = reportDates[i].GetString();

            if (!DateOnly.TryParse(filingDateStr, out var filingDate))
            {
                continue;
            }

            DateOnly? reportDate = DateOnly.TryParse(reportDateStr, out var rd) ? rd : null;
            var url = $"https://www.sec.gov/Archives/edgar/data/{cikNoLeadingZero}/{accNoDash}/{primaryDoc}";
            results.Add(new SecFilingSummary(acc, form, filingDate, reportDate, url));
        }

        return results;
    }

    public static IReadOnlyList<ParsedXbrlFact> ParseCompanyFacts(string rawJson)
    {
        using var doc = JsonDocument.Parse(rawJson);
        var results = new List<ParsedXbrlFact>();

        if (!doc.RootElement.TryGetProperty("facts", out var factsRoot) ||
            !factsRoot.TryGetProperty("us-gaap", out var usGaap))
        {
            return results;
        }

        var targetTags = new[]
        {
            ("EarningsPerShareDiluted", "USD/shares"),
            ("EarningsPerShareBasic", "USD/shares"),
            ("Revenues", "USD"),
            ("RevenueFromContractWithCustomerExcludingAssessedTax", "USD"),
            ("NetIncomeLoss", "USD")
        };

        foreach (var (tag, preferredUnit) in targetTags)
        {
            if (!usGaap.TryGetProperty(tag, out var tagEl) ||
                !tagEl.TryGetProperty("units", out var unitsEl) ||
                !unitsEl.TryGetProperty(preferredUnit, out var entriesEl))
            {
                continue;
            }

            foreach (var entry in entriesEl.EnumerateArray())
            {
                var form = entry.TryGetProperty("form", out var fEl) ? fEl.GetString() : null;
                if (form is not ("10-K" or "10-Q"))
                {
                    continue;
                }

                if (!entry.TryGetProperty("val", out var valEl) || !valEl.TryGetDecimal(out var val))
                {
                    continue;
                }

                var fy = entry.TryGetProperty("fy", out var fyEl) && fyEl.TryGetInt32(out var fyVal) ? fyVal : 0;
                var fp = entry.TryGetProperty("fp", out var fpEl) ? fpEl.GetString() ?? "" : "";
                if (fy <= 0 || string.IsNullOrWhiteSpace(fp))
                {
                    continue;
                }

                var acc = entry.TryGetProperty("accn", out var accEl) ? accEl.GetString() : null;
                DateOnly? filed = entry.TryGetProperty("filed", out var fldEl) &&
                                  DateOnly.TryParse(fldEl.GetString(), out var d)
                    ? d
                    : null;

                var grade = form == "10-K" ? EvidenceGrade.A : EvidenceGrade.AMinus;
                results.Add(new ParsedXbrlFact(
                    tag,
                    fy,
                    fp,
                    EpsBasis.Gaap,
                    val,
                    preferredUnit,
                    acc,
                    filed,
                    grade));
            }
        }

        return results;
    }
}
