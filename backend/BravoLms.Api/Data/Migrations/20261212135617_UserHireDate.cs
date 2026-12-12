using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BravoLms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class UserHireDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "HireDate",
                table: "Users",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HireDate",
                table: "Users");
        }
    }
}
