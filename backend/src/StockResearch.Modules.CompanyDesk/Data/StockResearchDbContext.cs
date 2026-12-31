using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StockResearch.Core.Domain;
using StockResearch.Core.Entities;
using StockResearch.Modules.CompanyDesk.Entities;

namespace StockResearch.Modules.CompanyDesk.Data;

public sealed class StockResearchDbContext(DbContextOptions<StockResearchDbContext> options) : DbContext(options)
{
    // shared schema
    public DbSet<DocumentBlob> DocumentBlobs => Set<DocumentBlob>();
    public DbSet<EvidenceEntry> EvidenceEntries => Set<EvidenceEntry>();
    public DbSet<IngestionJob> IngestionJobs => Set<IngestionJob>();
    public DbSet<IngestionRun> IngestionRuns => Set<IngestionRun>();

    // company_desk schema
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<FinancialFact> FinancialFacts => Set<FinancialFact>();
    public DbSet<PriceSnapshot> PriceSnapshots => Set<PriceSnapshot>();
    public DbSet<DailyPriceBar> DailyPriceBars => Set<DailyPriceBar>();
    public DbSet<EpsEstimate> EpsEstimates => Set<EpsEstimate>();
    public DbSet<ConsensusEpsHistory> ConsensusEpsHistory => Set<ConsensusEpsHistory>();
    public DbSet<ValuationSnapshot> ValuationSnapshots => Set<ValuationSnapshot>();
    public DbSet<HistoricalForwardPePoint> HistoricalForwardPeSeries => Set<HistoricalForwardPePoint>();
    public DbSet<KpiDefinition> KpiDefinitions => Set<KpiDefinition>();
    public DbSet<KpiObservation> KpiObservations => Set<KpiObservation>();
    public DbSet<ThesisVersion> ThesisVersions => Set<ThesisVersion>();
    public DbSet<OpenQuestion> OpenQuestions => Set<OpenQuestion>();
    public DbSet<EarningsLogEntry> EarningsLog => Set<EarningsLogEntry>();
    public DbSet<FilingBrief> FilingBriefs => Set<FilingBrief>();
    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var gradeConverter = new ValueConverter<EvidenceGrade, string>(
            v => v.ToDbString(),
            v => EvidenceGradeExtensions.ParseDbString(v));

        // shared schema
        modelBuilder.Entity<DocumentBlob>(e =>
        {
            e.ToTable("document_blobs", "shared");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Sha256).IsUnique();
            e.Property(x => x.Container).HasMaxLength(64).IsRequired();
            e.Property(x => x.BlobPath).HasMaxLength(512).IsRequired();
            e.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            e.Property(x => x.FileName).HasMaxLength(256).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<EvidenceEntry>(e =>
        {
            e.ToTable("evidence_entries", "shared", t =>
                t.HasCheckConstraint("ck_evidence_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.Panel, x.EntityId, x.RecordedAt });
            e.Property(x => x.Panel).HasMaxLength(64).IsRequired();
            e.Property(x => x.EntityType).HasMaxLength(64).IsRequired();
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<IngestionJob>(e =>
        {
            e.ToTable("ingestion_jobs", "shared");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.JobKey).IsUnique();
            e.Property(x => x.JobKey).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastStatus).HasConversion<string>().HasMaxLength(32);
        });

        modelBuilder.Entity<IngestionRun>(e =>
        {
            e.ToTable("ingestion_runs", "shared");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.JobId, x.StartedAt });
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        });

        // company_desk schema
        modelBuilder.Entity<Company>(e =>
        {
            e.ToTable("companies", "company_desk");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Ticker).IsUnique();
            e.Property(x => x.Ticker).HasMaxLength(24).IsRequired();
            e.Property(x => x.Cik).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.WatchlistGroup).HasMaxLength(64).IsRequired();
            e.Property(x => x.PreferredGrowthBasis).HasConversion<string>().HasMaxLength(32).IsRequired();
        });

        modelBuilder.Entity<FinancialFact>(e =>
        {
            e.ToTable("financial_facts", "company_desk", t =>
                t.HasCheckConstraint("ck_financial_facts_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.XbrlTag, x.FiscalYear, x.FiscalPeriod });
            e.Property(x => x.Basis).HasConversion<string>().HasMaxLength(16).IsRequired();
            e.Property(x => x.Value).HasPrecision(18, 6);
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<PriceSnapshot>(e =>
        {
            e.ToTable("price_snapshots", "company_desk");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.PriceAt });
            e.Property(x => x.Price).HasPrecision(18, 6);
        });

        modelBuilder.Entity<DailyPriceBar>(e =>
        {
            e.ToTable("daily_price_bars", "company_desk");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.TradeDate }).IsUnique();
            e.Property(x => x.ClosePrice).HasPrecision(18, 6);
            e.Property(x => x.Currency).HasMaxLength(8).IsRequired();
        });

        modelBuilder.Entity<EpsEstimate>(e =>
        {
            e.ToTable("eps_estimates", "company_desk", t =>
                t.HasCheckConstraint("ck_eps_estimates_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.FiscalYear, x.SourceType, x.RecordedAt });
            e.Property(x => x.Basis).HasConversion<string>().HasMaxLength(16).IsRequired();
            e.Property(x => x.EpsValue).HasPrecision(18, 6);
            e.Property(x => x.Growth3Y5YCagr).HasPrecision(18, 6);
            e.Property(x => x.OwnTargetPe).HasPrecision(18, 6);
            e.Property(x => x.OwnTargetPeg).HasPrecision(18, 6);
            e.Property(x => x.SourceType).HasConversion<string>().HasMaxLength(24).IsRequired();
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<ConsensusEpsHistory>(e =>
        {
            e.ToTable("consensus_eps_history", "company_desk", t =>
                t.HasCheckConstraint("ck_consensus_eps_history_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.AsOfDate, x.SourceKind });
            e.Property(x => x.Fy1Eps).HasPrecision(18, 6);
            e.Property(x => x.Fy2Eps).HasPrecision(18, 6);
            e.Property(x => x.SourceKind).HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<ValuationSnapshot>(e =>
        {
            e.ToTable("valuation_snapshots", "company_desk", t =>
                t.HasCheckConstraint("ck_valuation_snapshots_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.ComputedAt });
            e.Property(x => x.Price).HasPrecision(18, 6);
            e.Property(x => x.NtmPe).HasPrecision(18, 6);
            e.Property(x => x.Fy1Pe).HasPrecision(18, 6);
            e.Property(x => x.ForwardPeg).HasPrecision(18, 6);
            e.Property(x => x.Pe5YPercentile).HasPrecision(18, 6);
            e.Property(x => x.ImpliedTargetBuyPrice).HasPrecision(18, 6);
            e.Property(x => x.ActiveGrowthBasis).HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.FormulaTraceJson).HasColumnType("jsonb");
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<HistoricalForwardPePoint>(e =>
        {
            e.ToTable("historical_forward_pe_series", "company_desk", t =>
                t.HasCheckConstraint("ck_historical_pe_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.SeriesKind, x.AsOfDate }).IsUnique();
            e.Property(x => x.ClosePrice).HasPrecision(18, 6);
            e.Property(x => x.NtmEps).HasPrecision(18, 6);
            e.Property(x => x.Fy1Weight).HasPrecision(18, 6);
            e.Property(x => x.Fy2Weight).HasPrecision(18, 6);
            e.Property(x => x.ForwardPe).HasPrecision(18, 6);
            e.Property(x => x.SeriesKind).HasConversion<string>().HasMaxLength(32).IsRequired();
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<KpiDefinition>(e =>
        {
            e.ToTable("kpi_definitions", "company_desk");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.KpiKey }).IsUnique();
            e.Property(x => x.MetadataJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<KpiObservation>(e =>
        {
            e.ToTable("kpi_observations", "company_desk", t =>
                t.HasCheckConstraint("ck_kpi_obs_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.KpiDefinitionId, x.RecordedAt });
            e.Property(x => x.NumericValue).HasPrecision(18, 6);
            e.Property(x => x.ExtraJson).HasColumnType("jsonb");
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<ThesisVersion>(e =>
        {
            e.ToTable("thesis_versions", "company_desk");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.VersionNo }).IsUnique();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
            e.Property(x => x.TargetPeReference).HasPrecision(18, 6);
            e.Property(x => x.TargetBuyPrice).HasPrecision(18, 6);
            e.Property(x => x.BullMilestonesJson).HasColumnType("jsonb");
            e.Property(x => x.SellRedFlagsJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<OpenQuestion>(e =>
        {
            e.ToTable("open_questions", "company_desk", t =>
                t.HasCheckConstraint("ck_open_questions_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.Status });
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<EarningsLogEntry>(e =>
        {
            e.ToTable("earnings_log", "company_desk", t =>
                t.HasCheckConstraint("ck_earnings_log_grade", "\"Grade\" IN ('A','A-','B','C','M')"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.RecordedAt });
            e.Property(x => x.Grade).HasConversion(gradeConverter).HasMaxLength(4).IsRequired();
        });

        modelBuilder.Entity<FilingBrief>(e =>
        {
            e.ToTable("filing_briefs", "company_desk");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.CreatedAt });
            e.Property(x => x.KpiScorecardJson).HasColumnType("jsonb");
            e.Property(x => x.QoqChangesJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<DocumentChunk>(e =>
        {
            e.ToTable("document_chunks", "company_desk");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CompanyId, x.BlobId, x.ChunkIndex });
            e.HasGeneratedTsVectorColumn(
                x => x.SearchTsv,
                "english",
                x => new { x.SectionHeading, x.ContentText })
                .HasIndex(x => x.SearchTsv)
                .HasMethod("GIN");
        });
    }
}
