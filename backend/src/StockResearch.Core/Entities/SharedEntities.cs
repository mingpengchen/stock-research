using StockResearch.Core.Domain;

namespace StockResearch.Core.Entities;

public sealed class DocumentBlob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Container { get; set; } = string.Empty;
    public string BlobPath { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public long ByteSize { get; set; }
    public string? SourceUrl { get; set; }
    public DateTimeOffset UploadedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class EvidenceEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Panel { get; set; } = "CompanyDesk";
    public string EntityType { get; set; } = "Company";
    public Guid EntityId { get; set; }
    public string OldAssumption { get; set; } = string.Empty;
    public string NewEvidence { get; set; } = string.Empty;
    public string AffectedMetric { get; set; } = string.Empty;
    public EvidenceGrade Grade { get; set; } = EvidenceGrade.A;
    public string? SourceUrl { get; set; }
    public DateOnly? SourceDate { get; set; }
    public Guid? BlobId { get; set; }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class IngestionJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string JobKey { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CronOrInterval { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset? LastStartedAt { get; set; }
    public DateTimeOffset? LastCompletedAt { get; set; }
    public IngestionStatus? LastStatus { get; set; }
    public string? LastError { get; set; }
}

public sealed class IngestionRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public IngestionStatus Status { get; set; } = IngestionStatus.Running;
    public int RecordsUpserted { get; set; }
    public Guid? RawBlobId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
}
