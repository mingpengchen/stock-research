namespace StockResearch.Core.Domain;

public enum EpsBasis
{
    Gaap,
    Adjusted
}

public enum GrowthBasis
{
    NextYearConsensus,
    ThreeToFiveYearCagr,
    OwnAssumption
}

public enum HistoricalPeSeriesKind
{
    PointInTime1BF,
    Imported1BF,
    RealizedForwardProxy,
    TrailingPeProxy
}

public enum ThesisStatus
{
    Intact,
    Watch,
    RedFlag
}

public enum QuestionStatus
{
    Open,
    Resolved
}

public enum EstimateSourceType
{
    Consensus,
    Guidance,
    OwnScenario
}

public enum ConsensusHistorySourceKind
{
    PointInTimeConsensus,
    RetailEstimateSnapshot,
    ManualImport
}

public enum IngestionStatus
{
    Running,
    Succeeded,
    Partial,
    Failed
}

public static class NdFormat
{
    public const string Label = "N/D";

    public static string Format(decimal? value, int decimals = 2)
        => value.HasValue ? value.Value.ToString($"F{decimals}") : Label;
}
