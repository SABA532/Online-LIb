using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CatalogService.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Books",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Author = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Genre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ISBN = table.Column<string>(type: "text", nullable: false),
                    PublishedYear = table.Column<int>(type: "integer", nullable: false),
                    TotalCopies = table.Column<int>(type: "integer", nullable: false),
                    AvailableCopies = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Books", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Books",
                columns: new[] { "Id", "Author", "AvailableCopies", "CreatedAt", "Description", "Genre", "ISBN", "PublishedYear", "Title", "TotalCopies" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "F. Scott Fitzgerald", 5, new DateTime(2026, 5, 18, 20, 38, 15, 995, DateTimeKind.Utc).AddTicks(8963), "A story of the fabulously wealthy Jay Gatsby.", "Fiction", "978-0743273565", 1925, "The Great Gatsby", 5 },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "Robert C. Martin", 3, new DateTime(2026, 5, 18, 20, 38, 15, 995, DateTimeKind.Utc).AddTicks(8976), "A handbook of agile software craftsmanship.", "Technology", "978-0132350884", 2008, "Clean Code", 3 },
                    { new Guid("10000000-0000-0000-0000-000000000003"), "George Orwell", 4, new DateTime(2026, 5, 18, 20, 38, 15, 995, DateTimeKind.Utc).AddTicks(8979), "A dystopian social science fiction novel.", "Dystopia", "978-0451524935", 1949, "1984", 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Books_ISBN",
                table: "Books",
                column: "ISBN");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Books");
        }
    }
}
