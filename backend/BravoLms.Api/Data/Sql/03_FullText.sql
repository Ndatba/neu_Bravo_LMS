-- Chỉ mục toàn văn cho kho tài liệu (FR02-14). Chỉ tạo khi máy chủ có cài Full-Text Search
-- (SQL Server Express thường KHÔNG có; khi đó ứng dụng tìm kiếm bằng LIKE).
-- Không chạy được trong transaction nên migration gọi với suppressTransaction.
IF CAST(SERVERPROPERTY('IsFullTextInstalled') AS int) = 1
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = 'ftc_BravoLms')
        EXEC('CREATE FULLTEXT CATALOG ftc_BravoLms');
    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('dbo.Documents'))
        EXEC('CREATE FULLTEXT INDEX ON dbo.Documents (Title, Keywords, Description) KEY INDEX PK_Documents ON ftc_BravoLms');
END
