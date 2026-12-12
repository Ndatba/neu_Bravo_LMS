# BRAVO LMS

Hệ thống quản lý đào tạo nội bộ — khóa luận tốt nghiệp. Tài liệu phân tích, thiết kế: xem `CLAUDE.md` (bản đồ tệp) và thư mục `tai-lieu-goc/`.

## Cấu trúc mã nguồn

| Thư mục | Nội dung |
|---|---|
| `backend/BravoLms.Api` | ASP.NET Core 8 Web API (modular monolith). `Data/Entities` 27 bảng, `Data/Migrations` migration EF Core, `Data/Sql` SQL thuần (khóa ngoại kép, 4 view, full-text), `Data/Seed` dữ liệu mẫu, `Features/*` chức năng theo nhóm, `Common` hạ tầng dùng chung |
| `backend/BravoLms.Tests` | Kiểm thử tích hợp chạy trên SQL Server thật (CSDL `BravoLms27_Test`, tạo lại mỗi lần chạy) |
| `frontend` | React 18 + TypeScript + Vite + Ant Design 5 + TanStack Query. Kiểu dữ liệu API sinh từ Swagger (`src/api/schema.d.ts`) |
| `frontend/e2e` | Kịch bản E2E Playwright cho AD01–AD05, điều hướng và báo cáo của QLĐT |
| `deploy/` | Script đóng gói, cấp quyền CSDL, sao lưu, khôi phục |
| `docs/` | [Cài đặt và vận hành](docs/huong-dan-cai-dat.md), [hướng dẫn sử dụng](docs/huong-dan-su-dung.md), [5 quy trình từng bước](docs/huong-dan-5-quy-trinh.md), [kết quả kiểm thử](docs/ket-qua-kiem-thu.md), nhật ký sprint |
| `.github/workflows/ci.yml` | CI: build + test backend (SQL Server trong container), lint + build frontend, E2E 5 quy trình |

## Chạy trên máy phát triển

Yêu cầu: .NET SDK 8, Node 20+, SQL Server 2022 (bản Express đủ dùng), công cụ `dotnet-ef` (`dotnet tool install -g dotnet-ef --version 8.0.11`).

1. **Backend** — ở chế độ Development, lần chạy đầu tự tạo CSDL `BravoLms27_Dev` trên `.\SQLEXPRESS` và nạp dữ liệu mẫu:
   ```powershell
   cd backend/BravoLms.Api; dotnet run --launch-profile http
   ```
   API: http://localhost:5080 · Swagger: http://localhost:5080/swagger · Kiểm tra: http://localhost:5080/api/health
2. **Frontend** (cửa sổ khác):
   ```powershell
   cd frontend; npm install; npm run dev
   ```
   Mở http://localhost:5173 (Vite chuyển tiếp `/api` sang cổng 5080; đổi đích bằng biến môi trường `API_TARGET`, ví dụ `API_TARGET=http://localhost:5081`).
3. **Kiểm thử**: `dotnet test backend/BravoLms.sln`
   **E2E trên trình duyệt** (7 kịch bản, khoảng 3–4 phút, cần Chrome cài sẵn):
   ```powershell
   cd frontend; npm run e2e
   ```
   Lệnh tự build giao diện, khởi động API ở cổng 5090 với CSDL riêng `BravoLms27_E2E` và thư mục `backend/.e2e/`, không đụng dữ liệu phát triển. Kịch bản tự tạo dữ liệu mới mỗi lần nên chạy lại không cần xóa CSDL. `npm run e2e:ui` để xem từng bước, `npm run e2e:report` để mở báo cáo. Biến môi trường: `E2E_BROWSER=msedge` (dùng Edge), `E2E_DB` (chuỗi kết nối khác, tên CSDL phải chứa "E2E").
4. **Sinh lại kiểu API** sau khi đổi backend (API đang chạy): `npm run gen:api` trong `frontend`.
5. **Bản build gộp**: `npm run build` trong `frontend` xuất giao diện vào `backend/BravoLms.Api/wwwroot`; khởi động lại API rồi mở http://localhost:5080.

Đổi chuỗi kết nối: `ConnectionStrings:Default` trong `appsettings.json` (hoặc biến môi trường `ConnectionStrings__Default`). Kiểm thử dùng biến `BRAVOLMS_TEST_DB`.

Thêm migration: `dotnet ef migrations add <Ten> -o Data/Migrations` trong `backend/BravoLms.Api`. Đối tượng EF không sinh được thì viết vào `Data/Sql/*.sql` và gọi bằng `migrationBuilder.Sql(SqlScripts.Read(...))`.

## Tài khoản mẫu (chỉ môi trường phát triển)

Mọi tài khoản dùng chung mật khẩu demo khai báo ở hằng `DevSeeder.DemoPassword` (`backend/BravoLms.Api/Data/Seed/DevSeeder.cs`).

| Tên đăng nhập | Họ tên | Phòng ban | Vai trò |
|---|---|---|---|
| `admin` | Quản trị hệ thống | Đào tạo | QTH |
| `qldt` | Trần Thu Hà | Đào tạo | QLĐT + NV |
| `gv.lan` | Nguyễn Thị Lan | Lập trình | GV + NV — phụ trách ERP-101, SQL-101 |
| `gv.minh` | Lê Văn Minh | Triển khai | GV + NV — phụ trách TK-201 và lớp TK-201-2027-01 |
| `nv.an` | Phạm Minh An | Triển khai | NV |
| `nv.binh` | Hoàng Gia Bình | Triển khai | NV |
| `nv.chi` | Đỗ Khánh Chi | Lập trình | NV |

QTH (`admin`) tạo thêm tài khoản ở trang **Quản trị hệ thống → Tài khoản và vai trò** và đặt mật khẩu ban đầu; người dùng tự đổi ở **Hồ sơ cá nhân**. Đăng nhập sai 5 lần liên tiếp → tạm khóa 15 phút (QTH mở khóa được ngay).

## Dữ liệu trình diễn (đầy đặn, chạy khi cần)

Dữ liệu mẫu bên dưới chỉ vừa đủ cho bộ kiểm thử. Để các màn hình và báo cáo có số liệu, nạp thêm (một lần, ở môi trường Development, sau khi API đã tạo CSDL):

```powershell
cd backend/BravoLms.Api; dotnet run --launch-profile http -- seed-demo
```

Lệnh thêm 9 khóa đào tạo, 18 nhân viên (`nv.duc`, `nv.ha`, `nv.khoa`… cùng mật khẩu demo), 5 tài liệu, 5 lớp, chương trình HN-CHUNG và lịch sử học tập sáu tháng. Chỉ thêm, không xóa; riêng mô tả còn trống của các khóa có sẵn được viết lại. Chạy lại không thêm gì. Tên người và số liệu là giả lập. API đang chạy thì dừng trước, vì nó khóa tệp build.

## Dữ liệu mẫu (nhỏ, đủ để demo các quy tắc chính)

- 3 khóa: **ERP-101** Tổng quan BRAVO ERP (Self-paced: video → tài liệu → quiz 3 câu, quiz yêu cầu xem xong video), **SQL-101** SQL cơ bản (Self-paced: video + quiz 2 câu), **TK-201** Triển khai phân hệ Kho (Blended: video tự học, buổi thực hành, bài tập hạn 7 ngày).
- 1 tài liệu trong kho **Quy trình triển khai dự án ERP** (đã công bố, chỉ Phòng Triển khai được xem — RESTRICTED). Tệp PDF mẫu được sinh tự động vào `storage/seed/` khi API khởi động nếu chưa có. Đăng nhập `nv.an` thấy tài liệu ở **Kho tài liệu**, `nv.chi` (Lập trình) thì không.
- Chương trình **ONB-TK** gồm 3 khóa trên (TK-201 yêu cầu học xong ERP-101), giao cho `nv.an` và `nv.binh` (chung một lô giao).
- SQL-101 mở tự đăng ký cho toàn công ty.
- `nv.an` đã Đạt SQL-101 trước khi được giao chương trình → `vw_PathProgress` công nhận kết quả (T3, BR-16), không có ghi danh mới; `nv.binh` có ghi danh mới cho cả 3 khóa (T1).
- Lớp **TK-201-2027-01** (sức chứa 20, đang có 2 học viên), 1 buổi học ngày 13/01/2027, 1 chủ đề diễn đàn có trả lời (menu **Diễn đàn**: `nv.an` thấy diễn đàn lớp + diễn đàn chung các khóa đã ghi danh; `gv.minh` điều hành — ghim, ẩn, chọn câu trả lời; QLĐT bật/tắt, chỉ đọc; `nv.chi` không vào được diễn đàn lớp). Điểm danh chỉ mở từ 30 phút trước giờ buổi học (GV lớp `gv.minh` hoặc QLĐT, tab **Điểm danh** của lớp); chốt kết quả (tab **Theo dõi và kết quả**) cần lớp đã kết thúc và không còn bài chờ chấm.
- `nv.chi` tự đăng ký SQL-101, đang học 50 %.
