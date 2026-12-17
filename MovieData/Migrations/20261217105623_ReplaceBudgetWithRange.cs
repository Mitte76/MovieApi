using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieData.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceBudgetWithRange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1 FROM [MovieDetails]
                    WHERE LTRIM(RTRIM([Budget])) <> N''
                      AND [Budget] NOT IN (N'$1.2–3 million', N'$4 million')
                      AND (LTRIM(RTRIM([Budget])) COLLATE Latin1_General_100_BIN2 LIKE N'%[^0-9]%'
                           OR TRY_CONVERT(bigint, LTRIM(RTRIM([Budget]))) IS NULL)
                ) THROW 51000, 'Unrecognized budget text. Convert it explicitly before upgrading.', 1;
                """);

            migrationBuilder.AddColumn<long>(
                name: "BudgetMax", table: "MovieDetails", type: "bigint", nullable: true);
            migrationBuilder.AddColumn<long>(
                name: "BudgetMin", table: "MovieDetails", type: "bigint", nullable: true);

            migrationBuilder.Sql("""
                UPDATE [MovieDetails]
                SET [BudgetMin] = CASE
                        WHEN [Budget] = N'$1.2–3 million' THEN 1200000
                        WHEN [Budget] = N'$4 million' THEN 4000000
                        WHEN LTRIM(RTRIM([Budget])) = N'' THEN NULL
                        ELSE TRY_CONVERT(bigint, LTRIM(RTRIM([Budget]))) END,
                    [BudgetMax] = CASE
                        WHEN [Budget] = N'$1.2–3 million' THEN 3000000
                        WHEN [Budget] = N'$4 million' THEN 4000000
                        WHEN LTRIM(RTRIM([Budget])) = N'' THEN NULL
                        ELSE TRY_CONVERT(bigint, LTRIM(RTRIM([Budget]))) END;
                """);

            migrationBuilder.DropColumn(name: "Budget", table: "MovieDetails");
            migrationBuilder.AddCheckConstraint(
                name: "CK_MovieDetails_BudgetRange",
                table: "MovieDetails",
                sql: "([BudgetMin] IS NULL AND [BudgetMax] IS NULL) OR ([BudgetMin] IS NOT NULL AND [BudgetMax] IS NOT NULL AND [BudgetMin] >= 0 AND [BudgetMax] >= [BudgetMin])");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [MovieDetails] WHERE [BudgetMin] <> [BudgetMax])
                    THROW 51000, 'Rolling back would discard budget ranges. Convert them explicitly before downgrading.', 1;
                """);
            migrationBuilder.AddColumn<string>(
                name: "Budget", table: "MovieDetails", type: "nvarchar(100)", maxLength: 100,
                nullable: false, defaultValue: "");
            migrationBuilder.Sql("UPDATE [MovieDetails] SET [Budget] = COALESCE(CONVERT(nvarchar(100), [BudgetMin]), N'');");
            migrationBuilder.DropCheckConstraint(name: "CK_MovieDetails_BudgetRange", table: "MovieDetails");
            migrationBuilder.DropColumn(name: "BudgetMax", table: "MovieDetails");
            migrationBuilder.DropColumn(name: "BudgetMin", table: "MovieDetails");
        }
    }
}
