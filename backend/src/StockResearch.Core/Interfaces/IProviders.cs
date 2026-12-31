using StockResearch.Core.Domain;

namespace StockResearch.Core.Interfaces;

public sealed record BlobUploadResult(
    string Container,
    string BlobPath,
    string Sha256,
    long ByteSize,
    bool AlreadyExisted);

public interface IBlobArchive
{
    Task<BlobUploadResult> UploadAsync(
        string container,
        string blobPath,
        Stream content,
        string contentType,
        CancellationToken ct = default);

    Task<Stream?> DownloadAsync(string container, string blobPath, CancellationToken ct = default);
    Task<bool> ExistsAsync(string container, string blobPath, CancellationToken ct = default);
}

public sealed record ParsedXbrlFact(
    string XbrlTag,
    int FiscalYear,
    string FiscalPeriod,
    EpsBasis Basis,
    decimal Value,
    string Unit,
    string? AccessionNo,
    DateOnly? FiledDate,
    EvidenceGrade Grade);

public sealed record SecFilingSummary(
    string AccessionNumber,
    string Form,
    DateOnly FilingDate,
    DateOnly? ReportDate,
    string PrimaryDocumentUrl);

public interface IFilingProvider
{
    Task<(string RawJson, IReadOnlyList<SecFilingSummary> Filings)> GetSubmissionsAsync(
        string cik,
        CancellationToken ct = default);

    Task<(string RawJson, IReadOnlyList<ParsedXbrlFact> Facts)> GetCompanyFactsAsync(
        string cik,
        CancellationToken ct = default);
}

public sealed record MarketQuoteResult(
    string Ticker,
    decimal? Price,
    DateTimeOffset? PriceAt,
    string Provider,
    string? RawJson,
    EvidenceGrade Grade);

public sealed record DailyPriceBarDto(
    DateOnly TradeDate,
    decimal ClosePrice,
    string Currency,
    string Provider);

public sealed record ForwardEstimateDto(
    int FiscalYear,
    DateOnly FiscalPeriodEnd,
    EpsBasis Basis,
    decimal? EpsValue,
    decimal? Growth3To5YrCagr,
    int? AnalystCount,
    EstimateSourceType SourceType,
    EvidenceGrade Grade);

public sealed record HistoricalConsensusPointDto(
    DateOnly AsOfDate,
    DateOnly Fy1PeriodEnd,
    decimal Fy1Eps,
    DateOnly Fy2PeriodEnd,
    decimal Fy2Eps,
    ConsensusHistorySourceKind SourceKind,
    EvidenceGrade Grade);

public interface IMarketDataProvider
{
    string ProviderName { get; }
    Task<MarketQuoteResult> GetQuoteAsync(string ticker, CancellationToken ct = default);
    Task<IReadOnlyList<DailyPriceBarDto>> GetDailyPriceBarsAsync(string ticker, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<IReadOnlyList<ForwardEstimateDto>> GetForwardEstimatesAsync(string ticker, CancellationToken ct = default);
    Task<IReadOnlyList<HistoricalConsensusPointDto>> GetHistoricalConsensusAsync(string ticker, DateOnly from, DateOnly to, CancellationToken ct = default);
}

public interface IMacroDataProvider
{
    string ProviderName { get; }
    Task<string> FetchRawSeriesAsync(string seriesCode, CancellationToken ct = default);
}

public sealed record FilingBriefDraft(
    IReadOnlyList<FilingKpiUpdateDto> KpiScorecard,
    IReadOnlyList<string> QoqChanges,
    string ThesisVerdict,
    string ModelName);

public sealed record FilingKpiUpdateDto(
    string KpiLabel,
    string CurrentValue,
    string PriorValue,
    string? QuoteCitation,
    int? PageNo);

public sealed record FilingQaCitation(
    int? PageNo,
    string? SectionHeading,
    string Quote);

public sealed record FilingQaAnswer(
    string Answer,
    IReadOnlyList<FilingQaCitation> Citations,
    string ModelName,
    bool IsGrounded);

public interface IAiProvider
{
    Task<FilingBriefDraft> GenerateFilingBriefAsync(
        string ticker,
        string companyName,
        string thesisSummary,
        IReadOnlyList<string> kpiLabels,
        IReadOnlyList<string> openQuestions,
        IReadOnlyList<(int PageNo, string? Heading, string Text)> chunks,
        CancellationToken ct = default);

    Task<FilingQaAnswer> AnswerFilingQuestionAsync(
        string ticker,
        string question,
        IReadOnlyList<(int PageNo, string? Heading, string Text)> retrievedChunks,
        CancellationToken ct = default);
}
