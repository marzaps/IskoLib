using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskoLib.Migrations
{
    public partial class SyncCurrentModels : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Author",
                table: "Borrowings",
                type: "TEXT",
                maxLength: 120,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Author",
                table: "Borrowings");
        }
    }
}