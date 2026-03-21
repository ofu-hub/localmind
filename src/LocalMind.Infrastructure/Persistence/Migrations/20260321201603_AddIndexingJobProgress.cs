using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIndexingJobProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AverageChunkLengthChars",
                table: "IndexingJobs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AverageChunkTokenCount",
                table: "IndexingJobs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CurrentStage",
                table: "IndexingJobs",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.AddColumn<int>(
                name: "MaxChunkLengthChars",
                table: "IndexingJobs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProcessedChunkCount",
                table: "IndexingJobs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalChunkCount",
                table: "IndexingJobs",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(@"
                UPDATE ""IndexingJobs""
                SET ""CurrentStage"" = CASE ""Status""
                    WHEN 'Completed' THEN 'Completed'
                    WHEN 'Failed' THEN 'Failed'
                    WHEN 'Processing' THEN 'Embedding'
                    ELSE 'Pending'
                END;");

            migrationBuilder.CreateIndex(
                name: "IX_IndexingJobs_CurrentStage",
                table: "IndexingJobs",
                column: "CurrentStage");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_IndexingJobs_CurrentStage",
                table: "IndexingJobs");

            migrationBuilder.DropColumn(
                name: "AverageChunkLengthChars",
                table: "IndexingJobs");

            migrationBuilder.DropColumn(
                name: "AverageChunkTokenCount",
                table: "IndexingJobs");

            migrationBuilder.DropColumn(
                name: "CurrentStage",
                table: "IndexingJobs");

            migrationBuilder.DropColumn(
                name: "MaxChunkLengthChars",
                table: "IndexingJobs");

            migrationBuilder.DropColumn(
                name: "ProcessedChunkCount",
                table: "IndexingJobs");

            migrationBuilder.DropColumn(
                name: "TotalChunkCount",
                table: "IndexingJobs");
        }
    }
}