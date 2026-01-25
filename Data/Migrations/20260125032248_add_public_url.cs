using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AudioProcessor.Data.Migrations
{
    /// <inheritdoc />
    public partial class add_public_url : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "public_url",
                table: "audio_files",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "public_url",
                table: "audio_files");
        }
    }
}
