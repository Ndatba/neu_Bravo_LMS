using BravoLms.Api.Common;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BravoLms.Api.Data.Migrations
{
    /// <summary>
    /// Đối tượng CSDL mà EF Core không sinh được: khóa ngoại kép (BR-02, BR-07, BR-08, C-02),
    /// 4 view báo cáo và chỉ mục toàn văn (nếu máy chủ có Full-Text Search). Nội dung ở Data/Sql/*.sql.
    /// </summary>
    public partial class DbObjects : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(SqlScripts.Read("01_CompositeKeys.sql"));
            migrationBuilder.Sql(SqlScripts.Read("02_Views.sql"));
            migrationBuilder.Sql(SqlScripts.Read("03_FullText.sql"), suppressTransaction: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Documents'))
                    EXEC('DROP FULLTEXT INDEX ON dbo.Documents');
                IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = 'ftc_BravoLms')
                    EXEC('DROP FULLTEXT CATALOG ftc_BravoLms');
                """, suppressTransaction: true);
            migrationBuilder.Sql("""
                DROP VIEW IF EXISTS dbo.vw_AssessmentResult;
                DROP VIEW IF EXISTS dbo.vw_ClassAttendance;
                DROP VIEW IF EXISTS dbo.vw_PathProgress;
                DROP VIEW IF EXISTS dbo.vw_EnrollmentStatus;
                """);
            // Xóa khóa ngoại kép trước, rồi các ràng buộc UNIQUE làm đích
            migrationBuilder.Sql("""
                DECLARE @sql nvarchar(max) = N'';
                SELECT @sql += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(parent_object_id))
                             + N' DROP CONSTRAINT ' + QUOTENAME(name) + N';'
                FROM sys.foreign_keys WHERE name LIKE 'FK2[_]%';
                EXEC sp_executesql @sql;
                SET @sql = N'';
                SELECT @sql += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(parent_object_id))
                             + N' DROP CONSTRAINT ' + QUOTENAME(name) + N';'
                FROM sys.key_constraints WHERE type = 'UQ' AND name LIKE 'UQ[_]%';
                EXEC sp_executesql @sql;
                """);
        }
    }
}
