using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BravoLms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AutoClosedEnrollment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Enrollments_Closed",
                table: "Enrollments");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Enrollments_Closed",
                table: "Enrollments",
                sql: "[Status] <> 'CLOSED' OR ([Result] = 'FAILED' AND [FinalizedAt] IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Enrollments_Closed",
                table: "Enrollments");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Enrollments_Closed",
                table: "Enrollments",
                sql: "[Status] <> 'CLOSED' OR ([Result] = 'FAILED' AND [FinalizedBy] IS NOT NULL AND [FinalizedAt] IS NOT NULL)");
        }
    }
}
