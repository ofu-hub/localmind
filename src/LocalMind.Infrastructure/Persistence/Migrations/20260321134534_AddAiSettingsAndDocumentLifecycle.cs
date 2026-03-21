using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LocalMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAiSettingsAndDocumentLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChatProvider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ChatModel = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    EmbeddingProvider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    EmbeddingModel = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiSettings", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiSettings");
        }
    }
}
