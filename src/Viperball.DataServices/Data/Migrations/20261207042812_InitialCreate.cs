using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Viperball.DataServices.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DetailsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GameRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SourceFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Season = table.Column<int>(type: "int", nullable: true),
                    Week = table.Column<int>(type: "int", nullable: true),
                    HomeTeam = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AwayTeam = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    HomeScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AwayScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    RawJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ImportedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CertifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CertifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CertificationRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CertifiedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificationRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CertificationRecords_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DownConversionStats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Side = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TeamName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Down = table.Column<int>(type: "int", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    Converted = table.Column<int>(type: "int", nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DownConversionStats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DownConversionStats_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DriveRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    TeamSide = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Quarter = table.Column<int>(type: "int", nullable: false),
                    StartYardLine = table.Column<int>(type: "int", nullable: false),
                    Plays = table.Column<int>(type: "int", nullable: false),
                    Yards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Result = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsDeltaDrive = table.Column<bool>(type: "bit", nullable: false),
                    IsBonusDrive = table.Column<bool>(type: "bit", nullable: false),
                    DriveJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriveRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DriveRecords_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IngestionBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReceivedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FailureMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngestionBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IngestionBatches_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PlayerGameStats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Side = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TeamName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PlayerTag = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PlayerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Position = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OffensiveSnaps = table.Column<int>(type: "int", nullable: false),
                    DefensiveSnaps = table.Column<int>(type: "int", nullable: false),
                    Touches = table.Column<int>(type: "int", nullable: false),
                    RushingYards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RushingTouchdowns = table.Column<int>(type: "int", nullable: false),
                    TotalTouchdowns = table.Column<int>(type: "int", nullable: false),
                    AllPurposeYards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    KickPassesAttempted = table.Column<int>(type: "int", nullable: false),
                    KickPassesCompleted = table.Column<int>(type: "int", nullable: false),
                    KickPassYards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    KickPassTouchdowns = table.Column<int>(type: "int", nullable: false),
                    Tackles = table.Column<int>(type: "int", nullable: false),
                    WinProbabilityAdded = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    StatsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerGameStats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayerGameStats_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlayRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlayNumber = table.Column<int>(type: "int", nullable: false),
                    Quarter = table.Column<int>(type: "int", nullable: false),
                    TimeRemainingSeconds = table.Column<int>(type: "int", nullable: false),
                    Possession = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Down = table.Column<int>(type: "int", nullable: true),
                    YardsToGo = table.Column<int>(type: "int", nullable: true),
                    PlayType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PlayFamily = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Yards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Result = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HasFumble = table.Column<bool>(type: "bit", nullable: false),
                    HomeScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    AwayScore = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    HomeScoreDelta = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AwayScoreDelta = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpectedPointsAdded = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    PlayJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayRecords_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecordExceptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ClosedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ResolutionNote = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordExceptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecordExceptions_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeamGameStats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GameRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Side = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TeamName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TotalYards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RushingYards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    KickPassYards = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalPlays = table.Column<int>(type: "int", nullable: false),
                    Touchdowns = table.Column<int>(type: "int", nullable: false),
                    LateralChains = table.Column<int>(type: "int", nullable: false),
                    SuccessfulLaterals = table.Column<int>(type: "int", nullable: false),
                    FumblesLost = table.Column<int>(type: "int", nullable: false),
                    TurnoversOnDowns = table.Column<int>(type: "int", nullable: false),
                    DropKicksMade = table.Column<int>(type: "int", nullable: false),
                    DropKicksAttempted = table.Column<int>(type: "int", nullable: false),
                    PlaceKicksMade = table.Column<int>(type: "int", nullable: false),
                    PlaceKicksAttempted = table.Column<int>(type: "int", nullable: false),
                    KickPassesAttempted = table.Column<int>(type: "int", nullable: false),
                    KickPassesCompleted = table.Column<int>(type: "int", nullable: false),
                    KickPassTouchdowns = table.Column<int>(type: "int", nullable: false),
                    Penalties = table.Column<int>(type: "int", nullable: false),
                    PenaltyYards = table.Column<int>(type: "int", nullable: false),
                    ViperEfficiency = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    LateralEfficiency = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EpaPerPlay = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    StatsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamGameStats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeamGameStats_GameRecords_GameRecordId",
                        column: x => x.GameRecordId,
                        principalTable: "GameRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_EntityType_EntityId_OccurredAt",
                table: "AuditEvents",
                columns: new[] { "EntityType", "EntityId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CertificationRecords_GameRecordId",
                table: "CertificationRecords",
                column: "GameRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_DownConversionStats_GameRecordId",
                table: "DownConversionStats",
                column: "GameRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_DriveRecords_GameRecordId",
                table: "DriveRecords",
                column: "GameRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_GameRecords_Season_Week",
                table: "GameRecords",
                columns: new[] { "Season", "Week" });

            migrationBuilder.CreateIndex(
                name: "IX_GameRecords_SourceSystem_SourceKey",
                table: "GameRecords",
                columns: new[] { "SourceSystem", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameRecords_Status",
                table: "GameRecords",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_IngestionBatches_GameRecordId",
                table: "IngestionBatches",
                column: "GameRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerGameStats_GameRecordId",
                table: "PlayerGameStats",
                column: "GameRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerGameStats_TeamName_PlayerName",
                table: "PlayerGameStats",
                columns: new[] { "TeamName", "PlayerName" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayRecords_GameRecordId_PlayNumber",
                table: "PlayRecords",
                columns: new[] { "GameRecordId", "PlayNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayRecords_PlayFamily_Result",
                table: "PlayRecords",
                columns: new[] { "PlayFamily", "Result" });

            migrationBuilder.CreateIndex(
                name: "IX_RecordExceptions_GameRecordId",
                table: "RecordExceptions",
                column: "GameRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_RecordExceptions_Status_Severity",
                table: "RecordExceptions",
                columns: new[] { "Status", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_TeamGameStats_GameRecordId_Side",
                table: "TeamGameStats",
                columns: new[] { "GameRecordId", "Side" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamGameStats_TeamName",
                table: "TeamGameStats",
                column: "TeamName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditEvents");

            migrationBuilder.DropTable(
                name: "CertificationRecords");

            migrationBuilder.DropTable(
                name: "DownConversionStats");

            migrationBuilder.DropTable(
                name: "DriveRecords");

            migrationBuilder.DropTable(
                name: "IngestionBatches");

            migrationBuilder.DropTable(
                name: "PlayerGameStats");

            migrationBuilder.DropTable(
                name: "PlayRecords");

            migrationBuilder.DropTable(
                name: "RecordExceptions");

            migrationBuilder.DropTable(
                name: "TeamGameStats");

            migrationBuilder.DropTable(
                name: "GameRecords");
        }
    }
}
