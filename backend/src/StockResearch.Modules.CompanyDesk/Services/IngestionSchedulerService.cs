using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StockResearch.Core.Domain;
using StockResearch.Core.Entities;
using StockResearch.Core.Interfaces;
using StockResearch.Core.Valuation;
using StockResearch.Modules.CompanyDesk.Data;
using StockResearch.Modules.CompanyDesk.Entities;

namespace StockResearch.Modules.CompanyDesk.Services;

public sealed class IngestionCoordinator(
    IServiceScopeFactory scopeFactory,
    HybridCache cache,
    ILogger<IngestionCoordinator> logger)
{
    private static readonly SemaphoreSlim SyncLock = new(1, 1);

    public async Task<IngestionRun> RefreshNowAsync(string trigger = "ManualRefresh", CancellationToken ct = default)
    {
        if (!await SyncLock.WaitAsync(TimeSpan.FromSeconds(2), ct))
        {
            return new IngestionRun
            {
                ProviderName = trigger,
                Status = IngestionStatus.Partial,
                ErrorMessage = "Sync already in progress."
            };
        }

        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<StockResearchDbContext>();
            var marketProvider = scope.ServiceProvider.GetRequiredService<IMarketDataProvider>();
            var blobArchive = scope.ServiceProvider.GetRequiredService<IBlobArchive>();

            var job = await db.IngestionJobs.FirstOrDefaultAsync(j => j.JobKey == "company-desk-daily-sync", ct);
            if (job is null)
            {
                job = new IngestionJob
                {
                    JobKey = "company-desk-daily-sync",
                    Description = "Daily post-market prices, 1BF point-in-time snapshot capture, and SEC EDGAR check",
                    CronOrInterval = "Daily 16:30 ET + Refresh Now",
                    IsEnabled = true
                };
                db.IngestionJobs.Add(job);
                await db.SaveChangesAsync(ct);
            }

            job.LastStartedAt = DateTimeOffset.UtcNow;
            var run = new IngestionRun
            {
                JobId = job.Id,
                ProviderName = $"{marketProvider.ProviderName}+{trigger}",
                Status = IngestionStatus.Running,
                StartedAt = DateTimeOffset.UtcNow
            };
            db.IngestionRuns.Add(run);
            await db.SaveChangesAsync(ct);

            var upserted = 0;
            var errors = new List<string>();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var companies = await db.Companies.Where(c => c.ValuationEnabled).ToListAsync(ct);
            foreach (var company in companies)
            {
                try
                {
                    var quote = await marketProvider.GetQuoteAsync(company.Ticker, ct);
                    if (quote.Price is > 0)
                    {
                        Guid? rawBlobId = null;
                        if (!string.IsNullOrWhiteSpace(quote.RawJson))
                        {
                            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(quote.RawJson));
                            var blobPath = $"market/{company.Ticker}/{today:yyyy-MM-dd}/quote.json";
                            var uploaded = await blobArchive.UploadAsync(
                                AzureBlobArchive.RawSnapshotsContainer,
                                blobPath,
                                ms,
                                "application/json",
                                ct);

                            var existingBlob = await db.DocumentBlobs.FirstOrDefaultAsync(b => b.Sha256 == uploaded.Sha256, ct);
                            if (existingBlob is null)
                            {
                                existingBlob = new DocumentBlob
                                {
                                    Container = uploaded.Container,
                                    BlobPath = uploaded.BlobPath,
                                    Sha256 = uploaded.Sha256,
                                    FileName = $"{company.Ticker}-quote.json",
                                    ContentType = "application/json",
                                    ByteSize = uploaded.ByteSize
                                };
                                db.DocumentBlobs.Add(existingBlob);
                                await db.SaveChangesAsync(ct);
                            }
                            rawBlobId = existingBlob.Id;
                        }

                        db.PriceSnapshots.Add(new PriceSnapshot
                        {
                            CompanyId = company.Id,
                            Price = quote.Price,
                            PriceAt = quote.PriceAt ?? DateTimeOffset.UtcNow,
                            Provider = quote.Provider,
                            IsManual = false,
                            RawBlobId = rawBlobId
                        });

                        var barExists = await db.DailyPriceBars.AnyAsync(
                            b => b.CompanyId == company.Id && b.TradeDate == today, ct);
                        if (!barExists)
                        {
                            db.DailyPriceBars.Add(new DailyPriceBar
                            {
                                CompanyId = company.Id,
                                TradeDate = today,
                                ClosePrice = quote.Price.Value,
                                Currency = "USD",
                                Provider = quote.Provider
                            });
                        }

                        // Tier 1: Daily Point-in-Time 1BF snapshot accumulation when consensus FY1/FY2 exist
                        var estimates = await db.EpsEstimates
                            .Where(e => e.CompanyId == company.Id && e.SourceType == EstimateSourceType.Consensus && e.EpsValue != null)
                            .OrderBy(e => e.FiscalYear)
                            .Take(2)
                            .ToListAsync(ct);

                        if (estimates.Count == 2)
                        {
                            var fy1 = estimates[0];
                            var fy2 = estimates[1];
                            var pitExists = await db.HistoricalForwardPeSeries.AnyAsync(
                                h => h.CompanyId == company.Id &&
                                     h.SeriesKind == HistoricalPeSeriesKind.PointInTime1BF &&
                                     h.AsOfDate == today,
                                ct);
                            if (!pitExists)
                            {
                                db.ConsensusEpsHistory.Add(new ConsensusEpsHistory
                                {
                                    CompanyId = company.Id,
                                    AsOfDate = today,
                                    Fy1PeriodEnd = fy1.FiscalPeriodEnd,
                                    Fy1Eps = fy1.EpsValue!.Value,
                                    Fy2PeriodEnd = fy2.FiscalPeriodEnd,
                                    Fy2Eps = fy2.EpsValue!.Value,
                                    SourceKind = ConsensusHistorySourceKind.PointInTimeConsensus,
                                    Grade = EvidenceGrade.AMinus,
                                    RawBlobId = rawBlobId
                                });

                                var computed = HistoricalPeCalculator.ComputePointInTime1BF(
                                    today,
                                    quote.Price.Value,
                                    fy1.FiscalPeriodEnd,
                                    fy1.EpsValue.Value,
                                    fy2.EpsValue.Value,
                                    HistoricalPeSeriesKind.PointInTime1BF,
                                    EvidenceGrade.AMinus,
                                    "DailyAutoCapture",
                                    rawBlobId);

                                if (computed is not null)
                                {
                                    db.HistoricalForwardPeSeries.Add(new HistoricalForwardPePoint
                                    {
                                        CompanyId = company.Id,
                                        AsOfDate = computed.AsOfDate,
                                        ClosePrice = computed.ClosePrice,
                                        NtmEps = computed.NtmEps,
                                        Fy1Weight = computed.Fy1Weight,
                                        Fy2Weight = computed.Fy2Weight,
                                        ForwardPe = computed.ForwardPe,
                                        SeriesKind = computed.SeriesKind,
                                        Grade = computed.Grade,
                                        MethodologyNote = computed.MethodologyNote,
                                        SourceProvider = computed.SourceProvider,
                                        RawBlobId = computed.RawBlobId
                                    });
                                }
                            }
                        }

                        upserted++;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Sync failed for {Ticker}", company.Ticker);
                    errors.Add($"{company.Ticker}: {ex.Message}");
                }
            }

            run.RecordsUpserted = upserted;
            run.CompletedAt = DateTimeOffset.UtcNow;
            run.Status = errors.Count == 0 ? IngestionStatus.Succeeded : IngestionStatus.Partial;
            run.ErrorMessage = errors.Count > 0 ? string.Join("; ", errors.Take(5)) : null;

            job.LastCompletedAt = run.CompletedAt;
            job.LastStatus = run.Status;
            job.LastError = run.ErrorMessage;

            await db.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync("company-desk", ct);
            return run;
        }
        finally
        {
            SyncLock.Release();
        }
    }
}

public sealed class IngestionSchedulerService(
    IngestionCoordinator coordinator,
    ILogger<IngestionSchedulerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Periodic background sync every 6 hours (prices + SEC check); immediate manual sync via Refresh Now
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
                await coordinator.RefreshNowAsync("ScheduledBackgroundSync", stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduled background sync error");
            }
        }
    }
}
