using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AudioProcessor.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSummaryToAudioFiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "summary",
                table: "audio_files",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "summary",
                table: "audio_files");
        }
    }
}
