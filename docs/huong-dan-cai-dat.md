# BRAVO LMS — Hướng dẫn cài đặt, vận hành, sao lưu và khôi phục

> Dùng cho người quản trị máy chủ. Cách chạy trên máy phát triển: xem `README.md`.
> Các con số (lịch sao lưu, số ngày giữ bản cũ, RPO/RTO) là **đề xuất**, không phải quy định đã được BRAVO xác nhận.

## 1. Thành phần và yêu cầu

| Thành phần | Yêu cầu |
|---|---|
| Hệ điều hành | Windows Server 2019 trở lên (hoặc Windows 10/11 để demo) |
| Web | IIS + **ASP.NET Core Hosting Bundle 8.0**, hoặc chạy thẳng bằng Kestrel |
| CSDL | SQL Server 2019/2022, bản Express đủ cho demo. Nên có Full-Text Search; không có thì tìm tài liệu bằng `LIKE` |
| Máy đóng gói | .NET SDK 8, Node 20 trở lên |

Một tiến trình API phục vụ cả giao diện (`wwwroot`) lẫn `/api`. Dữ liệu cần giữ gồm **hai phần**: CSDL và thư mục học liệu.

Thư mục đề xuất trên máy chủ (đặt ngoài thư mục ứng dụng để cập nhật phiên bản không đụng tới dữ liệu):

| Thư mục | Nội dung | Quyền của tài khoản chạy web |
|---|---|---|
| `D:\BravoLms\app` | Bản publish | Đọc |
| `D:\BravoLms\storage` | Tệp học liệu, bài nộp, đính kèm | Đọc, ghi |
| `D:\BravoLms\keys` | Khóa mã hóa cookie phiên | Đọc, ghi; **không cấp cho người dùng khác** |
| `D:\BravoLms\logs` | Nhật ký kỹ thuật theo ngày (giữ 14 tệp) | Đọc, ghi |
| `E:\BravoLms-backup` | Bản sao lưu (nên khác ổ đĩa, hoặc chép tiếp sang máy khác) | Không cần |

## 2. Cài đặt lần đầu

### Bước 1 — Đóng gói (trên máy phát triển)

```powershell
powershell -ExecutionPolicy Bypass -File deploy\publish.ps1 -Output D:\BravoLms\app
```

### Bước 2 — Tạo CSDL

Chạy bằng tài khoản Windows có quyền tạo CSDL, **không** phải tài khoản của ứng dụng. Trong thư mục ứng dụng:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:ConnectionStrings__Default = 'Server=.\SQLEXPRESS;Database=BravoLms;Trusted_Connection=True;TrustServerCertificate=True'
dotnet BravoLms.Api.dll migrate
```

### Bước 3 — Tạo quản trị viên đầu tiên

Bản triển khai không có tài khoản mẫu. Trong cùng cửa sổ lệnh, nhập mật khẩu (không hiện trên màn hình, không vào lịch sử lệnh):

```powershell
$p = Read-Host 'Mật khẩu quản trị' -AsSecureString
$env:BRAVOLMS_ADMIN_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR([Runtime.InteropServices.Marshal]::SecureStringToBSTR($p))
dotnet BravoLms.Api.dll create-admin <tên đăng nhập> <email>
Remove-Item Env:BRAVOLMS_ADMIN_PASSWORD
```

Lệnh chỉ chạy được khi hệ thống **chưa có** QTH nào. Các tài khoản sau tạo trên giao diện.

### Bước 4 — Cấp quyền CSDL tối thiểu cho ứng dụng

Tạo login cho tài khoản chạy web (với IIS là `IIS APPPOOL\BravoLms`, có sau khi tạo application pool), rồi chạy:

```powershell
sqlcmd -S .\SQLEXPRESS -E -b -Q "CREATE LOGIN [IIS APPPOOL\BravoLms] FROM WINDOWS"
```
```powershell
sqlcmd -S .\SQLEXPRESS -E -b -f 65001 -d BravoLms -v AppLogin="IIS APPPOOL\BravoLms" -i deploy\db-app-user.sql
```

Vai trò `bravolms_app` chỉ đọc/ghi dữ liệu: không đổi được cấu trúc bảng, không sửa hay xóa được `AuditLogs` (NFR-S11).

### Bước 5 — Cấu hình

Đặt bằng **biến môi trường** của application pool; không ghi chuỗi kết nối hay mật khẩu vào tệp trong thư mục ứng dụng hoặc vào Git (NFR-M04).

| Biến | Ví dụ | Ghi chú |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` | Tắt Swagger, bật HTTPS và HSTS |
| `ConnectionStrings__Default` | `Server=…;Database=BravoLms;Trusted_Connection=True;TrustServerCertificate=True` | **Bắt buộc**; thiếu thì ứng dụng báo lỗi và không chạy |
| `Storage__RootPath` | `D:\BravoLms\storage` | Ngoài thư mục ứng dụng |
| `Security__KeysPath` | `D:\BravoLms\keys` | Không đặt thì người dùng có thể phải đăng nhập lại mỗi lần khởi động ứng dụng |
| `Serilog__WriteTo__1__Args__path` | `D:\BravoLms\logs\bravolms-.log` | |
| `Storage__MaxUploadMb` | `500` | Tăng quá 500 thì phải tăng cả `maxAllowedContentLength` trong `web.config` |
| `Security__SessionHours`, `Security__MaxFailedLogins`, `Security__LockoutMinutes`, `Security__LoginAttemptsPerMinute` | `8`, `5`, `15`, `10` | Giá trị mặc định. Giới hạn đăng nhập/phút tính **theo địa chỉ IP**: nếu cả công ty ra chung một IP thì cần nâng |
| `HTTPS_PORT` | `443` | Cổng để chuyển từ HTTP sang HTTPS |

### Bước 6 — Tạo website trên IIS

1. Tạo application pool `BravoLms`, **.NET CLR version = No Managed Code**.
2. Tạo website trỏ tới `D:\BravoLms\app`, dùng pool vừa tạo; thêm binding HTTPS cổng 443 (chứng chỉ nội bộ của công ty) và HTTP cổng 80.
3. Đặt biến môi trường ở *Configuration Editor → system.applicationHost/applicationPools → BravoLms → environmentVariables*.
4. Để tác vụ nền (nhắc hạn, đóng bài quiz quá giờ, chuyển trạng thái lớp) chạy cả khi không ai truy cập: đặt pool **Start Mode = AlwaysRunning**, **Idle Time-out = 0**, và website **Preload Enabled = True**.

Chạy thử không cần IIS (Kestrel, chứng chỉ phát triển của .NET):

```powershell
dotnet BravoLms.Api.dll --urls "https://localhost:5443"
```

### Bước 7 — Kiểm tra sau cài đặt

| Kiểm tra | Kết quả đúng |
|---|---|
| Mở `https://<máy chủ>/api/health` | `"status":"ok","database":true` |
| Mở `http://<máy chủ>/` | Tự chuyển sang `https://` |
| Mở `https://<máy chủ>/swagger` | Không hiện tài liệu API |
| Đăng nhập QTH, tạo phòng ban và tài khoản | Thành công, có dòng trong **Nhật ký hoạt động** |
| QLĐT tải lên một tệp PDF ở **Tài liệu và duyệt** | Xem trước được |

## 3. Cập nhật phiên bản

1. Sao lưu (mục 4).
2. Publish vào **thư mục mới**, ví dụ `D:\BravoLms\app-1.1`.
3. Dừng application pool.
4. Chạy `dotnet BravoLms.Api.dll migrate` bằng tài khoản quản trị CSDL (như Bước 2).
5. Trỏ website sang thư mục mới, khởi động pool, kiểm tra như Bước 7.

Quay lại bản cũ: trỏ website về thư mục cũ. Nếu migration đã đổi cấu trúc thì khôi phục cả CSDL từ bản sao lưu ở bước 1.

## 4. Sao lưu hằng ngày (NFR-R02)

`deploy\backup.ps1` sao lưu CSDL có kiểm tra checksum, đọc thử lại tệp `.bak`, chép thêm tệp học liệu mới, rồi xóa `.bak` cũ hơn 14 ngày.

```powershell
powershell -ExecutionPolicy Bypass -File D:\BravoLms\deploy\backup.ps1 -Database BravoLms -BackupDir E:\BravoLms-backup\db -StorageRoot D:\BravoLms\storage -StorageBackup E:\BravoLms-backup\storage
```

Đặt lịch 01:00 mỗi ngày (chạy cửa sổ lệnh với quyền quản trị; tài khoản chạy tác vụ cần quyền `BACKUP DATABASE`):

```powershell
schtasks /Create /TN "BRAVO LMS - Sao luu" /SC DAILY /ST 01:00 /RU <tài khoản> /RP * /TR "powershell -ExecutionPolicy Bypass -File D:\BravoLms\deploy\backup.ps1 -Database BravoLms -BackupDir E:\BravoLms-backup\db -StorageRoot D:\BravoLms\storage -StorageBackup E:\BravoLms-backup\storage"
```

- Tài khoản **dịch vụ SQL Server** (ví dụ `NT Service\MSSQL$SQLEXPRESS`) cần quyền ghi vào thư mục `db`.
- Tác vụ thất bại có mã thoát khác 0: xem cột *Last Run Result* trong Task Scheduler. Kiểm tra hằng tuần.
- Thư mục sao lưu chứa dữ liệu nhân viên và điểm số: chỉ cấp quyền cho người quản trị.
- Nên chép thêm một bản sang máy khác; bản sao nằm cùng máy không chống được hỏng ổ hoặc mã độc.
- Không cần sao lưu thư mục `keys`: mất thì người dùng chỉ phải đăng nhập lại.

## 5. Khôi phục (NFR-R03, AT-14)

Script khôi phục luôn tạo **CSDL mới**, không bao giờ ghi đè CSDL đang có.

```powershell
powershell -ExecutionPolicy Bypass -File deploy\restore.ps1 -BackupFile E:\BravoLms-backup\db\BravoLms_20270101_010000.bak -TargetDatabase BravoLms_KhoiPhuc -StorageBackup E:\BravoLms-backup\storage -TargetStorage D:\BravoLms\storage-khoiphuc
```
```powershell
powershell -ExecutionPolicy Bypass -File deploy\verify-restore.ps1 -Database BravoLms_KhoiPhuc -StorageRoot D:\BravoLms\storage-khoiphuc
```

`verify-restore.ps1` chạy `DBCC CHECKDB`, đếm dòng từng bảng và kiểm tra mọi tệp CSDL nhắc tới đều có thật. Nếu CSDL gốc còn, thêm `-CompareWith BravoLms` để so số dòng và `-CompareStorage <thư mục gốc>` để phân biệt tệp mất do khôi phục với tệp vốn đã thiếu.

Khi kết quả là **ĐẠT**: đổi `ConnectionStrings__Default` và `Storage__RootPath` sang bản khôi phục, khởi động lại pool, kiểm tra như Bước 7. Nếu khôi phục sang máy chủ SQL khác thì chạy lại Bước 4 vì login không nằm trong bản sao lưu.

Nên thử khôi phục mỗi quý. Kết quả lần thử 12/12/2026: `docs/ket-qua-kiem-thu.md` mục 4.

## 6. Xử lý sự cố thường gặp

| Hiện tượng | Nguyên nhân và cách xử lý |
|---|---|
| Ứng dụng không khởi động, log báo "Thiếu chuỗi kết nối" | Chưa đặt `ConnectionStrings__Default` cho application pool |
| `/api/health` báo `database:false` | Sai chuỗi kết nối, SQL Server dừng, hoặc chưa tạo login/user (Bước 4) |
| HTTP 500.30/500.31 trên IIS | Thiếu ASP.NET Core Hosting Bundle 8.0; cài xong chạy `iisreset` |
| Tải video lớn báo 413 | Tệp vượt `maxAllowedContentLength` (600 MB) trong `web.config` |
| Nhiều người cùng bị báo thử đăng nhập quá nhiều (429) | Cùng ra một IP: nâng `Security__LoginAttemptsPerMinute` |
| Báo "Phiên làm việc không hợp lệ" | Token chống giả mạo hết hạn: tải lại trang |
| Tải tệp báo "Nội dung tệp không đúng định dạng" | Tệp bị đổi đuôi hoặc hỏng: lưu lại đúng định dạng rồi tải lên |
| Nhắc hạn không được gửi | Pool bị tắt khi rảnh: xem Bước 6, mục 4 |

## 7. Cấu trúc dữ liệu và API

- 27 bảng, ràng buộc, 4 view báo cáo: `BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md`.
- Danh sách API: chạy ở môi trường Development rồi mở `http://localhost:5080/swagger`.
