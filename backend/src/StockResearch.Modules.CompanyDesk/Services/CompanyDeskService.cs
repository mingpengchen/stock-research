using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using StockResearch.Core.Domain;
using StockResearch.Core.Entities;
using StockResearch.Core.Interfaces;
using StockResearch.Core.Valuation;
using StockResearch.Modules.CompanyDesk.Contracts;
using StockResearch.Modules.CompanyDesk.Data;
using StockResearch.Modules.CompanyDesk.Entities;

namespace StockResearch.Modules.CompanyDesk.Services;

public sealed class CompanyDeskService(
    StockResearchDbContext db,
    IBlobArchive blobArchive,
    IFilingProvider filingProvider,
    IAiProvider aiProvider,
    HybridCache cache)
{
    public async Task<IReadOnlyList<WatchlistCompanyDto>> GetWatchlistAsync(CancellationToken ct)
    {
        return await cache.GetOrCreateAsync(
            "watchlist-all",
            async token =>
            {
                var companies = await db.Companies
                    .OrderBy(c => c.WatchlistGroup)
                    .ThenBy(c => c.Ticker)
                    .ToListAsync(token);

                var result = new List<WatchlistCompanyDto>(companies.Count);
                foreach (var c in companies)
                {
                    var latestPrice = await db.PriceSnapshots
                        .Where(p => p.CompanyId == c.Id)
                        .OrderByDescending(p => p.PriceAt)
                        .FirstOrDefaultAsync(token);

                    var latestThesis = await db.ThesisVersions
                        .Where(t => t.CompanyId == c.Id)
                        .OrderByDescending(t => t.VersionNo)
                        .FirstOrDefaultAsync(token);

                    var openQCount = await db.OpenQuestions
                        .CountAsync(q => q.CompanyId == c.Id && q.Status == QuestionStatus.Open, token);

                    ValuationResult? val = null;
                    if (c.ValuationEnabled)
                    {
                        val = await ComputeValuationForCompanyAsync(c, latestPrice, token);
                    }

                    decimal? distPct = null;
                    if (latestPrice?.Price is > 0 && latestThesis?.TargetBuyPrice is > 0)
                    {
                        distPct = Math.Round(
                            ((latestPrice.Price.Value - latestThesis.TargetBuyPrice.Value) / latestThesis.TargetBuyPrice.Value) * 100m,
                            2,
                            MidpointRounding.AwayFromZero);
                    }

                    result.Add(new WatchlistCompanyDto(
                        c.Id,
                        c.Ticker,
                        c.Cik,
                        c.Name,
                        c.WatchlistGroup,
                        c.IsHolding,
                        c.ValuationEnabled,
                        c.PreferredGrowthBasis,
                        latestPrice?.Price,
                        latestPrice?.PriceAt,
                        val?.NtmPe,
                        val?.ForwardPeg,
                        latestThesis?.TargetBuyPrice ?? val?.OwnImpliedTargetBuyPrice,
                        distPct,
                        openQCount,
                        latestThesis?.Status));
                }

                return (IReadOnlyList<WatchlistCompanyDto>)result;
            },
            tags: ["company-desk"],
            cancellationToken: ct);
    }

    public async Task<CompanyDetailDto?> GetCompanyDetailAsync(Guid companyId, CancellationToken ct)
    {
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == companyId, ct);
        if (c is null) return null;

        var latestPrice = await db.PriceSnapshots
            .Where(p => p.CompanyId == c.Id)
            .OrderByDescending(p => p.PriceAt)
            .FirstOrDefaultAsync(ct);

        var valuation = c.ValuationEnabled
            ? await ComputeValuationForCompanyAsync(c, latestPrice, ct)
            : null;

        var thesisHistory = await db.ThesisVersions
            .Where(t => t.CompanyId == c.Id)
            .OrderByDescending(t => t.VersionNo)
            .Select(t => new ThesisVersionDto(
                t.Id, t.VersionNo, t.Status, t.WhyWatchOrOwn, t.TargetBuyValuation,
                t.TargetPeReference, t.TargetBuyPrice, t.BullMilestonesJson, t.SellRedFlagsJson, t.RecordedAt))
            .ToListAsync(ct);

        var kpis = await db.KpiDefinitions
            .Where(k => k.CompanyId == c.Id)
            .OrderBy(k => k.DisplayOrder)
            .ToListAsync(ct);

        var kpiIds = kpis.Select(k => k.Id).ToList();
        var obs = await db.KpiObservations
            .Where(o => kpiIds.Contains(o.KpiDefinitionId))
            .OrderByDescending(o => o.RecordedAt)
            .ToListAsync(ct);

        var kpiDtos = kpis.Select(k => new KpiDefinitionDto(
            k.Id,
            k.KpiKey,
            k.Label,
            k.Unit,
            k.DisplayOrder,
            k.IsSuggested,
            obs.Where(o => o.KpiDefinitionId == k.Id)
                .Select(o => new KpiObservationDto(
                    o.Id, o.PeriodLabel, o.NumericValue, o.TextValue,
                    o.Grade.ToDbString(), o.SourceQuote, o.PageRef, o.RecordedAt))
                .ToList()))
            .ToList();

        var questions = await db.OpenQuestions
            .Where(q => q.CompanyId == c.Id)
            .OrderBy(q => q.Status)
            .ThenByDescending(q => q.CreatedAt)
            .Select(q => new OpenQuestionDto(
                q.Id, q.QuestionText, q.Status, q.ResolutionNote,
                q.Grade.ToDbString(), q.CreatedAt, q.ResolvedAt))
            .ToListAsync(ct);

        var earnings = await db.EarningsLog
            .Where(e => e.CompanyId == c.Id)
            .OrderByDescending(e => e.RecordedAt)
            .Select(e => new EarningsLogDto(
                e.Id, e.PeriodLabel, e.ActualYoYQoQ, e.ConsensusOrPriorGuidance,
                e.NewGuidance, e.AssumptionChanged, e.SourceUrl, e.SourceDate,
                e.Grade.ToDbString(), e.RecordedAt))
            .ToListAsync(ct);

        var briefs = await db.FilingBriefs
            .Where(b => b.CompanyId == c.Id)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new FilingBriefDto(
                b.Id, b.BlobId, b.FilingType, b.PeriodLabel,
                b.KpiScorecardJson, b.QoqChangesJson, b.ThesisVerdict,
                b.ModelName, b.CreatedAt))
            .ToListAsync(ct);

        var evidence = await db.EvidenceEntries
            .Where(e => e.EntityId == c.Id)
            .OrderByDescending(e => e.RecordedAt)
            .Select(e => new EvidenceEntryDto(
                e.Id, e.Panel, e.EntityType, e.EntityId,
                e.OldAssumption, e.NewEvidence, e.AffectedMetric,
                e.Grade.ToDbString(), e.SourceUrl, e.SourceDate, e.RecordedAt))
            .ToListAsync(ct);

        return new CompanyDetailDto(
            c.Id,
            c.Ticker,
            c.Cik,
            c.Name,
            c.WatchlistGroup,
            c.IsHolding,
            c.ValuationEnabled,
            c.PreferredGrowthBasis,
            valuation,
            thesisHistory.FirstOrDefault(),
            thesisHistory,
            kpiDtos,
            questions,
            earnings,
            briefs,
            evidence);
    }

    public async Task<ValuationResult> ComputeValuationForCompanyAsync(
        Company company,
        PriceSnapshot? latestPrice,
        CancellationToken ct)
    {
        var consensus = await db.EpsEstimates
            .Where(e => e.CompanyId == company.Id && e.SourceType == EstimateSourceType.Consensus)
            .OrderBy(e => e.FiscalYear)
            .ThenByDescending(e => e.RecordedAt)
            .ToListAsync(ct);

        var fy1 = consensus.GroupBy(e => e.FiscalYear).Select(g => g.First()).Take(2).ToList();
        var est1 = fy1.ElementAtOrDefault(0);
        var est2 = fy1.ElementAtOrDefault(1);

        var own = await db.EpsEstimates
            .Where(e => e.CompanyId == company.Id && e.SourceType == EstimateSourceType.OwnScenario)
            .OrderByDescending(e => e.RecordedAt)
            .FirstOrDefaultAsync(ct);

        var fiveYearsAgo = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-5));
        var histValues = await db.HistoricalForwardPeSeries
            .Where(h => h.CompanyId == company.Id && h.AsOfDate >= fiveYearsAgo)
            .Select(h => h.ForwardPe)
            .ToListAsync(ct);

        var input = new ValuationInput(
            Price: latestPrice?.Price,
            PriceAt: latestPrice?.PriceAt,
            AsOfDate: DateOnly.FromDateTime(DateTime.UtcNow),
            Fy1PeriodEnd: est1?.FiscalPeriodEnd,
            Fy1Eps: est1?.EpsValue,
            Fy1Basis: est1?.Basis,
            Fy2PeriodEnd: est2?.FiscalPeriodEnd,
            Fy2Eps: est2?.EpsValue,
            Fy2Basis: est2?.Basis,
            ConsensusNextYearGrowthPct: null,
            Consensus3To5YrCagrPct: est1?.Growth3Y5YCagr,
            AnalystCount: est1?.AnalystCount,
            SelectedGrowthBasis: company.PreferredGrowthBasis,
            OwnEps: own?.EpsValue,
            OwnGrowthPct: own?.Growth3Y5YCagr,
            OwnTargetPe: own?.OwnTargetPe,
            OwnTargetPeg: own?.OwnTargetPeg,
            OwnBasis: own?.Basis,
            HistoricalPeValues: histValues);

        return ValuationEngine.Compute(input);
    }

    public async Task<HistoricalPeChartResponse?> GetHistoricalPeChartAsync(
        Guid companyId,
        string range = "5Y",
        string frequency = "Daily",
        HistoricalPeSeriesKind? seriesKind = null,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken ct = default)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null) return null;

        var endDate = to ?? await db.HistoricalForwardPeSeries
            .Where(h => h.CompanyId == companyId)
            .MaxAsync(h => (DateOnly?)h.AsOfDate, ct) ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var startDate = from ?? range.ToUpperInvariant() switch
        {
            "1D" => endDate.AddDays(-1),
            "3D" => endDate.AddDays(-3),
            "1M" => endDate.AddMonths(-1),
            "6M" => endDate.AddMonths(-6),
            "YTD" => new DateOnly(endDate.Year, 1, 1),
            "1Y" => endDate.AddYears(-1),
            "5Y" => endDate.AddYears(-5),
            _ => DateOnly.MinValue
        };

        var query = db.HistoricalForwardPeSeries
            .Where(h => h.CompanyId == companyId && h.AsOfDate >= startDate && h.AsOfDate <= endDate);

        if (seriesKind.HasValue)
        {
            query = query.Where(h => h.SeriesKind == seriesKind.Value);
        }

        var rawPoints = await query
            .OrderBy(h => h.AsOfDate)
            .ToListAsync(ct);

        var filtered = frequency.Equals("Weekly", StringComparison.OrdinalIgnoreCase)
            ? rawPoints.GroupBy(p => ISOWeek.GetWeekOfYear(p.AsOfDate.ToDateTime(TimeOnly.MinValue)) + p.AsOfDate.Year * 100)
                .Select(g => g.Last())
                .ToList()
            : rawPoints;

        var activeKind = filtered.LastOrDefault()?.SeriesKind ?? seriesKind ?? HistoricalPeSeriesKind.PointInTime1BF;
        var activeGrade = filtered.LastOrDefault()?.Grade.ToDbString() ?? "C";
        var note = filtered.LastOrDefault()?.MethodologyNote ?? "No historical 1BF points recorded yet.";
        var currentPe = filtered.LastOrDefault()?.ForwardPe;
        var stats = ValuationEngine.ComputeHistoricalStats(filtered.Select(p => p.ForwardPe).ToList(), currentPe);

        var latestThesis = await db.ThesisVersions
            .Where(t => t.CompanyId == companyId)
            .OrderByDescending(t => t.VersionNo)
            .FirstOrDefaultAsync(ct);

        var pointDtos = filtered.Select(p => new HistoricalPePointDto(
            p.AsOfDate,
            p.ClosePrice,
            p.NtmEps,
            p.Fy1Weight,
            p.Fy2Weight,
            p.ForwardPe,
            p.SeriesKind,
            p.Grade.ToDbString(),
            p.MethodologyNote,
            p.SourceProvider)).ToList();

        return new HistoricalPeChartResponse(
            company.Id,
            company.Ticker,
            range,
            frequency,
            activeKind,
            activeGrade,
            note,
            latestThesis?.TargetPeReference,
            stats,
            pointDtos);
    }

    public async Task<int> ImportHistorical1BfCsvAsync(Guid companyId, Stream csvStream, CancellationToken ct)
    {
        using var reader = new StreamReader(csvStream, Encoding.UTF8);
        var count = 0;
        var header = await reader.ReadLineAsync(ct);
        if (header is null) return 0;

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync(ct);
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = line.Split(',');
            if (cols.Length < 4) continue;

            if (!DateOnly.TryParse(cols[0].Trim(), out var asOfDate) ||
                !decimal.TryParse(cols[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var closePrice) ||
                !decimal.TryParse(cols[2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var fy1Eps) ||
                !decimal.TryParse(cols[3].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var fy2Eps))
            {
                continue;
            }

            var fy1End = cols.Length >= 5 && DateOnly.TryParse(cols[4].Trim(), out var parsedEnd)
                ? parsedEnd
                : new DateOnly(asOfDate.Year, 12, 31);

            var point = HistoricalPeCalculator.ComputePointInTime1BF(
                asOfDate,
                closePrice,
                fy1End,
                fy1Eps,
                fy2Eps,
                HistoricalPeSeriesKind.Imported1BF,
                EvidenceGrade.AMinus,
                "CsvImport");

            if (point is null) continue;

            var existing = await db.HistoricalForwardPeSeries.FirstOrDefaultAsync(
                h => h.CompanyId == companyId &&
                     h.SeriesKind == HistoricalPeSeriesKind.Imported1BF &&
                     h.AsOfDate == asOfDate,
                ct);

            if (existing is null)
            {
                db.HistoricalForwardPeSeries.Add(new HistoricalForwardPePoint
                {
                    CompanyId = companyId,
                    AsOfDate = point.AsOfDate,
                    ClosePrice = point.ClosePrice,
                    NtmEps = point.NtmEps,
                    Fy1Weight = point.Fy1Weight,
                    Fy2Weight = point.Fy2Weight,
                    ForwardPe = point.ForwardPe,
                    SeriesKind = point.SeriesKind,
                    Grade = point.Grade,
                    MethodologyNote = point.MethodologyNote,
                    SourceProvider = point.SourceProvider
                });
                count++;
            }
        }

        await db.SaveChangesAsync(ct);
        await cache.RemoveByTagAsync("company-desk", ct);
        return count;
    }

    public async Task<int> SyncSecEdgarFactsAsync(Guid companyId, CancellationToken ct)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null || string.IsNullOrWhiteSpace(company.Cik)) return 0;

        var (rawJson, facts) = await filingProvider.GetCompanyFactsAsync(company.Cik, ct);
        using var ms = new MemoryStream(Encoding.UTF8.GetBytes(rawJson));
        var blobPath = $"sec/{company.Ticker}/{DateTime.UtcNow:yyyy-MM-dd}/companyfacts.json";
        var uploaded = await blobArchive.UploadAsync(AzureBlobArchive.RawSnapshotsContainer, blobPath, ms, "application/json", ct);

        var blob = await db.DocumentBlobs.FirstOrDefaultAsync(b => b.Sha256 == uploaded.Sha256, ct);
        if (blob is null)
        {
            blob = new DocumentBlob
            {
                Container = uploaded.Container,
                BlobPath = uploaded.BlobPath,
                Sha256 = uploaded.Sha256,
                FileName = $"{company.Ticker}-companyfacts.json",
                ContentType = "application/json",
                ByteSize = uploaded.ByteSize
            };
            db.DocumentBlobs.Add(blob);
            await db.SaveChangesAsync(ct);
        }

        var inserted = 0;
        foreach (var f in facts.TakeLast(120))
        {
            var exists = await db.FinancialFacts.AnyAsync(x =>
                x.CompanyId == company.Id &&
                x.XbrlTag == f.XbrlTag &&
                x.FiscalYear == f.FiscalYear &&
                x.FiscalPeriod == f.FiscalPeriod &&
                x.AccessionNo == f.AccessionNo,
                ct);
            if (!exists)
            {
                db.FinancialFacts.Add(new FinancialFact
                {
                    CompanyId = company.Id,
                    XbrlTag = f.XbrlTag,
                    FiscalYear = f.FiscalYear,
                    FiscalPeriod = f.FiscalPeriod,
                    Basis = f.Basis,
                    Value = f.Value,
                    Unit = f.Unit,
                    AccessionNo = f.AccessionNo,
                    FiledDate = f.FiledDate,
                    Grade = f.Grade,
                    RawBlobId = blob.Id
                });
                inserted++;
            }
        }

        await db.SaveChangesAsync(ct);
        return inserted;
    }

    public async Task<(DocumentBlob Blob, int ChunkCount)> UploadAndChunkFilingAsync(
        Guid companyId,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        using var uploadStream = new MemoryStream(bytes);
        var blobPath = $"company/{companyId}/{DateTime.UtcNow:yyyyMMddHHmmss}-{fileName}";
        var uploaded = await blobArchive.UploadAsync(AzureBlobArchive.FilingsContainer, blobPath, uploadStream, contentType, ct);

        var blob = await db.DocumentBlobs.FirstOrDefaultAsync(b => b.Sha256 == uploaded.Sha256, ct);
        if (blob is null)
        {
            blob = new DocumentBlob
            {
                Container = uploaded.Container,
                BlobPath = uploaded.BlobPath,
                Sha256 = uploaded.Sha256,
                FileName = fileName,
                ContentType = contentType,
                ByteSize = uploaded.ByteSize
            };
            db.DocumentBlobs.Add(blob);
            await db.SaveChangesAsync(ct);
        }

        var existingChunks = await db.DocumentChunks.AnyAsync(c => c.CompanyId == companyId && c.BlobId == blob.Id, ct);
        if (existingChunks)
        {
            var count = await db.DocumentChunks.CountAsync(c => c.CompanyId == companyId && c.BlobId == blob.Id, ct);
            return (blob, count);
        }

        IReadOnlyList<(int PageNo, string? Heading, string Text)> chunks;
        if (fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            using var pdfStream = new MemoryStream(bytes);
            chunks = DocumentChunker.ExtractPdfChunks(pdfStream);
        }
        else
        {
            var rawText = Encoding.UTF8.GetString(bytes);
            chunks = DocumentChunker.ExtractTextOrHtmlChunks(rawText);
        }

        for (var i = 0; i < chunks.Count; i++)
        {
            db.DocumentChunks.Add(new DocumentChunk
            {
                CompanyId = companyId,
                BlobId = blob.Id,
                ChunkIndex = i,
                PageNo = chunks[i].PageNo,
                SectionHeading = chunks[i].Heading,
                ContentText = chunks[i].Text
            });
        }

        await db.SaveChangesAsync(ct);
        return (blob, chunks.Count);
    }

    public async Task<FilingBriefDto?> DistillBriefAsync(
        Guid companyId,
        Guid blobId,
        string filingType,
        string periodLabel,
        CancellationToken ct)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null) return null;

        var chunks = await db.DocumentChunks
            .Where(c => c.CompanyId == companyId && c.BlobId == blobId)
            .OrderBy(c => c.ChunkIndex)
            .Select(c => new ValueTuple<int, string?, string>(c.PageNo, c.SectionHeading, c.ContentText))
            .ToListAsync(ct);

        var kpis = await db.KpiDefinitions
            .Where(k => k.CompanyId == companyId)
            .OrderBy(k => k.DisplayOrder)
            .Select(k => k.Label)
            .ToListAsync(ct);

        var openQs = await db.OpenQuestions
            .Where(q => q.CompanyId == companyId && q.Status == QuestionStatus.Open)
            .Select(q => q.QuestionText)
            .ToListAsync(ct);

        var latestThesis = await db.ThesisVersions
            .Where(t => t.CompanyId == companyId)
            .OrderByDescending(t => t.VersionNo)
            .FirstOrDefaultAsync(ct);

        var draft = await aiProvider.GenerateFilingBriefAsync(
            company.Ticker,
            company.Name,
            latestThesis?.WhyWatchOrOwn ?? "No thesis recorded yet.",
            kpis,
            openQs,
            chunks,
            ct);

        var brief = new FilingBrief
        {
            CompanyId = companyId,
            BlobId = blobId,
            FilingType = filingType,
            PeriodLabel = periodLabel,
            KpiScorecardJson = JsonSerializer.Serialize(draft.KpiScorecard),
            QoqChangesJson = JsonSerializer.Serialize(draft.QoqChanges),
            ThesisVerdict = draft.ThesisVerdict,
            ModelName = draft.ModelName
        };

        db.FilingBriefs.Add(brief);
        await db.SaveChangesAsync(ct);

        return new FilingBriefDto(
            brief.Id, brief.BlobId, brief.FilingType, brief.PeriodLabel,
            brief.KpiScorecardJson, brief.QoqChangesJson, brief.ThesisVerdict,
            brief.ModelName, brief.CreatedAt);
    }

    public async Task<FilingQaAnswer?> AnswerCompanyQuestionAsync(Guid companyId, string question, CancellationToken ct)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null) return null;

        var chunks = await db.DocumentChunks
            .Where(c => c.CompanyId == companyId &&
                        c.SearchTsv != null &&
                        c.SearchTsv.Matches(EF.Functions.WebSearchToTsQuery("english", question)))
            .Take(6)
            .Select(c => new ValueTuple<int, string?, string>(c.PageNo, c.SectionHeading, c.ContentText))
            .ToListAsync(ct);

        if (chunks.Count == 0)
        {
            chunks = await db.DocumentChunks
                .Where(c => c.CompanyId == companyId)
                .OrderBy(c => c.ChunkIndex)
                .Take(4)
                .Select(c => new ValueTuple<int, string?, string>(c.PageNo, c.SectionHeading, c.ContentText))
                .ToListAsync(ct);
        }

        return await aiProvider.AnswerFilingQuestionAsync(company.Ticker, question, chunks, ct);
    }
}
