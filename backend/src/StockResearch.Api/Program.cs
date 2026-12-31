using System.Text.Json.Serialization;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using StockResearch.Core.Domain;
using StockResearch.Core.Entities;
using StockResearch.Core.Interfaces;
using StockResearch.Modules.CompanyDesk.Contracts;
using StockResearch.Modules.CompanyDesk.Data;
using StockResearch.Modules.CompanyDesk.Entities;
using StockResearch.Modules.CompanyDesk.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// .NET 10 HybridCache (in-memory on day one; 3-line DI swap to AddStackExchangeRedisCache if ever needed)
builder.Services.AddHybridCache();

var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=stockresearch;Username=stockresearch;Password=stockresearch_dev_password";

builder.Services.AddDbContext<StockResearchDbContext>(options =>
    options.UseNpgsql(connStr, npgsql =>
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "shared")));

var blobConnStr = builder.Configuration["BlobStorage:ConnectionString"];
var blobServiceUri = builder.Configuration["BlobStorage:ServiceUri"];
builder.Services.AddSingleton(_ =>
{
    if (!string.IsNullOrWhiteSpace(blobConnStr))
    {
        return new BlobServiceClient(blobConnStr);
    }

    if (!string.IsNullOrWhiteSpace(blobServiceUri))
    {
        return new BlobServiceClient(new Uri(blobServiceUri));
    }

    return new BlobServiceClient("UseDevelopmentStorage=true");
});

builder.Services.AddHttpClient<IFilingProvider, SecEdgarFilingProvider>();
builder.Services.AddHttpClient<IMarketDataProvider, FreeMarketDataProvider>();
builder.Services.AddScoped<IBlobArchive, AzureBlobArchive>();
builder.Services.AddScoped<IAiProvider>(_ => new AiFilingDistillationService());
builder.Services.AddScoped<CompanyDeskService>();
builder.Services.AddSingleton<IngestionCoordinator>();
builder.Services.AddHostedService<IngestionSchedulerService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StockResearchDbContext>();
    await db.Database.MigrateAsync();
    await SeedDataService.EnsureSeededAsync(db);
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.MapOpenApi();
}

// Health probe
app.MapGet("/healthz", async (StockResearchDbContext db, BlobServiceClient blobs, CancellationToken ct) =>
{
    var dbOk = await db.Database.CanConnectAsync(ct);
    var blobOk = false;
    try
    {
        await blobs.GetAccountInfoAsync(ct);
        blobOk = true;
    }
    catch
    {
        blobOk = false;
    }

    return dbOk && blobOk
        ? Results.Ok(new { status = "Healthy", database = "Up", blobStorage = "Up" })
        : Results.Json(new { status = "Degraded", database = dbOk ? "Up" : "Down", blobStorage = blobOk ? "Up" : "Down" }, statusCode: 503);
}).WithName("HealthCheck");

var api = app.MapGroup("/api");

// Sync Health & Refresh Now
api.MapGet("/sync/health", async (StockResearchDbContext db, BlobServiceClient blobs, CancellationToken ct) =>
{
    var dbOk = await db.Database.CanConnectAsync(ct);
    var blobOk = false;
    try
    {
        await blobs.GetAccountInfoAsync(ct);
        blobOk = true;
    }
    catch
    {
        blobOk = false;
    }

    var jobs = await db.IngestionJobs
        .OrderBy(j => j.JobKey)
        .Select(j => new IngestionJobDto(
            j.Id, j.JobKey, j.Description, j.CronOrInterval, j.IsEnabled,
            j.LastStartedAt, j.LastCompletedAt,
            j.LastStatus.HasValue ? j.LastStatus.Value.ToString() : null,
            j.LastError))
        .ToListAsync(ct);

    var runs = await db.IngestionRuns
        .OrderByDescending(r => r.StartedAt)
        .Take(15)
        .Select(r => new IngestionRunDto(
            r.Id, r.JobId, r.ProviderName, r.Status.ToString(),
            r.RecordsUpserted, r.ErrorMessage, r.StartedAt, r.CompletedAt))
        .ToListAsync(ct);

    return Results.Ok(new SyncHealthDto(
        dbOk && blobOk,
        dbOk ? "Connected" : "Unavailable",
        blobOk ? "Connected" : "Unavailable",
        jobs,
        runs));
}).WithName("GetSyncHealth");

api.MapPost("/sync/refresh-now", async (IngestionCoordinator coordinator, CancellationToken ct) =>
{
    var run = await coordinator.RefreshNowAsync("RefreshNow", ct);
    return Results.Ok(new IngestionRunDto(
        run.Id, run.JobId, run.ProviderName, run.Status.ToString(),
        run.RecordsUpserted, run.ErrorMessage, run.StartedAt, run.CompletedAt));
}).WithName("RefreshNow");

// Watchlist & Companies
api.MapGet("/companies", async (CompanyDeskService svc, CancellationToken ct) =>
    Results.Ok(await svc.GetWatchlistAsync(ct)))
    .WithName("GetWatchlist");

api.MapPost("/companies", async (
    CreateCompanyRequest req,
    StockResearchDbContext db,
    HybridCache cache,
    CancellationToken ct) =>
{
    var company = new Company
    {
        Ticker = req.Ticker.Trim().ToUpperInvariant(),
        Cik = string.IsNullOrWhiteSpace(req.Cik) ? null : req.Cik.Trim(),
        Name = req.Name.Trim(),
        WatchlistGroup = string.IsNullOrWhiteSpace(req.WatchlistGroup) ? "Custom" : req.WatchlistGroup.Trim(),
        IsHolding = req.IsHolding,
        ValuationEnabled = req.ValuationEnabled
    };
    db.Companies.Add(company);
    await db.SaveChangesAsync(ct);
    await cache.RemoveByTagAsync("company-desk", ct);
    return Results.Created($"/api/companies/{company.Id}", company);
}).WithName("CreateCompany");

api.MapPatch("/companies/{companyId:guid}", async (
    Guid companyId,
    UpdateCompanyRequest req,
    StockResearchDbContext db,
    HybridCache cache,
    CancellationToken ct) =>
{
    var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
    if (company is null) return Results.NotFound();

    if (req.WatchlistGroup is not null) company.WatchlistGroup = req.WatchlistGroup;
    if (req.IsHolding.HasValue) company.IsHolding = req.IsHolding.Value;
    if (req.ValuationEnabled.HasValue) company.ValuationEnabled = req.ValuationEnabled.Value;
    if (req.PreferredGrowthBasis.HasValue) company.PreferredGrowthBasis = req.PreferredGrowthBasis.Value;

    await db.SaveChangesAsync(ct);
    await cache.RemoveByTagAsync("company-desk", ct);
    return Results.Ok(company);
}).WithName("UpdateCompany");

api.MapGet("/companies/{companyId:guid}", async (Guid companyId, CompanyDeskService svc, CancellationToken ct) =>
{
    var detail = await svc.GetCompanyDetailAsync(companyId, ct);
    return detail is null ? Results.NotFound() : Results.Ok(detail);
}).WithName("GetCompanyDetail");

// Valuation Overrides & Grade M Own Scenario
api.MapPut("/companies/{companyId:guid}/overrides", async (
    Guid companyId,
    UpsertOverridesRequest req,
    StockResearchDbContext db,
    CompanyDeskService svc,
    HybridCache cache,
    CancellationToken ct) =>
{
    var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
    if (company is null) return Results.NotFound();

    if (req.SelectedGrowthBasis.HasValue)
    {
        company.PreferredGrowthBasis = req.SelectedGrowthBasis.Value;
    }

    if (req.ManualPrice.HasValue)
    {
        db.PriceSnapshots.Add(new PriceSnapshot
        {
            CompanyId = companyId,
            Price = req.ManualPrice.Value,
            PriceAt = DateTimeOffset.UtcNow,
            Provider = "ManualOverride",
            IsManual = true
        });
    }

    if (req.Fy1Eps.HasValue && req.Fy1PeriodEnd.HasValue)
    {
        db.EpsEstimates.Add(new EpsEstimate
        {
            CompanyId = companyId,
            FiscalYear = req.Fy1PeriodEnd.Value.Year,
            FiscalPeriodEnd = req.Fy1PeriodEnd.Value,
            Basis = req.Fy1Basis ?? EpsBasis.Adjusted,
            EpsValue = req.Fy1Eps.Value,
            Growth3Y5YCagr = req.Consensus3To5YrCagr,
            AnalystCount = req.AnalystCount,
            SourceType = EstimateSourceType.Consensus,
            Grade = EvidenceGrade.B,
            IsOverride = true
        });
    }

    if (req.Fy2Eps.HasValue && req.Fy2PeriodEnd.HasValue)
    {
        db.EpsEstimates.Add(new EpsEstimate
        {
            CompanyId = companyId,
            FiscalYear = req.Fy2PeriodEnd.Value.Year,
            FiscalPeriodEnd = req.Fy2PeriodEnd.Value,
            Basis = req.Fy2Basis ?? EpsBasis.Adjusted,
            EpsValue = req.Fy2Eps.Value,
            Growth3Y5YCagr = req.Consensus3To5YrCagr,
            AnalystCount = req.AnalystCount,
            SourceType = EstimateSourceType.Consensus,
            Grade = EvidenceGrade.B,
            IsOverride = true
        });
    }

    if (req.OwnEps.HasValue || req.OwnGrowthPct.HasValue || req.OwnTargetPe.HasValue || req.OwnTargetPeg.HasValue)
    {
        db.EpsEstimates.Add(new EpsEstimate
        {
            CompanyId = companyId,
            FiscalYear = DateTime.UtcNow.Year + 1,
            FiscalPeriodEnd = new DateOnly(DateTime.UtcNow.Year + 1, 12, 31),
            Basis = req.OwnBasis ?? EpsBasis.Adjusted,
            EpsValue = req.OwnEps,
            Growth3Y5YCagr = req.OwnGrowthPct,
            SourceType = EstimateSourceType.OwnScenario,
            Grade = EvidenceGrade.M,
            IsOverride = true,
            OwnTargetPe = req.OwnTargetPe,
            OwnTargetPeg = req.OwnTargetPeg
        });
    }

    await db.SaveChangesAsync(ct);
    await cache.RemoveByTagAsync("company-desk", ct);

    var latestPrice = await db.PriceSnapshots
        .Where(p => p.CompanyId == companyId)
        .OrderByDescending(p => p.PriceAt)
        .FirstOrDefaultAsync(ct);
    var valuation = await svc.ComputeValuationForCompanyAsync(company, latestPrice, ct);
    return Results.Ok(valuation);
}).WithName("UpsertValuationOverrides");

// Bloomberg 1BF Historical Forward P/E Chart
api.MapGet("/companies/{companyId:guid}/historical-pe", async (
    Guid companyId,
    string? range,
    string? frequency,
    HistoricalPeSeriesKind? seriesKind,
    DateOnly? from,
    DateOnly? to,
    CompanyDeskService svc,
    CancellationToken ct) =>
{
    var chart = await svc.GetHistoricalPeChartAsync(
        companyId,
        range ?? "5Y",
        frequency ?? "Daily",
        seriesKind,
        from,
        to,
        ct);
    return chart is null ? Results.NotFound() : Results.Ok(chart);
}).WithName("GetHistoricalPeChart");

api.MapPost("/companies/{companyId:guid}/historical-pe/import-csv", async (
    Guid companyId,
    IFormFile file,
    CompanyDeskService svc,
    CancellationToken ct) =>
{
    await using var stream = file.OpenReadStream();
    var imported = await svc.ImportHistorical1BfCsvAsync(companyId, stream, ct);
    return Results.Ok(new { imported });
}).DisableAntiforgery().WithName("ImportHistoricalPeCsv");

api.MapPatch("/companies/{companyId:guid}/thesis/target-pe", async (
    Guid companyId,
    UpdateTargetPeRequest req,
    StockResearchDbContext db,
    HybridCache cache,
    CancellationToken ct) =>
{
    var latest = await db.ThesisVersions
        .Where(t => t.CompanyId == companyId)
        .OrderByDescending(t => t.VersionNo)
        .FirstOrDefaultAsync(ct);

    if (latest is null)
    {
        db.ThesisVersions.Add(new ThesisVersion
        {
            CompanyId = companyId,
            VersionNo = 1,
            Status = ThesisStatus.Intact,
            WhyWatchOrOwn = "Target P/E reference set from 1BF chart.",
            TargetPeReference = req.TargetPeReference
        });
    }
    else
    {
        // Append-only: create new version with updated target_pe_reference
        db.ThesisVersions.Add(new ThesisVersion
        {
            CompanyId = companyId,
            VersionNo = latest.VersionNo + 1,
            Status = latest.Status,
            WhyWatchOrOwn = latest.WhyWatchOrOwn,
            TargetBuyValuation = latest.TargetBuyValuation,
            TargetPeReference = req.TargetPeReference,
            TargetBuyPrice = latest.TargetBuyPrice,
            BullMilestonesJson = latest.BullMilestonesJson,
            SellRedFlagsJson = latest.SellRedFlagsJson
        });
    }

    await db.SaveChangesAsync(ct);
    await cache.RemoveByTagAsync("company-desk", ct);
    return Results.Ok(new { targetPeReference = req.TargetPeReference });
}).WithName("UpdateThesisTargetPe");

// KPIs (zero DB migrations per KPI)
api.MapPost("/companies/{companyId:guid}/kpis", async (
    Guid companyId,
    UpsertKpiRequest req,
    StockResearchDbContext db,
    CancellationToken ct) =>
{
    var key = string.IsNullOrWhiteSpace(req.KpiKey)
        ? req.Label.Trim().ToLowerInvariant().Replace(" ", "_")
        : req.KpiKey.Trim();
    var kpi = new KpiDefinition
    {
        CompanyId = companyId,
        KpiKey = key,
        Label = req.Label.Trim(),
        Unit = req.Unit,
        DisplayOrder = req.DisplayOrder,
        IsSuggested = false
    };
    db.KpiDefinitions.Add(kpi);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/companies/{companyId}/kpis/{kpi.Id}", kpi);
}).WithName("CreateKpi");

api.MapPatch("/companies/{companyId:guid}/kpis/{kpiId:guid}", async (
    Guid companyId,
    Guid kpiId,
    UpsertKpiRequest req,
    StockResearchDbContext db,
    CancellationToken ct) =>
{
    var kpi = await db.KpiDefinitions.FirstOrDefaultAsync(k => k.Id == kpiId && k.CompanyId == companyId, ct);
    if (kpi is null) return Results.NotFound();
    kpi.Label = req.Label.Trim();
    kpi.Unit = req.Unit;
    kpi.DisplayOrder = req.DisplayOrder;
    await db.SaveChangesAsync(ct);
    return Results.Ok(kpi);
}).WithName("UpdateKpi");

api.MapDelete("/companies/{companyId:guid}/kpis/{kpiId:guid}", async (
    Guid companyId,
    Guid kpiId,
    StockResearchDbContext db,
    CancellationToken ct) =>
{
    var kpi = await db.KpiDefinitions.FirstOrDefaultAsync(k => k.Id == kpiId && k.CompanyId == companyId, ct);
    if (kpi is null) return Results.NotFound();
    db.KpiDefinitions.Remove(kpi);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).WithName("DeleteKpi");

api.MapPost("/companies/{companyId:guid}/kpis/{kpiId:guid}/observations", async (
    Guid companyId,
    Guid kpiId,
    AddKpiObservationRequest req,
    StockResearchDbContext db,
    CancellationToken ct) =>
{
    var obs = new KpiObservation
    {
        KpiDefinitionId = kpiId,
        PeriodLabel = req.PeriodLabel,
        NumericValue = req.NumericValue,
        TextValue = req.TextValue,
        Grade = req.Grade,
        SourceQuote = req.SourceQuote,
        PageRef = req.PageRef
    };
    db.KpiObservations.Add(obs);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/companies/{companyId}/kpis/{kpiId}/observations/{obs.Id}", obs);
}).WithName("AddKpiObservation");

// Thesis Card (append-only)
api.MapPost("/companies/{companyId:guid}/thesis", async (
    Guid companyId,
    CreateThesisVersionRequest req,
    StockResearchDbContext db,
    HybridCache cache,
    CancellationToken ct) =>
{
    var maxVer = await db.ThesisVersions
        .Where(t => t.CompanyId == companyId)
        .MaxAsync(t => (int?)t.VersionNo, ct) ?? 0;

    var version = new ThesisVersion
    {
        CompanyId = companyId,
        VersionNo = maxVer + 1,
        Status = req.Status,
        WhyWatchOrOwn = req.WhyWatchOrOwn,
        TargetBuyValuation = req.TargetBuyValuation,
        TargetPeReference = req.TargetPeReference,
        TargetBuyPrice = req.TargetBuyPrice,
        BullMilestonesJson = req.BullMilestonesJson,
        SellRedFlagsJson = req.SellRedFlagsJson
    };
    db.ThesisVersions.Add(version);
    await db.SaveChangesAsync(ct);
    await cache.RemoveByTagAsync("company-desk", ct);
    return Results.Created($"/api/companies/{companyId}/thesis/{version.Id}", version);
}).WithName("CreateThesisVersion");

// Open Questions
api.MapPost("/companies/{companyId:guid}/questions", async (
    Guid companyId,
    CreateOpenQuestionRequest req,
    StockResearchDbContext db,
    HybridCache cache,
    CancellationToken ct) =>
{
    var q = new OpenQuestion
    {
        CompanyId = companyId,
        QuestionText = req.QuestionText,
        Status = QuestionStatus.Open,
        Grade = req.Grade
    };
    db.OpenQuestions.Add(q);
    await db.SaveChangesAsync(ct);
    await cache.RemoveByTagAsync("company-desk", ct);
    return Results.Created($"/api/companies/{companyId}/questions/{q.Id}", q);
}).WithName("CreateOpenQuestion");

api.MapPatch("/companies/{companyId:guid}/questions/{questionId:guid}", async (
    Guid companyId,
    Guid questionId,
    ResolveOpenQuestionRequest req,
    StockResearchDbContext db,
    HybridCache cache,
    CancellationToken ct) =>
{
    var q = await db.OpenQuestions.FirstOrDefaultAsync(x => x.Id == questionId && x.CompanyId == companyId, ct);
    if (q is null) return Results.NotFound();
    q.Status = req.Status;
    q.ResolutionNote = req.ResolutionNote;
    q.Grade = req.Grade;
    q.ResolvedAt = req.Status == QuestionStatus.Resolved ? DateTimeOffset.UtcNow : null;
    await db.SaveChangesAsync(ct);
    await cache.RemoveByTagAsync("company-desk", ct);
    return Results.Ok(q);
}).WithName("ResolveOpenQuestion");

// 6-Column Earnings Log
api.MapPost("/companies/{companyId:guid}/earnings-log", async (
    Guid companyId,
    CreateEarningsLogRequest req,
    StockResearchDbContext db,
    CancellationToken ct) =>
{
    var entry = new EarningsLogEntry
    {
        CompanyId = companyId,
        PeriodLabel = req.PeriodLabel,
        ActualYoYQoQ = req.ActualYoYQoQ,
        ConsensusOrPriorGuidance = req.ConsensusOrPriorGuidance,
        NewGuidance = req.NewGuidance,
        AssumptionChanged = req.AssumptionChanged,
        SourceUrl = req.SourceUrl,
        SourceDate = req.SourceDate,
        Grade = req.Grade
    };
    db.EarningsLog.Add(entry);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/companies/{companyId}/earnings-log/{entry.Id}", entry);
}).WithName("CreateEarningsLogEntry");

// Old -> New Evidence Intake (immutable)
api.MapGet("/evidence", async (Guid? companyId, StockResearchDbContext db, CancellationToken ct) =>
{
    var query = db.EvidenceEntries.AsQueryable();
    if (companyId.HasValue)
    {
        query = query.Where(e => e.EntityId == companyId.Value);
    }

    var list = await query.OrderByDescending(e => e.RecordedAt).Take(100)
        .Select(e => new EvidenceEntryDto(
            e.Id, e.Panel, e.EntityType, e.EntityId,
            e.OldAssumption, e.NewEvidence, e.AffectedMetric,
            e.Grade.ToDbString(), e.SourceUrl, e.SourceDate, e.RecordedAt))
        .ToListAsync(ct);
    return Results.Ok(list);
}).WithName("ListEvidenceEntries");

api.MapPost("/evidence", async (
    CreateEvidenceEntryRequest req,
    StockResearchDbContext db,
    CancellationToken ct) =>
{
    var entry = new EvidenceEntry
    {
        Panel = req.Panel,
        EntityType = req.EntityType,
        EntityId = req.EntityId,
        OldAssumption = req.OldAssumption,
        NewEvidence = req.NewEvidence,
        AffectedMetric = req.AffectedMetric,
        Grade = req.Grade,
        SourceUrl = req.SourceUrl,
        SourceDate = req.SourceDate
    };
    db.EvidenceEntries.Add(entry);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/evidence/{entry.Id}", entry);
}).WithName("CreateEvidenceEntry");

// SEC EDGAR Sync, Filing Upload, 1-Page Brief & Grounded Q&A
api.MapPost("/companies/{companyId:guid}/sync-edgar", async (
    Guid companyId,
    CompanyDeskService svc,
    CancellationToken ct) =>
{
    var inserted = await svc.SyncSecEdgarFactsAsync(companyId, ct);
    return Results.Ok(new { factsInserted = inserted });
}).WithName("SyncSecEdgar");

api.MapPost("/companies/{companyId:guid}/filings/upload", async (
    Guid companyId,
    IFormFile file,
    CompanyDeskService svc,
    CancellationToken ct) =>
{
    await using var stream = file.OpenReadStream();
    var (blob, chunkCount) = await svc.UploadAndChunkFilingAsync(
        companyId,
        file.FileName,
        file.ContentType ?? "application/octet-stream",
        stream,
        ct);
    return Results.Ok(new { blobId = blob.Id, sha256 = blob.Sha256, chunkCount });
}).DisableAntiforgery().WithName("UploadFiling");

api.MapPost("/companies/{companyId:guid}/filings/{blobId:guid}/distill", async (
    Guid companyId,
    Guid blobId,
    string? filingType,
    string? periodLabel,
    CompanyDeskService svc,
    CancellationToken ct) =>
{
    var brief = await svc.DistillBriefAsync(
        companyId,
        blobId,
        filingType ?? "10-Q / Deck",
        periodLabel ?? "Latest",
        ct);
    return brief is null ? Results.NotFound() : Results.Ok(brief);
}).WithName("DistillFilingBrief");

api.MapPost("/companies/{companyId:guid}/qa", async (
    Guid companyId,
    FilingQaRequest req,
    CompanyDeskService svc,
    CancellationToken ct) =>
{
    var answer = await svc.AnswerCompanyQuestionAsync(companyId, req.Question, ct);
    return answer is null ? Results.NotFound() : Results.Ok(answer);
}).WithName("AskCompanyFilingQa");

app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
