using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieData.Migrations
{
    /// <inheritdoc />
    public partial class MakeMovieTitleUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1 FROM [Movies]
                    GROUP BY LTRIM(RTRIM([Title])) COLLATE Latin1_General_100_CI_AS_SC
                    HAVING COUNT(*) > 1
                ) THROW 51000, 'Duplicate movie titles must be resolved before applying this migration.', 1;
                """);

            migrationBuilder.AddColumn<string>(
                name: "NormalizedTitle",
                table: "Movies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                computedColumnSql: "LTRIM(RTRIM([Title])) COLLATE Latin1_General_100_CI_AS_SC",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Movies_NormalizedTitle",
                table: "Movies",
                column: "NormalizedTitle",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Movies_NormalizedTitle",
                table: "Movies");

            migrationBuilder.DropColumn(
                name: "NormalizedTitle",
                table: "Movies");
        }
    }
}
