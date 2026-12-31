using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using StockResearch.Core.Domain;
using StockResearch.Modules.CompanyDesk.Contracts;
using StockResearch.Modules.CompanyDesk.Services;

namespace StockResearch.Integration.Tests;

public class CompanyDeskIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public CompanyDeskIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Healthz_ReturnsHealthy_WithPostgresAndAzurite()
    {
        // Intent: Verify /healthz readiness probe against real PostgreSQL 18 and Azurite containers (STR-3 Sec 2).
        var resp = await _client.GetAsync("/healthz");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("Healthy", body);
    }

    [Fact]
    public async Task OpenApi_ReturnsValidSpec()
    {
        // Intent: Verify ASP.NET Core OpenAPI export for frontend TypeScript client generation (STR-3 Sec 1).
        var resp = await _client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.TryGetProperty("paths", out _));
    }

    [Fact]
    public async Task Watchlist_And_Historical1BfChart_WorkAgainstRealPostgres()
    {
        // Intent: Verify seeded watchlist (GE != GEV, watching != holding) and 5Y Bloomberg 1BF chart endpoint (STR-2 Sec 3.1-3.2).
        var watchlist = await _client.GetFromJsonAsync<List<WatchlistCompanyDto>>("/api/companies", new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });

        Assert.NotNull(watchlist);
        Assert.Contains(watchlist!, c => c.Ticker == "MSFT" && c.IsHolding);
        Assert.Contains(watchlist!, c => c.Ticker == "GE");
        Assert.Contains(watchlist!, c => c.Ticker == "GEV");
        Assert.Contains(watchlist!, c => c.Ticker == "OPENAI" && !c.ValuationEnabled);

        var msft = watchlist!.First(c => c.Ticker == "MSFT");
        var chart = await _client.GetFromJsonAsync<HistoricalPeChartResponse>(
            $"/api/companies/{msft.Id}/historical-pe?range=5Y&frequency=Daily",
            new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            });

        Assert.NotNull(chart);
        Assert.True(chart!.Points.Count > 500);
        Assert.Equal(30.0m, chart.TargetPeReference);
        Assert.NotNull(chart.Stats.Mean);
        Assert.NotNull(chart.Stats.CurrentPercentile);
    }

    [Fact]
    public async Task FilingUpload_AzuriteBlobSha256_DistillAndGroundedQa_EndToEnd()
    {
        // Intent: Verify Azurite SHA-256 archival, chunking, 1-page brief distillation, and grounded per-company Q&A with EN/ZH UTF-8 (STR-3 Sec 4).
        var watchlist = await _client.GetFromJsonAsync<List<WatchlistCompanyDto>>("/api/companies", new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        var msft = watchlist!.First(c => c.Ticker == "MSFT");

        var sampleFiling = "Microsoft Q1 FY26 Form 10-Q. Azure cloud revenue grew 33 percent in constant currency. Commercial RPO reached 259 billion dollars. 核心结论：企业AI需求强劲。";
        using var form = new MultipartFormDataContent();
        var bytes = Encoding.UTF8.GetBytes(sampleFiling);
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("text/plain");
        form.Add(fileContent, "file", "msft-10q-sample.txt");

        var uploadResp = await _client.PostAsync($"/api/companies/{msft.Id}/filings/upload", form);
        uploadResp.EnsureSuccessStatusCode();
        var uploadJson = await uploadResp.Content.ReadFromJsonAsync<JsonElement>();
        var blobId = uploadJson.GetProperty("blobId").GetGuid();
        var sha256 = uploadJson.GetProperty("sha256").GetString();
        Assert.False(string.IsNullOrWhiteSpace(sha256));

        var distillResp = await _client.PostAsync($"/api/companies/{msft.Id}/filings/{blobId}/distill?filingType=10-Q&periodLabel=FY26Q1", null);
        distillResp.EnsureSuccessStatusCode();

        var qaResp = await _client.PostAsJsonAsync($"/api/companies/{msft.Id}/qa", new { question = "Azure constant currency" });
        qaResp.EnsureSuccessStatusCode();
        var qaJson = await qaResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(qaJson.GetProperty("isGrounded").GetBoolean());
        Assert.True(qaJson.GetProperty("citations").GetArrayLength() > 0);
    }

    [Fact]
    public void SecEdgar_ParseCompanyFacts_ParsesGaapEpsDeterministically()
    {
        // Intent: Verify deterministic SEC EDGAR XBRL JSON parsing without AI (STR-3 Sec 4).
        const string sampleXbrl = """
        {
          "facts": {
            "us-gaap": {
              "EarningsPerShareDiluted": {
                "units": {
                  "USD/shares": [
                    { "val": 11.80, "accn": "0000950170-24-087843", "fy": 2024, "fp": "FY", "form": "10-K", "filed": "2024-07-30" }
                  ]
                }
              }
            }
          }
        }
        """;

        var facts = SecEdgarFilingProvider.ParseCompanyFacts(sampleXbrl);
        Assert.Single(facts);
        Assert.Equal("EarningsPerShareDiluted", facts[0].XbrlTag);
        Assert.Equal(11.80m, facts[0].Value);
        Assert.Equal(EvidenceGrade.A, facts[0].Grade);
    }
}
