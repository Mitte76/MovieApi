using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieData.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceRolesWithMovieActorJoinEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "WITH DuplicateLinks AS ("
                    + "SELECT Id, ROW_NUMBER() OVER (PARTITION BY MovieId, ActorId ORDER BY Id) AS RowNumber "
                    + "FROM Roles) DELETE FROM DuplicateLinks WHERE RowNumber > 1;"
            );

            migrationBuilder.DropForeignKey(name: "FK_Roles_Actors_ActorId", table: "Roles");
            migrationBuilder.DropForeignKey(name: "FK_Roles_Movies_MovieId", table: "Roles");
            migrationBuilder.DropIndex(name: "IX_Roles_ActorId", table: "Roles");
            migrationBuilder.DropIndex(name: "IX_Roles_MovieId", table: "Roles");
            migrationBuilder.DropPrimaryKey(name: "PK_Roles", table: "Roles");

            migrationBuilder.RenameTable(name: "Roles", newName: "MovieActors");
            migrationBuilder.RenameColumn(
                name: "CharacterName",
                table: "MovieActors",
                newName: "Role"
            );
            migrationBuilder.DropColumn(name: "Id", table: "MovieActors");

            migrationBuilder.AddPrimaryKey(
                name: "PK_MovieActors",
                table: "MovieActors",
                columns: new[] { "MovieId", "ActorId" }
            );
            migrationBuilder.AddForeignKey(
                name: "FK_MovieActors_Actors_ActorId",
                table: "MovieActors",
                column: "ActorId",
                principalTable: "Actors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade
            );
            migrationBuilder.AddForeignKey(
                name: "FK_MovieActors_Movies_MovieId",
                table: "MovieActors",
                column: "MovieId",
                principalTable: "Movies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade
            );
            migrationBuilder.CreateIndex(
                name: "IX_MovieActors_ActorId",
                table: "MovieActors",
                column: "ActorId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovieActors_Actors_ActorId",
                table: "MovieActors"
            );
            migrationBuilder.DropForeignKey(
                name: "FK_MovieActors_Movies_MovieId",
                table: "MovieActors"
            );
            migrationBuilder.DropIndex(name: "IX_MovieActors_ActorId", table: "MovieActors");
            migrationBuilder.DropPrimaryKey(name: "PK_MovieActors", table: "MovieActors");

            migrationBuilder
                .AddColumn<int>(name: "Id", table: "MovieActors", type: "int", nullable: false)
                .Annotation("SqlServer:Identity", "1, 1");
            migrationBuilder.RenameColumn(
                name: "Role",
                table: "MovieActors",
                newName: "CharacterName"
            );
            migrationBuilder.RenameTable(name: "MovieActors", newName: "Roles");

            migrationBuilder.AddPrimaryKey(name: "PK_Roles", table: "Roles", column: "Id");
            migrationBuilder.AddForeignKey(
                name: "FK_Roles_Actors_ActorId",
                table: "Roles",
                column: "ActorId",
                principalTable: "Actors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade
            );
            migrationBuilder.AddForeignKey(
                name: "FK_Roles_Movies_MovieId",
                table: "Roles",
                column: "MovieId",
                principalTable: "Movies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade
            );
            migrationBuilder.CreateIndex(
                name: "IX_Roles_ActorId",
                table: "Roles",
                column: "ActorId"
            );
            migrationBuilder.CreateIndex(
                name: "IX_Roles_MovieId",
                table: "Roles",
                column: "MovieId"
            );
        }
    }
}
