using NpgsqlTypes;
using StockResearch.Core.Domain;

namespace StockResearch.Modules.CompanyDesk.Entities;

public sealed class Company
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Ticker { get; set; } = string.Empty;
    public string? Cik { get; set; }
    public string Name { get; set; } = string.Empty;
    public string WatchlistGroup { get; set; } = "CoreAiCloudChips";
    public bool IsHolding { get; set; }
    public bool ValuationEnabled { get; set; } = true;
    public GrowthBasis PreferredGrowthBasis { get; set; } = GrowthBasis.NextYearConsensus;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class FinancialFact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string XbrlTag { get; set; } = string.Empty;
    public int FiscalYear { get; set; }
    public string FiscalPeriod { get; set; } = string.Empty;
    public EpsBasis Basis { get; set; } = EpsBasis.Gaap;
    public decimal? Value { get; set; }
    public string Unit { get; set; } = "USD";
    public string? AccessionNo { get; set; }
    public DateOnly? FiledDate { get; set; }
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.A;
    public Guid? RawBlobId { get; set; }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class PriceSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public decimal? Price { get; set; }
    public DateTimeOffset PriceAt { get; set; } = DateTimeOffset.UtcNow;
    public string Provider { get; set; } = string.Empty;
    public bool IsManual { get; set; }
    public Guid? RawBlobId { get; set; }
}

public sealed class DailyPriceBar
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public DateOnly TradeDate { get; set; }
    public decimal ClosePrice { get; set; }
    public string Currency { get; set; } = "USD";
    public string Provider { get; set; } = string.Empty;
}

public sealed class EpsEstimate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public int FiscalYear { get; set; }
    public DateOnly FiscalPeriodEnd { get; set; }
    public EpsBasis Basis { get; set; } = EpsBasis.Adjusted;
    public decimal? EpsValue { get; set; }
    public decimal? Growth3Y5YCagr { get; set; }
    public int? AnalystCount { get; set; }
    public EstimateSourceType SourceType { get; set; } = EstimateSourceType.Consensus;
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.B;
    public bool IsOverride { get; set; }
    public decimal? OwnTargetPe { get; set; }
    public decimal? OwnTargetPeg { get; set; }
    public DateTimeOffset EffectiveAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ConsensusEpsHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public DateOnly AsOfDate { get; set; }
    public DateOnly Fy1PeriodEnd { get; set; }
    public decimal Fy1Eps { get; set; }
    public DateOnly Fy2PeriodEnd { get; set; }
    public decimal Fy2Eps { get; set; }
    public ConsensusHistorySourceKind SourceKind { get; set; } = ConsensusHistorySourceKind.PointInTimeConsensus;
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.AMinus;
    public Guid? RawBlobId { get; set; }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ValuationSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public DateTimeOffset ComputedAt { get; set; } = DateTimeOffset.UtcNow;
    public decimal? Price { get; set; }
    public decimal? NtmPe { get; set; }
    public decimal? Fy1Pe { get; set; }
    public decimal? ForwardPeg { get; set; }
    public GrowthBasis ActiveGrowthBasis { get; set; } = GrowthBasis.NextYearConsensus;
    public string? MixedBasisWarning { get; set; }
    public decimal? Pe5YPercentile { get; set; }
    public decimal? ImpliedTargetBuyPrice { get; set; }
    public string FormulaTraceJson { get; set; } = "{}";
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.B;
}

public sealed class HistoricalForwardPePoint
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public DateOnly AsOfDate { get; set; }
    public decimal ClosePrice { get; set; }
    public decimal NtmEps { get; set; }
    public decimal Fy1Weight { get; set; }
    public decimal Fy2Weight { get; set; }
    public decimal ForwardPe { get; set; }
    public HistoricalPeSeriesKind SeriesKind { get; set; } = HistoricalPeSeriesKind.PointInTime1BF;
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.AMinus;
    public string MethodologyNote { get; set; } = string.Empty;
    public string SourceProvider { get; set; } = string.Empty;
    public Guid? RawBlobId { get; set; }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class KpiDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string KpiKey { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsSuggested { get; set; }
    public string MetadataJson { get; set; } = "{}";
}

public sealed class KpiObservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid KpiDefinitionId { get; set; }
    public string PeriodLabel { get; set; } = string.Empty;
    public decimal? NumericValue { get; set; }
    public string? TextValue { get; set; }
    public string ExtraJson { get; set; } = "{}";
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.A;
    public string? SourceQuote { get; set; }
    public string? PageRef { get; set; }
    public Guid? BlobId { get; set; }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ThesisVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public int VersionNo { get; set; }
    public ThesisStatus Status { get; set; } = ThesisStatus.Intact;
    public string WhyWatchOrOwn { get; set; } = string.Empty;
    public string? TargetBuyValuation { get; set; }
    public decimal? TargetPeReference { get; set; }
    public decimal? TargetBuyPrice { get; set; }
    public string BullMilestonesJson { get; set; } = "[]";
    public string SellRedFlagsJson { get; set; } = "[]";
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class OpenQuestion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public QuestionStatus Status { get; set; } = QuestionStatus.Open;
    public string? ResolutionNote { get; set; }
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.C;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ResolvedAt { get; set; }
}

public sealed class EarningsLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public string PeriodLabel { get; set; } = string.Empty;
    public string ActualYoYQoQ { get; set; } = string.Empty;
    public string ConsensusOrPriorGuidance { get; set; } = string.Empty;
    public string NewGuidance { get; set; } = string.Empty;
    public string AssumptionChanged { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }
    public DateOnly? SourceDate { get; set; }
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.A;
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class FilingBrief
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BlobId { get; set; }
    public string FilingType { get; set; } = string.Empty;
    public string PeriodLabel { get; set; } = string.Empty;
    public string KpiScorecardJson { get; set; } = "[]";
    public string QoqChangesJson { get; set; } = "[]";
    public string ThesisVerdict { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class DocumentChunk
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CompanyId { get; set; }
    public Guid BlobId { get; set; }
    public int ChunkIndex { get; set; }
    public int PageNo { get; set; }
    public string? SectionHeading { get; set; }
    public string ContentText { get; set; } = string.Empty;
    public NpgsqlTsVector? SearchTsv { get; set; }
}
