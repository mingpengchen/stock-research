using StockResearch.Core.Domain;
using StockResearch.Core.Valuation;

namespace StockResearch.Modules.CompanyDesk.Contracts;

public sealed record WatchlistCompanyDto(
    Guid Id,
    string Ticker,
    string? Cik,
    string Name,
    string WatchlistGroup,
    bool IsHolding,
    bool ValuationEnabled,
    GrowthBasis PreferredGrowthBasis,
    decimal? Price,
    DateTimeOffset? PriceAt,
    decimal? NtmPe,
    decimal? ForwardPeg,
    decimal? TargetBuyPrice,
    decimal? DistanceToTargetPct,
    int OpenQuestionsCount,
    ThesisStatus? ThesisStatus);

public sealed record CreateCompanyRequest(
    string Ticker,
    string? Cik,
    string Name,
    string WatchlistGroup,
    bool IsHolding,
    bool ValuationEnabled);

public sealed record UpdateCompanyRequest(
    string? WatchlistGroup,
    bool? IsHolding,
    bool? ValuationEnabled,
    GrowthBasis? PreferredGrowthBasis);

public sealed record CompanyDetailDto(
    Guid Id,
    string Ticker,
    string? Cik,
    string Name,
    string WatchlistGroup,
    bool IsHolding,
    bool ValuationEnabled,
    GrowthBasis PreferredGrowthBasis,
    ValuationResult? Valuation,
    ThesisVersionDto? LatestThesis,
    IReadOnlyList<ThesisVersionDto> ThesisHistory,
    IReadOnlyList<KpiDefinitionDto> Kpis,
    IReadOnlyList<OpenQuestionDto> OpenQuestions,
    IReadOnlyList<EarningsLogDto> EarningsLog,
    IReadOnlyList<FilingBriefDto> FilingBriefs,
    IReadOnlyList<EvidenceEntryDto> EvidenceEntries);

public sealed record UpsertOverridesRequest(
    decimal? ManualPrice,
    DateOnly? Fy1PeriodEnd,
    decimal? Fy1Eps,
    EpsBasis? Fy1Basis,
    DateOnly? Fy2PeriodEnd,
    decimal? Fy2Eps,
    EpsBasis? Fy2Basis,
    decimal? Consensus3To5YrCagr,
    int? AnalystCount,
    decimal? OwnEps,
    decimal? OwnGrowthPct,
    decimal? OwnTargetPe,
    decimal? OwnTargetPeg,
    EpsBasis? OwnBasis,
    GrowthBasis? SelectedGrowthBasis);

public sealed record HistoricalPePointDto(
    DateOnly AsOfDate,
    decimal ClosePrice,
    decimal NtmEps,
    decimal Fy1Weight,
    decimal Fy2Weight,
    decimal ForwardPe,
    HistoricalPeSeriesKind SeriesKind,
    string Grade,
    string MethodologyNote,
    string SourceProvider);

public sealed record HistoricalPeChartResponse(
    Guid CompanyId,
    string Ticker,
    string Range,
    string Frequency,
    HistoricalPeSeriesKind ActiveSeriesKind,
    string ActiveGrade,
    string MethodologyNote,
    decimal? TargetPeReference,
    HistoricalPeStats Stats,
    IReadOnlyList<HistoricalPePointDto> Points);

public sealed record UpdateTargetPeRequest(decimal? TargetPeReference);

public sealed record KpiObservationDto(
    Guid Id,
    string PeriodLabel,
    decimal? NumericValue,
    string? TextValue,
    string Grade,
    string? SourceQuote,
    string? PageRef,
    DateTimeOffset RecordedAt);

public sealed record KpiDefinitionDto(
    Guid Id,
    string KpiKey,
    string Label,
    string? Unit,
    int DisplayOrder,
    bool IsSuggested,
    IReadOnlyList<KpiObservationDto> Observations);

public sealed record UpsertKpiRequest(
    string? KpiKey,
    string Label,
    string? Unit,
    int DisplayOrder);

public sealed record AddKpiObservationRequest(
    string PeriodLabel,
    decimal? NumericValue,
    string? TextValue,
    EvidenceGrade Grade,
    string? SourceQuote,
    string? PageRef);

public sealed record ThesisVersionDto(
    Guid Id,
    int VersionNo,
    ThesisStatus Status,
    string WhyWatchOrOwn,
    string? TargetBuyValuation,
    decimal? TargetPeReference,
    decimal? TargetBuyPrice,
    string BullMilestonesJson,
    string SellRedFlagsJson,
    DateTimeOffset RecordedAt);

public sealed record CreateThesisVersionRequest(
    ThesisStatus Status,
    string WhyWatchOrOwn,
    string? TargetBuyValuation,
    decimal? TargetPeReference,
    decimal? TargetBuyPrice,
    string BullMilestonesJson,
    string SellRedFlagsJson);

public sealed record OpenQuestionDto(
    Guid Id,
    string QuestionText,
    QuestionStatus Status,
    string? ResolutionNote,
    string Grade,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt);

public sealed record CreateOpenQuestionRequest(string QuestionText, EvidenceGrade Grade);
public sealed record ResolveOpenQuestionRequest(QuestionStatus Status, string? ResolutionNote, EvidenceGrade Grade);

public sealed record EarningsLogDto(
    Guid Id,
    string PeriodLabel,
    string ActualYoYQoQ,
    string ConsensusOrPriorGuidance,
    string NewGuidance,
    string AssumptionChanged,
    string? SourceUrl,
    DateOnly? SourceDate,
    string Grade,
    DateTimeOffset RecordedAt);

public sealed record CreateEarningsLogRequest(
    string PeriodLabel,
    string ActualYoYQoQ,
    string ConsensusOrPriorGuidance,
    string NewGuidance,
    string AssumptionChanged,
    string? SourceUrl,
    DateOnly? SourceDate,
    EvidenceGrade Grade);

public sealed record EvidenceEntryDto(
    Guid Id,
    string Panel,
    string EntityType,
    Guid EntityId,
    string OldAssumption,
    string NewEvidence,
    string AffectedMetric,
    string Grade,
    string? SourceUrl,
    DateOnly? SourceDate,
    DateTimeOffset RecordedAt);

public sealed record CreateEvidenceEntryRequest(
    string Panel,
    string EntityType,
    Guid EntityId,
    string OldAssumption,
    string NewEvidence,
    string AffectedMetric,
    EvidenceGrade Grade,
    string? SourceUrl,
    DateOnly? SourceDate);

public sealed record FilingBriefDto(
    Guid Id,
    Guid BlobId,
    string FilingType,
    string PeriodLabel,
    string KpiScorecardJson,
    string QoqChangesJson,
    string ThesisVerdict,
    string ModelName,
    DateTimeOffset CreatedAt);

public sealed record FilingQaRequest(string Question);

public sealed record SyncHealthDto(
    bool Healthy,
    string DatabaseStatus,
    string BlobStorageStatus,
    IReadOnlyList<IngestionJobDto> Jobs,
    IReadOnlyList<IngestionRunDto> RecentRuns);

public sealed record IngestionJobDto(
    Guid Id,
    string JobKey,
    string Description,
    string CronOrInterval,
    bool IsEnabled,
    DateTimeOffset? LastStartedAt,
    DateTimeOffset? LastCompletedAt,
    string? LastStatus,
    string? LastError);

public sealed record IngestionRunDto(
    Guid Id,
    Guid JobId,
    string ProviderName,
    string Status,
    int RecordsUpserted,
    string? ErrorMessage,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt);
