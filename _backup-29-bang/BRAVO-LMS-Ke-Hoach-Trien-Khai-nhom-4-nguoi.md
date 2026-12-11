# BRAVO LMS — Đề xuất công nghệ và kế hoạch triển khai

**Phiên bản:** 1.0  
**Ngày:** 12/12/2026  
**Căn cứ:** `BRAVO-LMS-Dac-Ta-Yeu-Cau.md` (1.2), `BRAVO-LMS-Mo-Ta-5-Quy-Trinh.md` (1.2), `BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md`, `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md`.

> Kế hoạch giả định một nhóm **4 người** (1 trưởng nhóm kiêm backend, 1 backend, 1 frontend, 1 frontend kiêm kiểm thử), sprint **2 tuần**, làm MVP theo đúng phạm vi đặc tả 1.2. Nhóm ít người hơn thì giữ nguyên thứ tự sprint và kéo dài từng sprint (mục 8).

---

## 1. Đề xuất công nghệ

### 1.1. Tổng quan kiến trúc

```
Trình duyệt (React SPA)
        │  HTTPS, cookie phiên HttpOnly + chống CSRF
        ▼
Reverse proxy (IIS hoặc Nginx) ── phục vụ tệp tĩnh của SPA
        │
        ▼
ASP.NET Core Web API (modular monolith, 1 tiến trình)
  ├── Module: Identity, Organization, Audit, Notification
  ├── Module: Catalog (khóa học, phiên bản, hoạt động, câu hỏi)
  ├── Module: Documents (kho tài liệu)
  ├── Module: Training (chương trình, giao học, lớp, buổi, ghi danh)
  ├── Module: Learning (tiến độ, quiz, bài nộp, điểm danh, xét hoàn thành)
  ├── Module: Forum
  ├── Module: Reporting (đọc từ view SQL)
  └── Background jobs (Hangfire): nhắc hạn, quá hạn, hết giờ quiz
        │                          │
        ▼                          ▼
SQL Server (27 bảng + 4 view)   Kho tệp (ổ đĩa/NAS hoặc MinIO): video, tài liệu, bài nộp
```

**Lý do chọn modular monolith:** đáp ứng NFR-M01 (tách trách nhiệm theo module) mà vẫn triển khai một tiến trình, phù hợp quy mô 1.000 tài khoản / 100 người đồng thời (mục 4.1 đặc tả). Các nghiệp vụ cần giao dịch xuyên module (ghi danh, xét hoàn thành) chạy trong cùng một transaction SQL, đúng NFR-D02.

### 1.2. Bảng công nghệ

| Tầng | Công nghệ đề xuất | Lý do / yêu cầu đáp ứng |
|---|---|---|
| CSDL | **SQL Server 2022** (Developer/Express cho dev, Standard cho production) | Thiết kế 27 bảng dùng kiểu và tính năng của SQL Server: unique index có lọc (BR-15), khóa ngoại kép, `ISJSON`, full-text search (FR02-14) |
| Backend | **ASP.NET Core 8 (LTS), C# 12** | Hiệu năng tốt, hệ sinh thái doanh nghiệp, hợp môi trường Windows/.NET phổ biến ở các công ty phần mềm ERP |
| Truy cập dữ liệu | **EF Core 8** (migration, CRUD) + **Dapper** cho truy vấn báo cáo và câu lệnh điều kiện (tăng `EnrolledCount`) | Truy vấn tham số hóa (NFR-S06); migration có version (NFR-M05) |
| Kiểm tra đầu vào | FluentValidation | Kiểm tra phía máy chủ (NFR-S06) |
| Xác thực | Cookie authentication của ASP.NET Core, phiên lưu phía máy chủ; `PasswordHasher` (PBKDF2) hoặc BCrypt.Net | Thu hồi phiên ngay khi khóa tài khoản/đổi mật khẩu (NFR-S02) dễ hơn JWT; chống CSRF bằng Antiforgery (NFR-S08) |
| Giới hạn đăng nhập | Rate Limiting middleware có sẵn + `FailedLoginCount`, `LockoutUntil` | NFR-S09 |
| Phân quyền | Policy-based authorization + lớp `ScopeService` kiểm tra phạm vi khóa/lớp | NFR-S03, NFR-S04, BR-05 |
| Tác vụ nền | **Hangfire** (lưu trên SQL Server) | Nhắc hạn, đánh dấu quá hạn, đóng lần làm quiz hết giờ, gửi thông báo |
| Log | **Serilog** → tệp + **Seq** | NFR-M06, NFR-R05; lọc bỏ mật khẩu/token |
| Xuất Excel | ClosedXML (XLSX), CsvHelper (CSV) | FR06-06 |
| Làm sạch HTML | HtmlSanitizer (Ganss.Xss) | Nội dung diễn đàn, mô tả khóa (NFR-S06) |
| Tài liệu API | Swashbuckle (OpenAPI) | Sinh client TypeScript cho frontend; NFR-M05 |
| Frontend | **React 18 + TypeScript + Vite** | SPA, hệ sinh thái lớn |
| Bộ giao diện | **Ant Design 5** (locale `vi_VN`) | Bảng, form, lịch, cây danh mục có sẵn; hợp ứng dụng quản trị; hỗ trợ responsive (NFR-U04) |
| Gọi API, cache | TanStack Query + client sinh từ OpenAPI (orval) | Đồng bộ kiểu dữ liệu với backend |
| Điều hướng | React Router 6 | Menu theo vai trò (NFR-U02) |
| Form | Ant Design Form hoặc React Hook Form + Zod | Kiểm tra phía client (bổ sung, không thay kiểm tra máy chủ) |
| Ngày giờ | dayjs + plugin utc/timezone | Lưu UTC, hiển thị Asia/Ho_Chi_Minh (NFR-D06) |
| Video | Thẻ `<video>` HTML5 (hoặc video.js) + API phát tệp có Range request | Ghi nhận thời lượng xem thực (FR04-04), bắt đầu phát nhanh (NFR-P04) |
| Xem tài liệu | pdf.js cho PDF; Office tải về hoặc chuyển PDF bằng LibreOffice headless (tùy chọn) | FR02-15 |
| Soạn nội dung | TipTap (hoặc textarea Markdown) | Bài diễn đàn, mô tả khóa |
| Biểu đồ báo cáo | Ant Design Charts hoặc ECharts | F06 |
| Kiểm thử backend | xUnit + FluentAssertions + **Testcontainers** (SQL Server thật) | Kiểm tra ràng buộc CSDL, transaction (NFR-M03) |
| Kiểm thử E2E | **Playwright** | Kịch bản AT-01 → AT-15 |
| Kiểm thử tải | **k6** | NFR-P01, NFR-P02, NFR-P03 |
| Quản lý mã nguồn, CI | Git + GitHub/GitLab, GitHub Actions/GitLab CI | Build, test, kiểm tra migration mỗi lần push |
| Môi trường dev | Docker Compose: SQL Server, Seq, MinIO (tùy chọn) | Mọi người có cùng môi trường |
| Triển khai | Windows Server + IIS (hoặc Linux + Docker + Nginx), HTTPS | NFR-S05 |
| Sao lưu | SQL Server Agent (full hằng ngày, log mỗi giờ) + sao lưu thư mục tệp | NFR-R02, NFR-R03 |

**Phương án thay thế** (nếu nhóm quen Node.js): NestJS + Prisma + PostgreSQL. Khi đó đổi unique index có lọc sang partial index, `NVARCHAR(MAX)` + `ISJSON` sang `jsonb`, full-text sang `tsvector`. Thiết kế 27 bảng vẫn giữ nguyên.

### 1.3. Các điểm kỹ thuật cần thiết kế kỹ

| Điểm | Cách làm | Yêu cầu |
|---|---|---|
| Ghi danh lớp đồng thời | Một transaction: `UPDATE Classes SET EnrolledCount += 1 WHERE … AND EnrolledCount < Capacity` → kiểm tra số dòng → `INSERT Enrollments`; bắt lỗi unique index để báo "đã ghi danh" | BR-06, BR-15, NFR-P03 |
| Giao học cho nhiều người | Xử lý T1–T4 theo từng nhân viên trong một transaction mỗi lô (ví dụ 200 người/lô); trả về bảng kết quả: tạo mới / dùng chung / công nhận | FR03-09, BR-15, BR-16 |
| Theo dõi xem video | Client gửi heartbeat mỗi 15 giây kèm vị trí; máy chủ chỉ cộng `WatchedSeconds` tối đa bằng thời gian thực trôi qua giữa hai heartbeat (chặn tua) | FR04-04, FR04-05 |
| Thời gian làm quiz | Hạn tính từ `StartedAt` ở máy chủ; nộp sau hạn bị chặn; job nền chuyển lần làm quá giờ sang `EXPIRED` | FR04-10, NFR-D03 |
| Ẩn đáp án | DTO câu hỏi cho học viên không có `isCorrect`; chỉ trả đáp án theo PL-02 | FR04-08 |
| Xét hoàn thành | Một service `CompletionEngine` chạy sau mỗi thay đổi tiến độ/điểm/điểm danh; cập nhật `ActivityProgress` → `Enrollments.ProgressPercent`, `Status`, `Result` | FR04-17, FR04-18, BR-09 |
| Tiến độ chương trình | View `vw_PathProgress` theo quy tắc công nhận (mục 4.4 tài liệu thống nhất) | FR04-20, BR-16 |
| Phát tệp có kiểm tra quyền | Không để tệp trong thư mục web; API `/files/{id}` kiểm tra quyền rồi trả tệp, hỗ trợ Range | NFR-S04, NFR-S07 |
| Nhật ký | Lớp `AuditService` gọi từ các thao tác nhạy cảm; tài khoản DB của ứng dụng chỉ có INSERT/SELECT trên AuditLogs | NFR-S11 |

---

## 2. Cần chuẩn bị trước khi code

### 2.1. Nghiệp vụ (xác nhận với BRAVO hoặc giảng viên hướng dẫn)

Các mục ở **mục 8 của đặc tả yêu cầu** cần chốt, hoặc ghi rõ giả định:

| # | Nội dung | Giả định mặc định nếu chưa có câu trả lời |
|---|---|---|
| 1 | Quy mô người dùng, hạ tầng video | 1.000 tài khoản, 100 đồng thời, video MP4 ≤ 500 MB |
| 2 | Thời hạn, gia hạn, học bù, thi lại, nộp lại | Theo cấu hình hoạt động; không có gia hạn tự động |
| 3 | Lớp đầy, đăng ký cần duyệt, chuyển lớp | Lớp đầy thì từ chối; không có duyệt đăng ký; chuyển lớp = rút + đăng ký lại |
| 4 | Nhiều khóa Blended trong một chương trình | QLĐT chọn lớp cho từng khóa khi giao |
| 5 | Thời hiệu công nhận kết quả cũ | Công nhận mọi kết quả Đạt (BR-16) |
| 6 | Chứng nhận, xếp loại | Ngoài phạm vi MVP |
| 7 | Quyền diễn đàn sau khi hoàn thành/rời lớp | Vẫn xem được, không đăng bài |

### 2.2. Thiết kế

| Hạng mục | Sản phẩm | Ghi chú |
|---|---|---|
| CSDL | Script DDL 27 bảng + 4 view, chỉ mục, ràng buộc CHECK | Từ `BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md`; chuyển thành migration EF Core ban đầu |
| Dữ liệu mẫu | Script seed: 4 vai trò, 10 phòng ban, 1.000 nhân viên, 200 khóa, 10.000 ghi danh | Phục vụ demo và kiểm thử NFR-P05 |
| Giao diện | Wireframe khoảng 35 màn hình chính (Figma hoặc vẽ tay) | Ưu tiên màn hình học viên và soạn khóa học |
| API | Quy ước: REST, `/api/v1/...`, lỗi theo ProblemDetails, phân trang `page`/`pageSize`, lọc qua query string | Viết 1 trang quy ước |
| Ma trận truy vết | FR → sprint → API → màn hình → ca kiểm thử | Dùng để báo cáo và nghiệm thu |
| Definition of Done | Code review, test đơn vị cho logic nghiệp vụ, API có trong OpenAPI, màn hình chạy trên Chrome/Edge, kiểm tra quyền phía máy chủ | Áp dụng mọi sprint |

### 2.3. Môi trường và công cụ

- Máy dev: .NET 8 SDK, Node 20 LTS, Docker Desktop, SQL Server Management Studio hoặc Azure Data Studio, VS Code/Visual Studio/Rider.
- Kho mã: 1 repo, 2 thư mục `backend/`, `frontend/` (hoặc 2 repo), nhánh `main` + nhánh tính năng, pull request bắt buộc review.
- CI: build + test backend, build + lint frontend, chạy migration lên DB tạm.
- Quản lý công việc: Jira/Trello/GitHub Projects; mỗi FR là một story.
- Môi trường: `dev` (máy cá nhân), `staging` (máy chủ chung để demo, dữ liệu thử), `production` (nếu triển khai thật). Bí mật để trong biến môi trường hoặc user-secrets, không commit (NFR-M04).
- Dữ liệu thử: 5–10 video MP4 ngắn, 20 tệp PDF/DOCX/XLSX mẫu.

### 2.4. Cấu trúc mã nguồn đề xuất

```
backend/
  src/
    BravoLms.Api/            # Controller, middleware, cấu hình, DI
    BravoLms.Application/    # Service theo module, DTO, validator, CompletionEngine
    BravoLms.Domain/         # Entity, hằng số trạng thái, chính sách PL-01..07
    BravoLms.Infrastructure/ # DbContext, migration, Dapper query, FileStorage, Hangfire job
  tests/
    BravoLms.UnitTests/
    BravoLms.IntegrationTests/   # Testcontainers SQL Server
frontend/
  src/
    api/          # client sinh từ OpenAPI
    layouts/      # khung theo vai trò
    features/
      auth/ admin/ catalog/ documents/ training/ learning/ assessment/ forum/ reports/
    components/   # dùng chung: bảng phân trang, chọn đối tượng, trình xem video/PDF
e2e/              # Playwright
load/             # k6
```

---

## 3. Lộ trình tổng thể

| Sprint | Tuần | Chủ đề | Quy trình hoàn thành | Bảng CSDL đưa vào |
|---|---|---|---|---|
| S0 | 1–2 | Chuẩn bị, khung dự án | — | Toàn bộ (migration ban đầu) |
| S1 | 3–4 | Đăng nhập, tài khoản, tổ chức, phân quyền, nhật ký | — | Departments, Positions, Users, UserRoles, AuditLogs |
| S2 | 5–6 | Soạn khóa học: danh mục, khóa, phiên bản, chương, hoạt động, học liệu | — | Categories, Courses, CourseVersions, Modules, LearningActivities, InstructorAssignments |
| S3 | 7–8 | Kho tài liệu, câu hỏi, gửi duyệt, xuất bản, thông báo | **AD01** | Documents, DocumentVersions, DocumentAccess, Questions, Notifications |
| S4 | 9–10 | Tổ chức đào tạo: chương trình, giao học, lớp, buổi, ghi danh | **AD02** | LearningPaths, LearningPathCourses, TrainingAssignments, Classes, ClassSessions, Enrollments |
| S5 | 11–12 | Khám phá, đăng ký, không gian học, học video/tài liệu | **AD03** | ActivityProgress |
| S6 | 13–14 | Quiz, bài tập, chấm bài, xét hoàn thành | **AD04** | QuizAttempts, AssignmentSubmissions |
| S7 | 15–16 | Blended: lịch, điểm danh, theo dõi lớp, chốt kết quả, tiến độ chương trình | **AD05** | Attendances |
| S8 | 17–18 | Diễn đàn, báo cáo, xuất Excel, hồ sơ đào tạo | — | ForumPosts + 4 view |
| S9 | 19–20 | Kiểm thử tải, bảo mật, UAT, triển khai, tài liệu | Toàn bộ | — |

Tổng cộng **20 tuần** (khoảng 5 tháng). Các mốc demo: cuối S3 (soạn và xuất bản khóa), cuối S6 (học Self-paced trọn vẹn), cuối S7 (học Blended trọn vẹn), cuối S9 (bản nghiệm thu).

---

## 4. Chi tiết từng sprint

Ký hiệu: **BE** backend, **FE** frontend, **QA** kiểm thử.

### Sprint 0 — Chuẩn bị (tuần 1–2)

**Mục tiêu:** cả nhóm chạy được dự án rỗng end-to-end; CSDL đầy đủ cấu trúc.

| Mảng | Công việc |
|---|---|
| Chung | Chốt giả định mục 2.1; viết quy ước API, Definition of Done; tạo backlog từ 100+ FR/NFR; ước lượng story point |
| CSDL | Viết migration ban đầu cho 27 bảng (khóa ngoại kép, unique có lọc, CHECK); script seed dữ liệu mẫu; tạo 4 view rỗng khung |
| BE | Khởi tạo solution 4 project; DbContext, cấu hình Serilog + Seq, ProblemDetails, OpenAPI, health check; Docker Compose; CI build + test |
| FE | Khởi tạo Vite + React + TS + Ant Design; cấu hình locale vi_VN, dayjs timezone; khung layout (header, menu trái, breadcrumb); sinh client từ OpenAPI; ESLint/Prettier |
| QA | Khung Playwright, khung k6; chuyển AT-01 → AT-15 thành danh sách ca kiểm thử |
| Thiết kế | Wireframe màn hình S1–S3 |

**Kết quả demo:** trang đăng nhập giả gọi được API `/health`; CI xanh; migration tạo đủ 27 bảng.

### Sprint 1 — Quản trị hệ thống (tuần 3–4)

**FR:** FR01-01 → FR01-04, FR01-06 → FR01-08, FR01-10. **NFR:** S01, S02, S03, S08, S09, S11.

| Mảng | Công việc |
|---|---|
| BE | Đăng nhập/đăng xuất bằng cookie phiên; băm mật khẩu; khóa tạm khi sai nhiều lần; vô hiệu phiên khi khóa tài khoản/đổi mật khẩu (so `PasswordChangedAt`); antiforgery |
| BE | API phòng ban (cây), chức danh, tài khoản (tạo, sửa, khóa/mở), gán/thu hồi vai trò; nhập tài khoản từ Excel (tùy chọn) |
| BE | `CurrentUser` + policy theo `RoleCode`; khung `ScopeService` (sẽ mở rộng cho GV ở S2); `AuditService` ghi các thao tác nhạy cảm; API tra cứu nhật ký |
| FE | Màn hình đăng nhập, đổi mật khẩu, hồ sơ cá nhân |
| FE | Quản trị: cây phòng ban, danh sách chức danh, bảng tài khoản có lọc/phân trang, form gán vai trò, tra cứu nhật ký |
| FE | Menu động theo vai trò (NFR-U02); trang 403/404; xử lý phiên hết hạn |
| QA | Test đơn vị: khóa tài khoản, sai mật khẩu; E2E: đăng nhập theo 4 vai trò; thử gọi API quản trị bằng tài khoản NV (phải bị từ chối) |

**Kết quả demo:** QTH tạo nhân viên, gán vai trò; mỗi vai trò thấy menu khác nhau; nhật ký ghi đủ.

### Sprint 2 — Soạn khóa học (tuần 5–6)

**FR:** FR02-01 → FR02-06 (phần soạn), FR02-03.

| Mảng | Công việc |
|---|---|
| BE | Danh mục khóa học (cây, `CategoryType = COURSE`); CRUD khóa học; tạo phiên bản nháp; CRUD chương và hoạt động (5 loại), sắp xếp, tiên quyết (kiểm tra cùng phiên bản, không vòng lặp) |
| BE | `FileStorage` (lưu ổ đĩa, đổi tên tệp, kiểm tra loại/kích thước theo cấu hình PL-06); upload video/tài liệu riêng cho hoạt động; API phát tệp có Range và kiểm tra quyền |
| BE | Phân công GV nội dung (`InstructorAssignments.CourseId`); `ScopeService` cho GV: chỉ sửa khóa mình phụ trách |
| FE | Danh mục khóa học (cây); danh sách khóa; form tạo khóa (chọn Self-paced/Blended) |
| FE | **Trình soạn khóa học:** cây chương–hoạt động kéo thả, form theo loại hoạt động, upload có thanh tiến độ, chọn tiên quyết |
| FE | Phân công GV cho khóa |
| QA | Test chặn GV sửa khóa không phụ trách; test CHECK theo loại hoạt động |

**Kết quả demo:** QLĐT tạo khóa, phân công GV; GV soạn chương, hoạt động video/tài liệu/buổi học ở trạng thái Nháp.

### Sprint 3 — Kho tài liệu, câu hỏi, kiểm duyệt (tuần 7–8) → hoàn thành AD01

**FR:** FR02-07 → FR02-16, FR04-08, FR04-09, FR01-05.

| Mảng | Công việc |
|---|---|
| BE | Kho tài liệu: danh mục `DOCUMENT`, tài liệu, phiên bản, gửi duyệt/duyệt/công bố/ngừng công bố, phạm vi truy cập (phòng ban, vai trò), full-text search |
| BE | Liên kết hoạt động với `DocumentVersionId` (chỉ phiên bản đã duyệt và được quyền) |
| BE | CRUD câu hỏi của quiz (`OptionsJson`); cấu hình quiz/bài tập; sao chép câu hỏi giữa các quiz |
| BE | Gửi duyệt phiên bản khóa: bộ kiểm tra hợp lệ (Self-paced không có SESSION, quiz có câu hỏi…); duyệt/trả về/xuất bản; chuyển phiên bản cũ sang `ARCHIVED`; tạo phiên bản mới bằng cách sao chép; ngừng công bố khóa |
| BE | Module thông báo (tạo, danh sách, đánh dấu đã đọc); gửi thông báo khi phân công, gửi duyệt, trả về, xuất bản |
| FE | Kho tài liệu: tìm kiếm, lọc, xem trước PDF, tải về; form đăng tài liệu và phiên bản; màn hình phân quyền tài liệu |
| FE | Soạn câu hỏi (một/nhiều đáp án, đúng/sai); cấu hình quiz/bài tập |
| FE | Luồng gửi duyệt: danh sách lỗi kiểm tra; màn hình duyệt cho QLĐT (xem trước khóa, phản hồi); lịch sử phiên bản |
| FE | Chuông thông báo (gọi lại mỗi 60 giây) |
| QA | AT kiểm duyệt; test tài liệu `RESTRICTED` không lộ qua URL trực tiếp (AT-12) |

**Kết quả demo:** trọn vẹn **AD01**: soạn → gửi duyệt → trả về → sửa → xuất bản → tạo phiên bản 2.

### Sprint 4 — Tổ chức đào tạo (tuần 9–10) → hoàn thành AD02

**FR:** FR03-01 → FR03-05, FR03-09 → FR03-11.

| Mảng | Công việc |
|---|---|
| BE | Chương trình đào tạo: CRUD, danh sách khóa, bắt buộc/tùy chọn, tiên quyết, `AcceptPriorResult` |
| BE | Mở lớp Blended từ phiên bản đã xuất bản; lập lịch buổi học (kiểm tra trong khoảng thời gian lớp); phân công GV lớp/buổi; trạng thái lớp |
| BE | **Giao học:** chọn đối tượng (toàn bộ/phòng ban/chức danh/cá nhân) → chốt danh sách → xử lý T1–T4 cho từng người → tạo `TrainingAssignments` + `Enrollments`; màn hình xem trước kết quả |
| BE | **Mở đăng ký:** tạo `TrainingAssignments` Mode `OPEN` cho khóa Self-paced hoặc lớp |
| BE | Danh sách ghi danh theo khóa/lớp; rút/hủy ghi danh (giảm `EnrolledCount`); kết thúc/hủy lớp |
| FE | Màn hình chương trình; mở lớp; lịch buổi học dạng lịch/tuần |
| FE | **Wizard giao học:** chọn khóa/chương trình/lớp → chọn đối tượng → đặt hạn → xem trước (tạo mới / dùng chung / công nhận) → xác nhận |
| FE | Danh sách học viên lớp/khóa với lọc trạng thái, nguồn |
| QA | Test T1–T4; test giao chương trình có khóa trùng (BR-15); test không mở lớp từ phiên bản nháp |

**Kết quả demo:** trọn vẹn **AD02**: tạo chương trình, mở lớp, giao cho Phòng Triển khai, nhân viên đã có khóa SQL được dùng chung ghi danh.

### Sprint 5 — Đăng ký và học Self-paced (tuần 11–12) → hoàn thành AD03

**FR:** FR03-06 → FR03-08, FR03-12, FR04-01 → FR04-05, FR04-07.

| Mảng | Công việc |
|---|---|
| BE | Danh sách khóa/lớp được mở cho người dùng hiện tại (theo đối tượng `OPEN`); đăng ký Self-paced; đăng ký lớp có giới hạn chỗ (transaction điều kiện) |
| BE | "Khóa học của tôi", "Nhiệm vụ được giao"; mở nội dung theo phiên bản đã ghi danh; khóa/mở hoạt động theo tiên quyết |
| BE | API heartbeat video (chặn tua); xác nhận đọc tài liệu; lưu vị trí tiếp tục; cập nhật `ActivityProgress` và gọi `CompletionEngine` (bản đầu: video, tài liệu) |
| FE | Trang khám phá khóa học (lọc, chi tiết, chọn lớp); nút đăng ký chống bấm hai lần |
| FE | **Không gian học:** danh sách khóa theo trạng thái; trang học có mục lục bên trái, trình phát video, trình xem PDF, nút xác nhận đọc, biểu tượng khóa |
| FE | Trang nhiệm vụ của tôi; responsive từ 360 px cho các trang học viên |
| QA | **k6: 50 người cùng đăng ký lớp còn 5 chỗ** → đúng 5 ghi danh (NFR-P03, AT-06); test tua video không được tính |

**Kết quả demo:** trọn vẹn **AD03**; học viên học video, đóng trình duyệt, mở lại tiếp tục đúng vị trí.

### Sprint 6 — Đánh giá và xét hoàn thành (tuần 13–14) → hoàn thành AD04

**FR:** FR04-10 → FR04-13, FR04-17, FR04-18.

| Mảng | Công việc |
|---|---|
| BE | Bắt đầu lần làm quiz (kiểm tra số lần, không có lần đang mở); trả đề đã xáo trộn, không có đáp án; lưu nháp câu trả lời; nộp bài (chống nộp trùng); chấm theo PL-05; cập nhật `BestScore` |
| BE | Job nền: chuyển lần làm quá giờ sang `EXPIRED` và chấm phần đã lưu |
| BE | Nộp bài tập (tệp, lần nộp, nộp lại); GV xem bài nộp trong phạm vi, chấm điểm, nhận xét; chấm lại ghi nhật ký |
| BE | Hoàn thiện `CompletionEngine`: đủ 5 loại hoạt động, chỉ tính hoạt động bắt buộc, cập nhật `Enrollments` (COMPLETED/PASSED, ProgressPercent); thông báo khi hoàn thành |
| FE | Màn hình làm quiz: đồng hồ đếm ngược theo giờ máy chủ, chuyển câu, cảnh báo trước khi nộp, màn hình kết quả theo PL-02 |
| FE | Nộp bài tập; GV: danh sách bài cần chấm, xem tệp, nhập điểm/nhận xét |
| FE | Trang tiến độ cá nhân: hoạt động còn thiếu, điểm từng hoạt động |
| QA | Bộ dữ liệu có đáp án kỳ vọng cho chấm điểm (NFR-D05); AT-08 (chưa đủ tiên quyết, chưa đạt quiz) |

**Kết quả demo:** trọn vẹn **AD04**: học viên học hết, làm quiz trượt, làm lại đạt, khóa chuyển Hoàn thành.

### Sprint 7 — Học Blended và tổng hợp kết quả (tuần 15–16) → hoàn thành AD05

**FR:** FR04-06, FR04-14 → FR04-16, FR04-19, FR04-20.

| Mảng | Công việc |
|---|---|
| BE | Lịch học của NV và của GV; thông tin buổi (địa điểm, link, chuẩn bị) |
| BE | Điểm danh theo buổi (chỉ học viên thuộc lớp – BR-08); cập nhật tiến độ hoạt động SESSION |
| BE | Theo dõi học viên theo lớp/khóa (ma trận học viên × hoạt động) |
| BE | Chốt kết quả khi kết thúc lớp: xem danh sách đủ/chưa đủ điều kiện, chốt `CLOSED/FAILED`; transaction toàn lớp |
| BE | View `vw_PathProgress`; API tiến độ chương trình |
| BE | Job nền: nhắc hạn trước 3 ngày, nhắc lịch buổi học trước 1 ngày, gắn cờ quá hạn |
| FE | Lịch học dạng lịch tháng/tuần cho NV và GV |
| FE | Màn hình điểm danh nhanh (chọn tất cả có mặt, sửa ngoại lệ); ma trận theo dõi lớp |
| FE | Màn hình chốt kết quả lớp; trang tiến độ chương trình (nhãn "Công nhận từ ghi danh khác") |
| QA | AT-05, AT-09, AT-10; test chương trình A, B dùng chung khóa SQL ra tiến độ đúng |

**Kết quả demo:** trọn vẹn **AD05**: mở lớp, học viên học trước buổi, GV điểm danh, chấm bài, QLĐT chốt kết quả.

### Sprint 8 — Diễn đàn và báo cáo (tuần 17–18)

**FR:** FR05-01 → FR05-07, FR06-01 → FR06-06.

| Mảng | Công việc |
|---|---|
| BE | Diễn đàn: bật/tắt, chỉ đọc; chủ đề, phản hồi, tệp đính kèm, chỉnh sửa bài của mình, chấp nhận câu trả lời, ghim, ẩn; kiểm tra quyền khóa/lớp; thông báo phản hồi |
| BE | Hoàn thiện 4 view báo cáo; API báo cáo triển khai, kết quả, phòng ban/chương trình, lớp phụ trách, hồ sơ cá nhân; xuất XLSX/CSV (chạy nền nếu lớn) |
| BE | Tối ưu chỉ mục cho báo cáo; kiểm tra p95 ≤ 5 giây với 10.000 ghi danh |
| FE | Diễn đàn: danh sách chủ đề (lọc, tìm), chi tiết chủ đề, soạn bài, đính kèm, thao tác điều hành |
| FE | Dashboard QLĐT (thẻ KPI, biểu đồ); các trang báo cáo có bộ lọc kỳ/phòng ban/chương trình; nút xuất Excel |
| FE | Hồ sơ đào tạo cá nhân; báo cáo lớp cho GV |
| QA | NFR-D05: so số liệu báo cáo với bộ dữ liệu có giá trị kỳ vọng; AT-12 diễn đàn lớp khác |

**Kết quả demo:** QLĐT xem dashboard KPI-01 → KPI-06, xuất Excel; học viên hỏi đáp trong diễn đàn lớp.

### Sprint 9 — Hoàn thiện, kiểm thử và triển khai (tuần 19–20)

| Mảng | Công việc |
|---|---|
| Kiểm thử | Chạy toàn bộ Playwright AT-01 → AT-15; k6 với 100 người đồng thời (NFR-P01); kiểm tra bảo mật theo OWASP Top 10 (đổi ID trong URL, XSS diễn đàn, upload tệp lạ, CSRF) |
| BE | Sửa lỗi; xem lại log không chứa dữ liệu nhạy cảm; cấu hình sao lưu và **thử khôi phục** (NFR-R03) |
| FE | Rà khả năng tiếp cận (tương phản, nhãn form, bàn phím – NFR-U05); kiểm tra Chrome, Edge, trình duyệt di động (NFR-U06) |
| Triển khai | Dựng staging/production: IIS hoặc Docker, HTTPS, chuỗi kết nối trong biến môi trường, tài khoản DB quyền tối thiểu |
| Tài liệu | Hướng dẫn cài đặt, cấu hình, migration, sao lưu/khôi phục; mô tả API (OpenAPI); hướng dẫn sử dụng theo 4 vai trò (NFR-M05) |
| UAT | Người dùng thử theo kịch bản 5 quy trình; ghi nhận lỗi và sửa |

**Kết quả:** bản phát hành MVP, biên bản nghiệm thu, báo cáo kiểm thử.

---

## 5. Phân bổ theo mảng

### 5.1. Backend: module và sprint

| Module | Bảng | S1 | S2 | S3 | S4 | S5 | S6 | S7 | S8 |
|---|---|:-:|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
| Identity, Organization | Users, UserRoles, Departments, Positions | ● | | | | | | | |
| Audit | AuditLogs | ● | ○ | ○ | ○ | ○ | ○ | ○ | ○ |
| Notification | Notifications | | | ● | ○ | ○ | ○ | ● | ○ |
| Catalog | Categories, Courses, CourseVersions, Modules, LearningActivities, InstructorAssignments | | ● | ● | | | | | |
| Assessment (soạn) | Questions | | | ● | | | | | |
| Documents | Documents, DocumentVersions, DocumentAccess | | | ● | | | | | |
| Training | LearningPaths, LearningPathCourses, TrainingAssignments, Classes, ClassSessions, Enrollments | | | | ● | ● | | ● | |
| Learning | ActivityProgress, Attendances | | | | | ● | ● | ● | |
| Assessment (làm, chấm) | QuizAttempts, AssignmentSubmissions | | | | | | ● | | |
| Forum | ForumPosts | | | | | | | | ● |
| Reporting | 4 view | | | | | | | ● | ● |

● làm chính, ○ bổ sung (ghi nhật ký, gửi thông báo cho tính năng mới).

### 5.2. Frontend: nhóm màn hình

| Nhóm màn hình | Vai trò dùng | Sprint | Số màn hình (ước tính) |
|---|---|---|:-:|
| Đăng nhập, hồ sơ, đổi mật khẩu, thông báo | Mọi người | S1, S3 | 4 |
| Quản trị tài khoản, tổ chức, vai trò, nhật ký | QTH | S1 | 5 |
| Danh mục, khóa học, trình soạn khóa, câu hỏi, duyệt | QLĐT, GV | S2, S3 | 7 |
| Kho tài liệu | Mọi người | S3 | 4 |
| Chương trình, lớp, lịch buổi, wizard giao học, danh sách ghi danh | QLĐT | S4 | 6 |
| Khám phá, khóa học của tôi, nhiệm vụ, trang học, làm quiz, nộp bài | NV | S5, S6 | 7 |
| Chấm bài, điểm danh, theo dõi lớp, lịch dạy | GV | S6, S7 | 4 |
| Chốt kết quả, tiến độ chương trình | QLĐT | S7 | 2 |
| Diễn đàn | Mọi người | S8 | 3 |
| Dashboard, báo cáo, hồ sơ đào tạo | QLĐT, GV, NV | S8 | 6 |
| **Tổng** | | | **khoảng 48** |

### 5.3. Thành phần dùng chung nên làm sớm (S0–S1)

- Bảng có phân trang/lọc/sắp xếp phía máy chủ và giữ bộ lọc khi quay lại (NFR-U07).
- Ô chọn đối tượng (phòng ban, chức danh, nhân viên) dùng ở giao học, phân quyền tài liệu.
- Nhãn trạng thái thống nhất (màu + chữ, không chỉ màu – NFR-U05).
- Xử lý lỗi API chung, thông báo thành công/thất bại (NFR-U03).
- Trình tải tệp có thanh tiến độ; trình phát video; trình xem PDF.

---

## 6. Kiểm thử theo sprint

| Loại | Công cụ | Khi nào | Phạm vi tối thiểu |
|---|---|---|---|
| Đơn vị | xUnit | Mọi sprint | Chấm điểm quiz, xét hoàn thành, T1–T4, tính tiến độ chương trình, chính sách PL-01 → PL-07 |
| Tích hợp | xUnit + Testcontainers | Từ S1 | Ràng buộc CSDL (khóa ngoại kép, unique có lọc), transaction ghi danh, kiểm tra quyền API |
| E2E | Playwright | Từ S3, chạy đủ ở S9 | AT-01 → AT-15, 5 quy trình |
| Tải | k6 | S5 (ghi danh đồng thời), S8 (báo cáo), S9 (toàn hệ thống) | NFR-P01 → P03 |
| Bảo mật | Thủ công + OWASP ZAP | S9 (và mỗi sprint với API mới) | NFR-S03 → S08 |

---

## 7. Rủi ro và cách giảm

| Rủi ro | Ảnh hưởng | Cách giảm |
|---|---|---|
| Chưa chốt chính sách ở mục 2.1 | Làm lại logic ghi danh, hoàn thành | Dùng giả định mặc định, ghi vào tài liệu; tách chính sách thành class riêng để đổi dễ |
| Logic T1–T4 và tiến độ chương trình phức tạp | Sai số liệu KPI | Viết test đơn vị trước khi code (S4, S7); bộ dữ liệu kỳ vọng |
| Video dung lượng lớn | Chậm, tốn ổ đĩa | Giới hạn kích thước; yêu cầu MP4 H.264 "faststart"; để HLS là hướng mở rộng |
| Trình soạn khóa và wizard giao học tốn công frontend | Trễ S2, S4 | Làm phiên bản đơn giản trước (form + danh sách), kéo thả để sau |
| Báo cáo chậm khi dữ liệu lớn | Không đạt NFR-P02 | Dùng view + chỉ mục; kiểm thử với seed 10.000 ghi danh từ S4 |
| Thiếu người kiểm thử | Lỗi dồn về S9 | Mỗi story có ca kiểm thử trong Definition of Done; demo cuối mỗi sprint |

---

## 8. Điều chỉnh theo quy mô nhóm

| Nhóm | Cách điều chỉnh | Thời gian ước tính |
|---|---|---|
| 4 người (mặc định) | Như kế hoạch | 20 tuần |
| 2 người (1 BE, 1 FE) | Giữ thứ tự; mỗi sprint 3 tuần; gộp S8 và S9 phần tài liệu | khoảng 28–30 tuần |
| 1 người (đồ án cá nhân) | Ưu tiên MVP cốt lõi: S0–S7 (đủ 5 quy trình); diễn đàn và báo cáo làm bản tối giản (1 trang báo cáo + xuất Excel); bỏ kiểm thử tải toàn hệ thống, giữ test ghi danh đồng thời | khoảng 24–28 tuần nếu chỉ làm MVP cốt lõi |

**Thứ tự ưu tiên nếu phải cắt giảm** (giữ được 5 quy trình AD01–AD05):

1. Giữ: S0–S7.
2. Giảm: FR06 chỉ còn FR06-01, FR06-05, FR06-06; diễn đàn bỏ ghim/chấp nhận câu trả lời.
3. Hoãn: xem trước Office (chỉ tải về), nhập tài khoản từ Excel, kiểm thử khả năng tiếp cận chi tiết.
