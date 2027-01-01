using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Store.Api.External.Migrations
{
    /// <inheritdoc />
    public partial class AddCategories : Migration
    {
        private static readonly string[] SeedColumns = ["id", "name", "normalized_name"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    normalized_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categories", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_categories_normalized_name",
                table: "categories",
                column: "normalized_name",
                unique: true);

            migrationBuilder.InsertData(
                table: "categories",
                columns: SeedColumns,
                values: new object[,]
                {
                    { new Guid("6b1f0c52-3a0e-4f5e-9d1a-0a1b2c3d4e01"), "Ropa", "ROPA" },
                    { new Guid("6b1f0c52-3a0e-4f5e-9d1a-0a1b2c3d4e02"), "Juguetes", "JUGUETES" },
                    { new Guid("6b1f0c52-3a0e-4f5e-9d1a-0a1b2c3d4e03"), "Electrónica", "ELECTRONICA" },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: MEN-22 forbids DropTable in this migration (done-when 20), so it cannot be rolled back.
        }
    }
}
