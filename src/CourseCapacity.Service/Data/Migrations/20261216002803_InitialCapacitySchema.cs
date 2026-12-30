using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CourseCapacity.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCapacitySchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseCapacities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    RegisteredCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseCapacities", x => x.Id);
                    table.CheckConstraint("CK_CourseCapacities_Capacity", "\"Capacity\" >= 0");
                    table.CheckConstraint("CK_CourseCapacities_RegisteredCount", "\"RegisteredCount\" >= 0 AND \"RegisteredCount\" <= \"Capacity\"");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseCapacities_CourseId",
                table: "CourseCapacities",
                column: "CourseId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseCapacities");
        }
    }
}
