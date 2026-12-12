using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BravoLms.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AttendanceReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Attendances_Status",
                table: "Attendances");

            // Bỏ trạng thái "Đi muộn": chuyển thành Có mặt, giữ thông tin ở ghi chú. Vắng có phép cũ chưa có lý do thì ghi rõ là thiếu.
            migrationBuilder.Sql("""
                UPDATE dbo.Attendances
                SET Status = 'PRESENT',
                    Note = LEFT(CASE WHEN LEN(ISNULL(Note, N'')) = 0 THEN N'Đi muộn' ELSE N'Đi muộn: ' + Note END, 500)
                WHERE Status = 'LATE';
                UPDATE dbo.Attendances SET Note = N'Chưa ghi lý do (dữ liệu cũ)'
                WHERE Status = 'EXCUSED' AND LEN(ISNULL(Note, N'')) = 0;
                """);
            migrationBuilder.Sql("""
                ALTER VIEW dbo.vw_ClassAttendance AS
                SELECT e.ClassId, e.EnrollmentId, e.UserId,
                       s.SessionId, s.ActivityId, s.StartTime, s.EndTime,
                       a.Status AS AttendanceStatus,
                       CAST(CASE WHEN a.Status = 'PRESENT' THEN 1 ELSE 0 END AS bit) AS IsAttended
                FROM dbo.Enrollments e
                JOIN dbo.ClassSessions s       ON s.ClassId = e.ClassId AND s.Status <> 'CANCELLED'
                JOIN dbo.LearningActivities la ON la.ActivityId = s.ActivityId AND la.RequireAttendance = 1
                LEFT JOIN dbo.Attendances a    ON a.SessionId = s.SessionId AND a.EnrollmentId = e.EnrollmentId
                WHERE e.ClassId IS NOT NULL AND e.Status NOT IN ('WITHDRAWN', 'CANCELLED');
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Attendances_ExcusedReason",
                table: "Attendances",
                sql: "[Status] <> 'EXCUSED' OR ([Note] IS NOT NULL AND LEN([Note]) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Attendances_Status",
                table: "Attendances",
                sql: "[Status] IN ('PRESENT', 'ABSENT', 'EXCUSED')");
        }

        /// <summary>Không khôi phục được trạng thái "Đi muộn" đã chuyển; dữ liệu vẫn hợp lệ với ràng buộc cũ.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Attendances_ExcusedReason",
                table: "Attendances");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Attendances_Status",
                table: "Attendances");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Attendances_Status",
                table: "Attendances",
                sql: "[Status] IN ('PRESENT', 'LATE', 'ABSENT', 'EXCUSED')");
        }
    }
}
