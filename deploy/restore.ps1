<#
.SYNOPSIS
  Khôi phục CSDL từ .bak sang một CSDL MỚI và chép lại tệp học liệu (NFR-R03).
.DESCRIPTION
  Không bao giờ ghi đè CSDL đang có: nếu TargetDatabase đã tồn tại thì dừng. Khôi phục xong, trỏ chuỗi kết nối
  của ứng dụng sang CSDL mới sau khi kiểm tra bằng verify-restore.ps1.
#>
param(
    [string] $Server = '.\SQLEXPRESS',
    [Parameter(Mandatory)] [string] $BackupFile,
    [Parameter(Mandatory)] [string] $TargetDatabase,
    [Parameter(Mandatory)] [string] $StorageBackup,
    [Parameter(Mandatory)] [string] $TargetStorage
)
$ErrorActionPreference = 'Stop'
if ($TargetDatabase -notmatch '^[A-Za-z0-9_]+$') { throw "Tên CSDL không hợp lệ: $TargetDatabase" }
if (-not (Test-Path $StorageBackup)) { throw "Không thấy bản chép học liệu: $StorageBackup" }
$bak = $BackupFile.Replace("'", "''")
$watch = [Diagnostics.Stopwatch]::StartNew()

# Lấy tên tệp logic trong bản sao lưu để đặt tệp dữ liệu mới theo tên CSDL đích
$sql = @"
SET NOCOUNT ON; SET XACT_ABORT ON;
IF DB_ID(N'$TargetDatabase') IS NOT NULL THROW 50001, N'CSDL đích đã tồn tại, không ghi đè.', 1;
DECLARE @f TABLE (LogicalName nvarchar(128), PhysicalName nvarchar(260), [Type] char(1), FileGroupName nvarchar(128), Size numeric(20,0),
  MaxSize numeric(20,0), FileID bigint, CreateLSN numeric(25,0), DropLSN numeric(25,0), UniqueID uniqueidentifier, ReadOnlyLSN numeric(25,0),
  ReadWriteLSN numeric(25,0), BackupSizeInBytes bigint, SourceBlockSize int, FileGroupID int, LogGroupGUID uniqueidentifier,
  DifferentialBaseLSN numeric(25,0), DifferentialBaseGUID uniqueidentifier, IsReadOnly bit, IsPresent bit, TDEThumbprint varbinary(32), SnapshotURL nvarchar(360));
INSERT @f EXEC(N'RESTORE FILELISTONLY FROM DISK = N''$($bak.Replace("'", "''"))''');
DECLARE @data nvarchar(260) = CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260)),
        @log nvarchar(260) = CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(260)), @move nvarchar(max);
SELECT @move = STRING_AGG(CAST(N'MOVE N''' + REPLACE(LogicalName, '''', '''''') + N''' TO N'''
  + CASE [Type] WHEN 'L' THEN @log ELSE @data END + N'${TargetDatabase}_' + CAST(FileID AS nvarchar(10))
  + CASE [Type] WHEN 'L' THEN N'.ldf''' ELSE N'.mdf''' END AS nvarchar(max)), N', ') FROM @f;
DECLARE @cmd nvarchar(max) = N'RESTORE DATABASE [$TargetDatabase] FROM DISK = N''$($bak.Replace("'", "''"))'' WITH CHECKSUM, RECOVERY, ' + @move;
EXEC(@cmd);
"@
sqlcmd -S $Server -E -b -r 1 -Q $sql
if ($LASTEXITCODE -ne 0) { throw "Khôi phục CSDL thất bại (mã $LASTEXITCODE)." }

robocopy $StorageBackup $TargetStorage /E /R:2 /W:5 /NP /NFL /NDL /NJH | Out-Host
if ($LASTEXITCODE -ge 8) { throw "Chép tệp học liệu thất bại (robocopy mã $LASTEXITCODE)." }
Write-Host ("Khôi phục xong [{0}] sau {1:n1} giây. Chạy verify-restore.ps1 trước khi dùng." -f $TargetDatabase, $watch.Elapsed.TotalSeconds)
exit 0
