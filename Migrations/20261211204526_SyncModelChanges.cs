using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskoLib.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Borrowings_UserId",
                table: "Borrowings");

            migrationBuilder.RenameColumn(
                name: "ReturnedDate",
                table: "Borrowings",
                newName: "ReturnedAt");

            migrationBuilder.RenameColumn(
                name: "DueDate",
                table: "Borrowings",
                newName: "DueAt");

            migrationBuilder.RenameColumn(
                name: "DateBorrowed",
                table: "Borrowings",
                newName: "BorrowedAt");

            migrationBuilder.RenameColumn(
                name: "Copies",
                table: "Books",
                newName: "TotalCopies");

            migrationBuilder.AlterColumn<int>(
                name: "BookId",
                table: "Borrowings",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<string>(
                name: "Author",
                table: "Borrowings",
                type: "TEXT",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BookTitle",
                table: "Borrowings",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Isbn",
                table: "Borrowings",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "AvailableCopies",
                table: "Books",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "LibraryVisits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    Purpose = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    TimeIn = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TimeOut = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LibraryVisits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LibraryVisits_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Borrowings_UserId_Isbn",
                table: "Borrowings",
                columns: new[] { "UserId", "Isbn" },
                unique: true,
                filter: "\"ReturnedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Books_Isbn",
                table: "Books",
                column: "Isbn",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_LibraryId",
                table: "AspNetUsers",
                column: "LibraryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_StudentNumber",
                table: "AspNetUsers",
                column: "StudentNumber",
                unique: true,
                filter: "\"StudentNumber\" <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_LibraryVisits_UserId",
                table: "LibraryVisits",
                column: "UserId",
                unique: true,
                filter: "\"TimeOut\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LibraryVisits");

            migrationBuilder.DropIndex(
                name: "IX_Borrowings_UserId_Isbn",
                table: "Borrowings");

            migrationBuilder.DropIndex(
                name: "IX_Books_Isbn",
                table: "Books");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_LibraryId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_StudentNumber",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Author",
                table: "Borrowings");

            migrationBuilder.DropColumn(
                name: "BookTitle",
                table: "Borrowings");

            migrationBuilder.DropColumn(
                name: "Isbn",
                table: "Borrowings");

            migrationBuilder.DropColumn(
                name: "AvailableCopies",
                table: "Books");

            migrationBuilder.RenameColumn(
                name: "ReturnedAt",
                table: "Borrowings",
                newName: "ReturnedDate");

            migrationBuilder.RenameColumn(
                name: "DueAt",
                table: "Borrowings",
                newName: "DueDate");

            migrationBuilder.RenameColumn(
                name: "BorrowedAt",
                table: "Borrowings",
                newName: "DateBorrowed");

            migrationBuilder.RenameColumn(
                name: "TotalCopies",
                table: "Books",
                newName: "Copies");

            migrationBuilder.AlterColumn<int>(
                name: "BookId",
                table: "Borrowings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Borrowings_UserId",
                table: "Borrowings",
                column: "UserId");
        }
    }
}
