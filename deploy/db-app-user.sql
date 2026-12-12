-- Tài khoản CSDL quyền tối thiểu cho ứng dụng (S12, NFR-S11).
-- Chạy SAU lệnh "migrate", bằng tài khoản quản trị CSDL:
--   sqlcmd -S <máy chủ> -E -b -f 65001 -d BravoLms -v AppLogin="IIS APPPOOL\BravoLms" -i deploy\db-app-user.sql
-- AppLogin phải là login đã có trên SQL Server (Windows login, hoặc SQL login do quản trị viên tạo).
-- Ứng dụng KHÔNG dùng tài khoản này để migrate: nó không có quyền đổi cấu trúc bảng.
SET NOCOUNT ON;

IF DATABASE_PRINCIPAL_ID(N'bravolms_app') IS NULL CREATE ROLE bravolms_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::dbo TO bravolms_app;
-- Nhật ký chỉ được ghi thêm, không sửa hoặc xóa
DENY UPDATE, DELETE ON dbo.AuditLogs TO bravolms_app;
-- Lịch sử migration chỉ đọc
DENY INSERT, UPDATE, DELETE ON dbo.__EFMigrationsHistory TO bravolms_app;

IF DATABASE_PRINCIPAL_ID(N'$(AppLogin)') IS NULL
    CREATE USER [$(AppLogin)] FOR LOGIN [$(AppLogin)];
ALTER ROLE bravolms_app ADD MEMBER [$(AppLogin)];
PRINT N'Đã cấp quyền cho vai trò bravolms_app.';
