using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace StockResearch.Modules.CompanyDesk.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCompanyDesk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "company_desk");

            migrationBuilder.EnsureSchema(
                name: "shared");

            migrationBuilder.CreateTable(
                name: "companies",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Ticker = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Cik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    WatchlistGroup = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsHolding = table.Column<bool>(type: "boolean", nullable: false),
                    ValuationEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    PreferredGrowthBasis = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "consensus_eps_history",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    AsOfDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Fy1PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    Fy1Eps = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Fy2PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    Fy2Eps = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    SourceKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    RawBlobId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consensus_eps_history", x => x.Id);
                    table.CheckConstraint("ck_consensus_eps_history_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "daily_price_bars",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TradeDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ClosePrice = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Currency = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Provider = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_daily_price_bars", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "document_blobs",
                schema: "shared",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Container = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BlobPath = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FileName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ByteSize = table.Column<long>(type: "bigint", nullable: false),
                    SourceUrl = table.Column<string>(type: "text", nullable: true),
                    UploadedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_blobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "document_chunks",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BlobId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChunkIndex = table.Column<int>(type: "integer", nullable: false),
                    PageNo = table.Column<int>(type: "integer", nullable: false),
                    SectionHeading = table.Column<string>(type: "text", nullable: true),
                    ContentText = table.Column<string>(type: "text", nullable: false),
                    SearchTsv = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true)
                        .Annotation("Npgsql:TsVectorConfig", "english")
                        .Annotation("Npgsql:TsVectorProperties", new[] { "SectionHeading", "ContentText" })
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_chunks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "earnings_log",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodLabel = table.Column<string>(type: "text", nullable: false),
                    ActualYoYQoQ = table.Column<string>(type: "text", nullable: false),
                    ConsensusOrPriorGuidance = table.Column<string>(type: "text", nullable: false),
                    NewGuidance = table.Column<string>(type: "text", nullable: false),
                    AssumptionChanged = table.Column<string>(type: "text", nullable: false),
                    SourceUrl = table.Column<string>(type: "text", nullable: true),
                    SourceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_earnings_log", x => x.Id);
                    table.CheckConstraint("ck_earnings_log_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "eps_estimates",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    FiscalPeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    Basis = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    EpsValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Growth3Y5YCagr = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    AnalystCount = table.Column<int>(type: "integer", nullable: true),
                    SourceType = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    IsOverride = table.Column<bool>(type: "boolean", nullable: false),
                    OwnTargetPe = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    OwnTargetPeg = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    EffectiveAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eps_estimates", x => x.Id);
                    table.CheckConstraint("ck_eps_estimates_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "evidence_entries",
                schema: "shared",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Panel = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    OldAssumption = table.Column<string>(type: "text", nullable: false),
                    NewEvidence = table.Column<string>(type: "text", nullable: false),
                    AffectedMetric = table.Column<string>(type: "text", nullable: false),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    SourceUrl = table.Column<string>(type: "text", nullable: true),
                    SourceDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BlobId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evidence_entries", x => x.Id);
                    table.CheckConstraint("ck_evidence_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "filing_briefs",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BlobId = table.Column<Guid>(type: "uuid", nullable: false),
                    FilingType = table.Column<string>(type: "text", nullable: false),
                    PeriodLabel = table.Column<string>(type: "text", nullable: false),
                    KpiScorecardJson = table.Column<string>(type: "jsonb", nullable: false),
                    QoqChangesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ThesisVerdict = table.Column<string>(type: "text", nullable: false),
                    ModelName = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filing_briefs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "financial_facts",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    XbrlTag = table.Column<string>(type: "text", nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    FiscalPeriod = table.Column<string>(type: "text", nullable: false),
                    Basis = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Value = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Unit = table.Column<string>(type: "text", nullable: false),
                    AccessionNo = table.Column<string>(type: "text", nullable: true),
                    FiledDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    RawBlobId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_facts", x => x.Id);
                    table.CheckConstraint("ck_financial_facts_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "historical_forward_pe_series",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    AsOfDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ClosePrice = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    NtmEps = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Fy1Weight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Fy2Weight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ForwardPe = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    SeriesKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    MethodologyNote = table.Column<string>(type: "text", nullable: false),
                    SourceProvider = table.Column<string>(type: "text", nullable: false),
                    RawBlobId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historical_forward_pe_series", x => x.Id);
                    table.CheckConstraint("ck_historical_pe_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "ingestion_jobs",
                schema: "shared",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    CronOrInterval = table.Column<string>(type: "text", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LastStartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastCompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    LastError = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ingestion_jobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ingestion_runs",
                schema: "shared",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderName = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RecordsUpserted = table.Column<int>(type: "integer", nullable: false),
                    RawBlobId = table.Column<Guid>(type: "uuid", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ingestion_runs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "kpi_definitions",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    KpiKey = table.Column<string>(type: "text", nullable: false),
                    Label = table.Column<string>(type: "text", nullable: false),
                    Unit = table.Column<string>(type: "text", nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false),
                    IsSuggested = table.Column<bool>(type: "boolean", nullable: false),
                    MetadataJson = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kpi_definitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "kpi_observations",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    KpiDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodLabel = table.Column<string>(type: "text", nullable: false),
                    NumericValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    TextValue = table.Column<string>(type: "text", nullable: true),
                    ExtraJson = table.Column<string>(type: "jsonb", nullable: false),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    SourceQuote = table.Column<string>(type: "text", nullable: true),
                    PageRef = table.Column<string>(type: "text", nullable: true),
                    BlobId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kpi_observations", x => x.Id);
                    table.CheckConstraint("ck_kpi_obs_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "open_questions",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionText = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ResolutionNote = table.Column<string>(type: "text", nullable: true),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_open_questions", x => x.Id);
                    table.CheckConstraint("ck_open_questions_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateTable(
                name: "price_snapshots",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PriceAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Provider = table.Column<string>(type: "text", nullable: false),
                    IsManual = table.Column<bool>(type: "boolean", nullable: false),
                    RawBlobId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_price_snapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "thesis_versions",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNo = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    WhyWatchOrOwn = table.Column<string>(type: "text", nullable: false),
                    TargetBuyValuation = table.Column<string>(type: "text", nullable: true),
                    TargetPeReference = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    TargetBuyPrice = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    BullMilestonesJson = table.Column<string>(type: "jsonb", nullable: false),
                    SellRedFlagsJson = table.Column<string>(type: "jsonb", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_thesis_versions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "valuation_snapshots",
                schema: "company_desk",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComputedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    NtmPe = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Fy1Pe = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ForwardPeg = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ActiveGrowthBasis = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    MixedBasisWarning = table.Column<string>(type: "text", nullable: true),
                    Pe5YPercentile = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ImpliedTargetBuyPrice = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    FormulaTraceJson = table.Column<string>(type: "jsonb", nullable: false),
                    Grade = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_valuation_snapshots", x => x.Id);
                    table.CheckConstraint("ck_valuation_snapshots_grade", "\"Grade\" IN ('A','A-','B','C','M')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_companies_Ticker",
                schema: "company_desk",
                table: "companies",
                column: "Ticker",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_consensus_eps_history_CompanyId_AsOfDate_SourceKind",
                schema: "company_desk",
                table: "consensus_eps_history",
                columns: new[] { "CompanyId", "AsOfDate", "SourceKind" });

            migrationBuilder.CreateIndex(
                name: "IX_daily_price_bars_CompanyId_TradeDate",
                schema: "company_desk",
                table: "daily_price_bars",
                columns: new[] { "CompanyId", "TradeDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_document_blobs_Sha256",
                schema: "shared",
                table: "document_blobs",
                column: "Sha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_document_chunks_CompanyId_BlobId_ChunkIndex",
                schema: "company_desk",
                table: "document_chunks",
                columns: new[] { "CompanyId", "BlobId", "ChunkIndex" });

            migrationBuilder.CreateIndex(
                name: "IX_document_chunks_SearchTsv",
                schema: "company_desk",
                table: "document_chunks",
                column: "SearchTsv")
                .Annotation("Npgsql:IndexMethod", "GIN");

            migrationBuilder.CreateIndex(
                name: "IX_earnings_log_CompanyId_RecordedAt",
                schema: "company_desk",
                table: "earnings_log",
                columns: new[] { "CompanyId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_eps_estimates_CompanyId_FiscalYear_SourceType_RecordedAt",
                schema: "company_desk",
                table: "eps_estimates",
                columns: new[] { "CompanyId", "FiscalYear", "SourceType", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_evidence_entries_Panel_EntityId_RecordedAt",
                schema: "shared",
                table: "evidence_entries",
                columns: new[] { "Panel", "EntityId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_filing_briefs_CompanyId_CreatedAt",
                schema: "company_desk",
                table: "filing_briefs",
                columns: new[] { "CompanyId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_facts_CompanyId_XbrlTag_FiscalYear_FiscalPeriod",
                schema: "company_desk",
                table: "financial_facts",
                columns: new[] { "CompanyId", "XbrlTag", "FiscalYear", "FiscalPeriod" });

            migrationBuilder.CreateIndex(
                name: "IX_historical_forward_pe_series_CompanyId_SeriesKind_AsOfDate",
                schema: "company_desk",
                table: "historical_forward_pe_series",
                columns: new[] { "CompanyId", "SeriesKind", "AsOfDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ingestion_jobs_JobKey",
                schema: "shared",
                table: "ingestion_jobs",
                column: "JobKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ingestion_runs_JobId_StartedAt",
                schema: "shared",
                table: "ingestion_runs",
                columns: new[] { "JobId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_kpi_definitions_CompanyId_KpiKey",
                schema: "company_desk",
                table: "kpi_definitions",
                columns: new[] { "CompanyId", "KpiKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kpi_observations_KpiDefinitionId_RecordedAt",
                schema: "company_desk",
                table: "kpi_observations",
                columns: new[] { "KpiDefinitionId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_open_questions_CompanyId_Status",
                schema: "company_desk",
                table: "open_questions",
                columns: new[] { "CompanyId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_price_snapshots_CompanyId_PriceAt",
                schema: "company_desk",
                table: "price_snapshots",
                columns: new[] { "CompanyId", "PriceAt" });

            migrationBuilder.CreateIndex(
                name: "IX_thesis_versions_CompanyId_VersionNo",
                schema: "company_desk",
                table: "thesis_versions",
                columns: new[] { "CompanyId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_valuation_snapshots_CompanyId_ComputedAt",
                schema: "company_desk",
                table: "valuation_snapshots",
                columns: new[] { "CompanyId", "ComputedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "companies",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "consensus_eps_history",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "daily_price_bars",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "document_blobs",
                schema: "shared");

            migrationBuilder.DropTable(
                name: "document_chunks",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "earnings_log",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "eps_estimates",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "evidence_entries",
                schema: "shared");

            migrationBuilder.DropTable(
                name: "filing_briefs",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "financial_facts",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "historical_forward_pe_series",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "ingestion_jobs",
                schema: "shared");

            migrationBuilder.DropTable(
                name: "ingestion_runs",
                schema: "shared");

            migrationBuilder.DropTable(
                name: "kpi_definitions",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "kpi_observations",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "open_questions",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "price_snapshots",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "thesis_versions",
                schema: "company_desk");

            migrationBuilder.DropTable(
                name: "valuation_snapshots",
                schema: "company_desk");
        }
    }
}
