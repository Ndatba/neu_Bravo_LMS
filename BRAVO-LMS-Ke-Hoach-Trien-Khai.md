# BRAVO LMS — Đề xuất công nghệ và kế hoạch triển khai (một người thực hiện)

**Phiên bản:** 1.1  
**Ngày:** 12/12/2026  
**Căn cứ:** `BRAVO-LMS-Dac-Ta-Yeu-Cau.md` (1.2), `BRAVO-LMS-Mo-Ta-5-Quy-Trinh.md` (1.2), `BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md`, `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md`.

> **Giả định:** một người làm cả backend, frontend và kiểm thử; khoảng **25–30 giờ/tuần**; sprint **2 tuần**; tổng **13 sprint ≈ 26 tuần**. Làm bán thời gian (khoảng 15 giờ/tuần) thì giữ thứ tự và nhân đôi thời gian mỗi sprint, hoặc dùng phương án MVP tối thiểu ở mục 6.
>
> Bản kế hoạch cho nhóm 4 người (20 tuần) được lưu tại `_backup-29-bang/BRAVO-LMS-Ke-Hoach-Trien-Khai-nhom-4-nguoi.md`.

---

## 1. Nguyên tắc khi làm một mình

1. **Làm theo lát dọc (vertical slice):** mỗi tính năng làm trọn từ CSDL → API → màn hình → test rồi mới sang tính năng khác. Không làm hết backend rồi mới làm frontend, vì sẽ không có gì để demo và dễ lệch API.
2. **Nhịp mỗi sprint:** tuần 1 làm backend + test đơn vị, tuần 2 làm frontend + E2E cho luồng chính + demo. Ngày cuối sprint dành để dọn nợ kỹ thuật và cập nhật tài liệu.
3. **Ít công cụ, ít hạ tầng:** chỉ thêm thư viện khi tiết kiệm công rõ ràng. Không tách microservice, không dùng message queue.
4. **Ưu tiên phần chấm điểm của đồ án:** 5 quy trình AD01–AD05, các quy tắc BR, ràng buộc CSDL. Phần "đẹp" (kéo thả, biểu đồ) làm sau cùng.
5. **Test có chọn lọc:** test kỹ phần logic dễ sai (ghi danh, chấm điểm, xét hoàn thành, tiến độ chương trình, kiểm tra quyền); màn hình CRUD đơn giản chỉ test tay.

---

## 2. Công nghệ đề xuất (bản gọn cho một người)

### 2.1. Kiến trúc

```
Trình duyệt (React SPA)
        │  HTTPS, cookie phiên HttpOnly + chống CSRF
        ▼
ASP.NET Core Web API (modular monolith, 1 tiến trình)
  ├── Identity, Organization, Audit, Notification
  ├── Catalog (khóa đào tạo, phiên bản, hoạt động, câu hỏi)
  ├── Documents
  ├── Training (chương trình, giao học, lớp, buổi, ghi danh)
  ├── Learning (tiến độ, quiz, bài nộp, điểm danh, xét hoàn thành)
  ├── Forum
  ├── Reporting (đọc từ view SQL)
  └── BackgroundService: nhắc hạn, quá hạn, đóng quiz hết giờ
        │                          │
        ▼                          ▼
SQL Server (27 bảng + 4 view)   Thư mục tệp trên ổ đĩa (video, tài liệu, bài nộp)
```

Khi triển khai, API phục vụ luôn tệp tĩnh của SPA (một ứng dụng, một cổng), nên không cần cấu hình reverse proxy riêng khi demo.

### 2.2. Bảng công nghệ

| Tầng | Chọn | Lý do / yêu cầu | Đã lược bớt so với bản nhóm |
|---|---|---|---|
| CSDL | **SQL Server 2022 Developer** (miễn phí) | Unique index có lọc (BR-15), khóa ngoại kép, `ISJSON`, full-text (FR02-14) | — |
| Backend | **ASP.NET Core 8, C#** | Ổn định, nhiều tài liệu tiếng Việt | Gộp còn **2 project**: `Api` và `Tests` (chia thư mục theo module bên trong) thay vì 4 project |
| Dữ liệu | **EF Core 8** (migration, CRUD) + SQL thuần qua `FromSql`/`ExecuteSql` cho báo cáo và câu lệnh điều kiện | Truy vấn tham số hóa (NFR-S06) | Bỏ Dapper |
| Kiểm tra đầu vào | Data Annotations + kiểm tra nghiệp vụ trong service | NFR-S06 | Bỏ FluentValidation |
| Xác thực | Cookie authentication + `PasswordHasher<T>` + Antiforgery | NFR-S01, S02, S08 | — |
| Giới hạn đăng nhập | Rate limiting có sẵn + `FailedLoginCount`, `LockoutUntil` | NFR-S09 | — |
| Tác vụ nền | **`BackgroundService`** có sẵn của .NET, chạy mỗi 5–15 phút | Nhắc hạn, quá hạn, đóng quiz hết giờ | Bỏ Hangfire |
| Log | **Serilog** ghi tệp theo ngày | NFR-M06, NFR-R05 | Bỏ Seq |
| Xuất Excel | **ClosedXML** | FR06-06 | Bỏ xuất CSV riêng (XLSX là đủ) |
| Làm sạch HTML | HtmlSanitizer | NFR-S06 | Nội dung diễn đàn dùng văn bản thuần + xuống dòng, không cần trình soạn rich text |
| API docs | Swashbuckle (Swagger) | Thử API nhanh; NFR-M05 | — |
| Frontend | **React 18 + TypeScript + Vite** | | — |
| Giao diện | **Ant Design 5**, locale `vi_VN` | Bảng, form, cây, lịch có sẵn → tiết kiệm nhiều công nhất | — |
| Gọi API | **TanStack Query** + client sinh tự động bằng `openapi-typescript` hoặc `orval` | Không phải viết tay kiểu dữ liệu | — |
| Điều hướng, ngày giờ | React Router 6, dayjs (utc, timezone) | NFR-U02, NFR-D06 | — |
| Video | Thẻ `<video>` HTML5 + API phát tệp có Range | FR04-04, NFR-P04 | Bỏ video.js |
| Xem tài liệu | Nhúng PDF bằng trình xem có sẵn của trình duyệt (`<iframe>`/`<object>`) | FR02-15 | Bỏ pdf.js; tệp Office chỉ tải về |
| Biểu đồ | `@ant-design/charts` (chỉ ở dashboard) | F06 | — |
| Test backend | **xUnit** + SQL Server dev (DB test riêng, tạo lại mỗi lần chạy) | Kiểm tra ràng buộc CSDL thật | Bỏ Testcontainers (đỡ phụ thuộc Docker) |
| Test E2E | **Playwright**, chỉ 5 luồng AD và vài ca quyền | AT trọng yếu | Không phủ toàn bộ AT bằng tự động |
| Test tải | **k6**, 2 kịch bản | NFR-P03 (ghi danh đồng thời), NFR-P01 (100 người) | — |
| Mã nguồn | Git + GitHub (repo riêng tư), GitHub Actions build + test | NFR-M04 | Không cần quy trình review |
| Quản lý công việc | GitHub Projects (bảng Kanban) | | Bỏ Jira |
| Triển khai demo | Windows + IIS, hoặc Docker trên VPS; HTTPS | NFR-S05 | — |

### 2.3. Các điểm kỹ thuật cần thiết kế kỹ

| Điểm | Cách làm | Yêu cầu |
|---|---|---|
| Ghi danh lớp đồng thời | Một transaction: `UPDATE Classes SET EnrolledCount += 1 WHERE … AND EnrolledCount < Capacity` → nếu 0 dòng thì báo lớp đầy → `INSERT Enrollments`; bắt lỗi unique index để báo "đã ghi danh" | BR-06, BR-15, NFR-P03 |
| Giao học cho nhiều người | Xử lý T1–T4 cho từng nhân viên; mỗi lô 200 người một transaction; trả bảng kết quả: tạo mới / dùng chung / công nhận | FR03-09, BR-15, BR-16 |
| Theo dõi xem video | Heartbeat mỗi 15 giây kèm vị trí; máy chủ chỉ cộng `WatchedSeconds` tối đa bằng thời gian thực giữa hai heartbeat (chặn tua) | FR04-04, FR04-05 |
| Thời gian làm quiz | Hạn = `StartedAt` + thời lượng, tính ở máy chủ; nộp quá hạn bị chặn; job nền chuyển lần quá giờ sang `EXPIRED` | FR04-10, NFR-D03 |
| Ẩn đáp án | DTO câu hỏi cho học viên không có `isCorrect`; trả đáp án theo PL-02 | FR04-08 |
| Xét hoàn thành | Một service `CompletionService` gọi sau mỗi thay đổi tiến độ/điểm/điểm danh | FR04-17, FR04-18, BR-09 |
| Tiến độ chương trình | View `vw_PathProgress` theo quy tắc công nhận | FR04-20, BR-16 |
| Tệp có kiểm tra quyền | Tệp để ngoài thư mục web; API `/api/files/{id}` kiểm tra quyền rồi trả tệp (có Range) | NFR-S04, NFR-S07 |
| Nhật ký | `AuditService.Log(...)` gọi từ các thao tác nhạy cảm | NFR-S11 |

---

## 3. Cần chuẩn bị trước khi code (Sprint 0)

### 3.1. Nghiệp vụ: chốt giả định

| # | Nội dung còn mở (mục 8 đặc tả) | Giả định dùng cho đồ án |
|---|---|---|
| 1 | Quy mô người dùng, video | 1.000 tài khoản, 100 đồng thời; video MP4 ≤ 500 MB |
| 2 | Gia hạn, học bù, thi lại, nộp lại | Theo cấu hình hoạt động; không gia hạn tự động; QLĐT sửa hạn thủ công |
| 3 | Lớp đầy, duyệt đăng ký, chuyển lớp | Lớp đầy thì từ chối; không duyệt đăng ký; chuyển lớp = rút + đăng ký lại |
| 4 | Nhiều khóa Blended trong một chương trình | QLĐT chọn lớp cho từng khóa khi giao |
| 5 | Thời hiệu công nhận kết quả | Công nhận mọi kết quả Đạt (BR-16) |
| 6 | Chứng nhận, xếp loại | Ngoài phạm vi |
| 7 | Diễn đàn sau khi hoàn thành/rời lớp | Vẫn xem được, không đăng bài |

Ghi bảng này vào chương "Giả định" của báo cáo để hội đồng thấy các quyết định là có chủ ý.

### 3.2. Danh sách chuẩn bị

| Hạng mục | Việc cần làm | Thời lượng |
|---|---|---|
| Công cụ | Cài .NET 8 SDK, Node 20 LTS, SQL Server 2022 Developer + SSMS, VS Code hoặc Visual Studio/Rider, Git | 0,5 ngày |
| Repo | 1 repo, 2 thư mục `backend/`, `frontend/`; `.gitignore`; `appsettings.Development.json` và user-secrets (không commit mật khẩu) | 0,5 ngày |
| CSDL | Chuyển đặc tả 27 bảng thành entity + migration ban đầu; bổ sung bằng SQL thuần các phần EF không sinh được (khóa ngoại kép, CHECK phức tạp, full-text, 4 view) | 3 ngày |
| Dữ liệu mẫu | Script seed: 4 vai trò, 10 phòng ban, 10 chức danh, 50 tài khoản demo (có đủ 4 vai trò); script sinh 1.000 nhân viên + 10.000 ghi danh để test tải | 1 ngày |
| Khung backend | Cookie auth, xử lý lỗi chuẩn (ProblemDetails), Serilog, Swagger, phân trang dùng chung | 1 ngày |
| Khung frontend | Vite + Ant Design + Router + Query; layout có menu theo vai trò; trang đăng nhập; client sinh từ Swagger | 1,5 ngày |
| Wireframe | Phác nhanh (giấy hoặc Figma) khoảng 15 màn hình quan trọng nhất: trình soạn khóa, wizard giao học, trang học, làm quiz, điểm danh, dashboard | 1 ngày |
| Truy vết | Bảng FR → sprint → màn hình → ca kiểm thử (dùng luôn cho chương kiểm thử của báo cáo) | 0,5 ngày |
| Dữ liệu thử | 5 video MP4 ngắn, 10 PDF, vài DOCX/XLSX | 0,5 ngày |

**Cấu trúc mã nguồn:**

```
backend/
  BravoLms.Api/
    Common/          # auth, lỗi, phân trang, FileStorage, AuditService
    Data/            # AppDbContext, Migrations, Seed, Views.sql
    Features/
      Identity/ Organization/ Catalog/ Documents/ Training/ Learning/ Forum/ Reports/ Notifications/
                     # mỗi thư mục: Controller, Service, DTO
    Jobs/            # BackgroundService
  BravoLms.Tests/
frontend/
  src/
    api/ layouts/ components/
    pages/
      admin/ catalog/ documents/ training/ learning/ teaching/ forum/ reports/
e2e/  load/
```

---

## 4. Lộ trình 13 sprint (26 tuần)

| Sprint | Tuần | Lát tính năng | Quy trình xong | Bảng CSDL dùng tới |
|---|---|---|---|---|
| S0 | 1–2 | Chuẩn bị, khung dự án, migration | — | 27 bảng |
| S1 | 3–4 | Đăng nhập, tài khoản, tổ chức, vai trò, nhật ký | — | Users, UserRoles, Departments, Positions, AuditLogs |
| S2 | 5–6 | Danh mục, khóa đào tạo, phiên bản, chương, hoạt động, upload | — | Categories, Courses, CourseVersions, Modules, LearningActivities, InstructorAssignments |
| S3 | 7–8 | Câu hỏi quiz, gửi duyệt, xuất bản, phiên bản mới, thông báo | **AD01** | Questions, Notifications |
| S4 | 9–10 | Kho tài liệu | — | Documents, DocumentVersions, DocumentAccess |
| S5 | 11–12 | Chương trình, mở lớp, lịch buổi, phân công GV lớp | — | LearningPaths, LearningPathCourses, Classes, ClassSessions |
| S6 | 13–14 | Giao học, mở đăng ký, ghi danh (T1–T4) | **AD02** | TrainingAssignments, Enrollments |
| S7 | 15–16 | Khám phá, đăng ký, trang học video/tài liệu | **AD03** | ActivityProgress |
| S8 | 17–18 | Làm quiz, nộp và chấm bài tập, xét hoàn thành | **AD04** | QuizAttempts, AssignmentSubmissions |
| S9 | 19–20 | Lịch học, điểm danh, theo dõi lớp, chốt kết quả, tiến độ chương trình, nhắc hạn | **AD05** | Attendances |
| S10 | 21–22 | Diễn đàn | — | ForumPosts |
| S11 | 23–24 | Báo cáo, dashboard, hồ sơ đào tạo, xuất Excel | — | 4 view |
| S12 | 25–26 | Kiểm thử tổng, bảo mật, triển khai, tài liệu, dự phòng | Toàn bộ | — |

**Mốc kiểm tra tiến độ:**

| Mốc | Cuối tuần | Phải có | Nếu trễ |
|---|---|---|---|
| M1 | 8 | AD01 chạy trọn | Chuyển sang phương án MVP tối thiểu (mục 6) |
| M2 | 14 | AD02 chạy trọn | Rút gọn kho tài liệu và diễn đàn |
| M3 | 20 | Đủ 5 quy trình AD01–AD05 | Báo cáo chỉ làm FR06-01, FR06-05, FR06-06 |
| M4 | 26 | Bản demo trên máy chủ, tài liệu hoàn chỉnh | — |

Kể từ M3 hệ thống đã đủ cho phần cốt lõi của đồ án. Các sprint sau là phần làm đầy và có thể co giãn.

---

## 5. Chi tiết từng sprint

Mỗi sprint ghi **BE** (tuần 1), **FE** (tuần 2), **Test** và **Demo**. Mục "Làm gọn" nêu những gì cố ý đơn giản hóa so với đặc tả để kịp thời gian.

### S0 — Chuẩn bị (tuần 1–2)

Như mục 3.2. **Demo:** đăng nhập bằng tài khoản seed, thấy menu đúng vai trò (dữ liệu giả), migration tạo đủ 27 bảng, CI chạy xanh.

### S1 — Quản trị hệ thống (tuần 3–4)

**FR:** FR01-01 → 04, FR01-06 → 08, FR01-10.

| Mảng | Công việc |
|---|---|
| BE | Đăng nhập/đăng xuất; khóa tạm sau 5 lần sai; vô hiệu phiên khi khóa tài khoản/đổi mật khẩu; đổi mật khẩu, sửa hồ sơ |
| BE | API phòng ban (cây), chức danh, tài khoản (tạo, sửa, khóa/mở), gán/thu hồi vai trò; `AuditService`; API tra cứu nhật ký |
| BE | Policy theo `RoleCode`; khung `ScopeService` (mở rộng cho GV ở S2) |
| FE | Đăng nhập, đổi mật khẩu, hồ sơ; quản trị: cây phòng ban, chức danh, bảng tài khoản (lọc, phân trang), gán vai trò, nhật ký; trang 403 |
| Test | Test đơn vị khóa tài khoản; test tích hợp: NV gọi API quản trị bị từ chối (403) |
| Làm gọn | Không nhập tài khoản từ Excel; QTH đặt mật khẩu ban đầu |

**Demo:** QTH tạo nhân viên, gán vai trò GV; đăng nhập bằng 4 vai trò thấy 4 menu khác nhau.

### S2 — Soạn khóa đào tạo (tuần 5–6)

**FR:** FR02-01 → FR02-06.

| Mảng | Công việc |
|---|---|
| BE | Danh mục khóa đào tạo (cây); CRUD khóa đào tạo; tự tạo phiên bản 1 ở trạng thái Nháp; CRUD chương và hoạt động 5 loại; đổi thứ tự; tiên quyết (cùng phiên bản, không vòng lặp) |
| BE | `FileStorage` (lưu ổ đĩa, tên tệp ngẫu nhiên, kiểm tra đuôi/kích thước theo cấu hình); upload học liệu; API phát tệp có Range và kiểm tra quyền |
| BE | Phân công GV nội dung; GV chỉ sửa khóa mình phụ trách |
| FE | Cây danh mục; danh sách khóa; form tạo khóa; **trình soạn khóa** (cây chương–hoạt động bên trái, form chi tiết bên phải); upload có thanh tiến độ; phân công GV |
| Test | Test chặn GV sửa khóa khác; test CHECK theo loại hoạt động |
| Làm gọn | Đổi thứ tự bằng nút lên/xuống thay vì kéo thả |

**Demo:** QLĐT tạo khóa "ERP cơ bản", phân công GV; GV thêm 2 chương, 4 hoạt động (video, PDF, buổi học, quiz rỗng).

### S3 — Câu hỏi, kiểm duyệt, xuất bản (tuần 7–8) → AD01

**FR:** FR02-07 → FR02-10, FR04-08, FR04-09, FR01-05.

| Mảng | Công việc |
|---|---|
| BE | CRUD câu hỏi (`OptionsJson`), sao chép câu hỏi giữa quiz; cấu hình quiz/bài tập |
| BE | Gửi duyệt với bộ kiểm tra hợp lệ (Self-paced không có buổi học, Blended có buổi học và hoạt động tự học, quiz có câu hỏi…); duyệt, trả về kèm phản hồi, xuất bản (phiên bản cũ → `ARCHIVED`); tạo phiên bản mới bằng sao chép; ngừng công bố khóa |
| BE | Thông báo trong ứng dụng: tạo, danh sách, đánh dấu đã đọc; gửi khi phân công, gửi duyệt, trả về, xuất bản |
| FE | Soạn câu hỏi (một/nhiều đáp án, đúng/sai); cấu hình quiz/bài tập; nút gửi duyệt hiển thị danh sách lỗi; trang duyệt cho QLĐT (xem trước nội dung, phản hồi); lịch sử phiên bản; chuông thông báo (gọi lại mỗi 60 giây) |
| Test | Test đơn vị bộ kiểm tra gửi duyệt; E2E luồng AD01 |
| Làm gọn | Chỉ thông báo trong ứng dụng, không gửi email |

**Demo:** trọn **AD01**: soạn → gửi duyệt → bị trả về → sửa → xuất bản → tạo phiên bản 2.

### S4 — Kho tài liệu (tuần 9–10)

**FR:** FR02-11 → FR02-16.

| Mảng | Công việc |
|---|---|
| BE | Danh mục tài liệu; tài liệu và phiên bản; gửi duyệt/công bố/ngừng công bố; phạm vi truy cập (toàn bộ, phòng ban, vai trò); tìm kiếm full-text; kiểm tra quyền khi tải tệp |
| BE | Cho hoạt động chọn `DocumentVersionId` (chỉ phiên bản đã duyệt và có quyền) |
| FE | Trang kho: tìm, lọc danh mục, xem trước PDF, tải về; form đăng tài liệu, tải phiên bản mới; phân quyền tài liệu; hộp chọn tài liệu trong trình soạn khóa |
| Test | Test tài liệu `RESTRICTED` không tải được qua URL trực tiếp (AT-12) |
| Làm gọn | Chỉ xem trước PDF; tệp Office tải về |

**Demo:** GV đăng tài liệu "Quy trình triển khai ERP", QLĐT công bố cho Phòng Triển khai; nhân viên phòng khác không thấy; GV gắn tài liệu vào khóa đào tạo.

### S5 — Chương trình và lớp (tuần 11–12)

**FR:** FR03-01, FR03-03, FR03-04, FR03-11.

| Mảng | Công việc |
|---|---|
| BE | CRUD chương trình, khóa trong chương trình (bắt buộc/tùy chọn, tiên quyết, `AcceptPriorResult`) |
| BE | Mở lớp từ phiên bản Blended đã xuất bản; lập lịch buổi (trong khoảng thời gian lớp); phân công GV lớp/buổi; trạng thái lớp (tự chuyển `SCHEDULED` khi đủ buổi); kết thúc/hủy lớp (lý do ghi nhật ký) |
| FE | Trang chương trình; trang lớp: thông tin, danh sách buổi, GV; form thêm buổi học |
| Test | Test không mở lớp từ phiên bản Nháp hoặc khóa Self-paced; buổi ngoài khoảng thời gian lớp bị chặn |
| Làm gọn | Lịch buổi dạng bảng, chưa làm dạng lịch tháng (để S9) |

**Demo:** tạo chương trình "Onboarding triển khai" gồm 3 khóa; mở lớp ERP-2027-01 với 3 buổi học.

### S6 — Giao học và ghi danh (tuần 13–14) → AD02

**FR:** FR03-02, FR03-05, FR03-08 (phần giao), FR03-09, FR03-10.

| Mảng | Công việc |
|---|---|
| BE | **Giao học:** chọn khóa/lớp/chương trình + đối tượng (toàn bộ/phòng ban/chức danh/cá nhân) + hạn → chốt danh sách nhân viên → API xem trước (T1–T4) → xác nhận → tạo `TrainingAssignments` (mỗi người một dòng, chung `BatchId`) và `Enrollments` |
| BE | **Mở đăng ký:** tạo dòng `OPEN` cho khóa Self-paced hoặc lớp, có thời gian mở |
| BE | Danh sách ghi danh theo khóa/lớp; rút/hủy ghi danh (giảm `EnrolledCount`, ghi lý do vào nhật ký); thông báo cho người được giao |
| FE | **Wizard giao học 4 bước:** chọn nội dung → chọn đối tượng → đặt hạn (chọn lớp nếu Blended) → xem trước (tạo mới / dùng chung / công nhận) và xác nhận |
| FE | Form mở đăng ký; bảng danh sách học viên (lọc trạng thái, nguồn) |
| Test | **Test đơn vị đủ 4 tình huống T1–T4**; test giao chương trình A rồi B cùng chứa khóa SQL không tạo ghi danh trùng (BR-15) |

**Demo:** trọn **AD02**: giao chương trình cho Phòng Triển khai; nhân viên đã học SQL được công nhận, nhân viên đang học SQL được dùng chung ghi danh.

### S7 — Đăng ký và học Self-paced (tuần 15–16) → AD03

**FR:** FR03-06 → FR03-08, FR03-12, FR04-01 → FR04-05, FR04-07.

| Mảng | Công việc |
|---|---|
| BE | Danh sách khóa/lớp đang mở cho người dùng hiện tại; đăng ký Self-paced; đăng ký lớp có giới hạn chỗ (transaction điều kiện) |
| BE | Khóa đào tạo của tôi, nhiệm vụ được giao; mở nội dung theo phiên bản đã ghi danh; khóa/mở hoạt động theo tiên quyết; heartbeat video (chặn tua), vị trí tiếp tục, xác nhận đọc; `CompletionService` bản đầu (video, tài liệu) |
| FE | Trang khám phá (lọc, chi tiết, chọn lớp, nút đăng ký chống bấm hai lần); khóa đào tạo của tôi; nhiệm vụ của tôi |
| FE | **Trang học:** mục lục bên trái có biểu tượng trạng thái/khóa, khung nội dung (video, PDF, nút xác nhận đọc), thanh tiến độ; responsive từ 360 px |
| Test | **k6: 50 người cùng đăng ký lớp còn 5 chỗ → đúng 5 ghi danh** (NFR-P03, AT-06); test tua video không được tính |

**Demo:** trọn **AD03**; học video giữa chừng, đóng trình duyệt, mở lại tiếp tục đúng chỗ.

### S8 — Đánh giá và xét hoàn thành (tuần 17–18) → AD04

**FR:** FR04-10 → FR04-13, FR04-17, FR04-18.

| Mảng | Công việc |
|---|---|
| BE | Bắt đầu lần làm quiz (kiểm tra số lần, không có lần đang mở); trả đề đã xáo, không có đáp án; lưu câu trả lời; nộp (chống nộp trùng); chấm theo PL-05; cập nhật `BestScore`; job đóng lần làm hết giờ |
| BE | Nộp bài tập (tệp, lần nộp, nộp lại); GV xem bài trong phạm vi, chấm điểm, nhận xét; chấm lại ghi nhật ký |
| BE | Hoàn thiện `CompletionService` cho 5 loại hoạt động; cập nhật `ProgressPercent`, `Status`, `Result` của ghi danh; thông báo khi hoàn thành |
| FE | Màn hình làm quiz (đồng hồ theo giờ máy chủ, chuyển câu, xác nhận nộp, kết quả theo PL-02); nộp bài tập; trang GV: bài cần chấm, xem tệp, nhập điểm/nhận xét; trang tiến độ cá nhân |
| Test | **Bộ test chấm điểm với đáp án kỳ vọng** (NFR-D05); test xét hoàn thành bỏ qua hoạt động tùy chọn; E2E AD04 |

**Demo:** trọn **AD04**: học hết, quiz trượt, làm lại đạt, khóa chuyển Hoàn thành.

### S9 — Học Blended và tổng hợp kết quả (tuần 19–20) → AD05

**FR:** FR04-06, FR04-14 → FR04-16, FR04-19, FR04-20.

| Mảng | Công việc |
|---|---|
| BE | Lịch học của NV và của GV; điểm danh theo buổi (chỉ học viên thuộc lớp – BR-08) → cập nhật tiến độ hoạt động buổi học |
| BE | Ma trận theo dõi học viên × hoạt động theo lớp; chốt kết quả lớp (`CLOSED/FAILED` cho người chưa đủ điều kiện, một transaction) |
| BE | View `vw_PathProgress`, API tiến độ chương trình; job nhắc hạn trước 3 ngày, nhắc buổi học trước 1 ngày |
| FE | Lịch học dạng tháng/tuần (component Calendar của Ant Design); màn hình điểm danh nhanh; ma trận theo dõi lớp; chốt kết quả; trang tiến độ chương trình (nhãn "Công nhận từ ghi danh khác") |
| Test | Test điểm danh học viên lớp khác bị chặn (AT-05); test tiến độ chương trình A, B dùng chung khóa SQL; E2E AD05 |

**Demo:** trọn **AD05**: mở lớp, học trước buổi, GV điểm danh và chấm bài, QLĐT chốt kết quả. **Mốc M3: đủ 5 quy trình.**

### S10 — Diễn đàn (tuần 21–22)

**FR:** FR05-01 → FR05-07.

| Mảng | Công việc |
|---|---|
| BE | Bật/tắt, chỉ đọc diễn đàn khóa và lớp; chủ đề, phản hồi, 1 tệp đính kèm; sửa bài của mình; chấp nhận câu trả lời; ghim, ẩn (ghi nhật ký); kiểm tra quyền khóa/lớp; thông báo phản hồi |
| FE | Danh sách chủ đề (tìm, lọc), chi tiết chủ đề với phản hồi, form đăng bài, nút điều hành cho GV/QLĐT |
| Test | Test thành viên lớp khác không xem được diễn đàn lớp (AT-12); test diễn đàn chỉ đọc không đăng được |
| Làm gọn | Nội dung là văn bản thuần, không có trình soạn rich text |
| Dùng thời gian dư | Nếu S1–S9 trễ, sprint này dùng để bù và diễn đàn làm trong 1 tuần |

### S11 — Báo cáo và hồ sơ (tuần 23–24)

**FR:** FR06-01 → FR06-06.

| Mảng | Công việc |
|---|---|
| BE | Hoàn thiện 3 view còn lại; API báo cáo triển khai, kết quả, phòng ban/chương trình, lớp phụ trách, hồ sơ cá nhân; xuất XLSX; thêm chỉ mục, đo p95 với 10.000 ghi danh |
| FE | Dashboard QLĐT (thẻ KPI-01 → KPI-06, 2–3 biểu đồ); 4 trang báo cáo có bộ lọc và nút xuất Excel; hồ sơ đào tạo cá nhân; báo cáo lớp cho GV |
| Test | **So số liệu báo cáo với bộ dữ liệu kỳ vọng** (NFR-D05) |

### S12 — Hoàn thiện và triển khai (tuần 25–26)

| Việc | Chi tiết |
|---|---|
| Kiểm thử | Chạy lại toàn bộ E2E; k6 100 người đồng thời (NFR-P01); tự kiểm tra bảo mật: sửa ID trên URL, chèn script vào diễn đàn, upload tệp `.exe` đổi đuôi, gọi API không có CSRF token |
| Triển khai | Dựng máy chủ demo (IIS hoặc VPS + Docker), HTTPS; chuỗi kết nối trong biến môi trường; tài khoản DB quyền tối thiểu; sao lưu hằng ngày và **thử khôi phục một lần** |
| Tài liệu | Hướng dẫn cài đặt, migration, sao lưu/khôi phục; Swagger; hướng dẫn sử dụng 4 vai trò; bảng kết quả kiểm thử theo AT |
| Dự phòng | Khoảng 1 tuần cho lỗi phát sinh và chỉnh giao diện |

---

## 6. Phương án MVP tối thiểu (khi thiếu thời gian)

Dùng khi trễ ở mốc M1 hoặc khi chỉ có khoảng **16–18 tuần**. Vẫn giữ đủ 5 quy trình AD01–AD05.

| Hạng mục | Bản đầy đủ | Bản tối thiểu |
|---|---|---|
| Kho tài liệu (S4) | Đầy đủ phân quyền, full-text | Chỉ đăng/duyệt/tải, phạm vi "toàn bộ" hoặc "phòng ban"; tìm theo tiêu đề bằng `LIKE`; gộp vào S3 |
| Chương trình và lớp (S5) + Giao học (S6) | 2 sprint | Gộp 1 sprint 3 tuần; wizard giao học còn 1 màn hình |
| Diễn đàn (S10) | Đủ FR05 | Chỉ diễn đàn chung khóa: chủ đề, phản hồi, ẩn bài; bỏ đính kèm, ghim, chấp nhận câu trả lời |
| Báo cáo (S11) | 5 báo cáo + dashboard | FR06-01 (bảng, không biểu đồ), FR06-05, FR06-06 |
| Kiểm thử tự động | 5 luồng E2E + k6 | Test đơn vị logic cốt lõi + 1 kịch bản k6 ghi danh đồng thời; E2E làm tay theo checklist |
| **Tổng** | 26 tuần | **khoảng 17 tuần** |

Các phần cắt được ghi vào chương "Hướng phát triển" của báo cáo.

---

## 7. Tổng hợp khối lượng

### 7.1. Backend theo module

| Module | Bảng | Sprint | Mức khó |
|---|---|---|---|
| Identity, Organization, Audit | Users, UserRoles, Departments, Positions, AuditLogs | S1 | Trung bình |
| Notification | Notifications | S3 (+ bổ sung các sprint sau) | Thấp |
| Catalog | Categories, Courses, CourseVersions, Modules, LearningActivities, InstructorAssignments, Questions | S2, S3 | Cao (kiểm tra gửi duyệt, phiên bản) |
| Documents | Documents, DocumentVersions, DocumentAccess | S4 | Trung bình |
| Training | LearningPaths, LearningPathCourses, TrainingAssignments, Classes, ClassSessions, Enrollments | S5, S6 | **Cao nhất** (T1–T4, sức chứa) |
| Learning | ActivityProgress, QuizAttempts, AssignmentSubmissions, Attendances | S7, S8, S9 | Cao (video, quiz, xét hoàn thành) |
| Forum | ForumPosts | S10 | Thấp |
| Reports | 4 view | S9, S11 | Trung bình |

### 7.2. Frontend theo nhóm màn hình

| Nhóm màn hình | Vai trò | Sprint | Số màn hình |
|---|---|---|:-:|
| Đăng nhập, hồ sơ, đổi mật khẩu, thông báo | Mọi người | S1, S3 | 4 |
| Quản trị tài khoản, tổ chức, vai trò, nhật ký | QTH | S1 | 5 |
| Danh mục, khóa đào tạo, trình soạn khóa, câu hỏi, duyệt | QLĐT, GV | S2, S3 | 7 |
| Kho tài liệu | Mọi người | S4 | 4 |
| Chương trình, lớp, buổi học, wizard giao học, ghi danh | QLĐT | S5, S6 | 6 |
| Khám phá, khóa của tôi, nhiệm vụ, trang học, làm quiz, nộp bài | NV | S7, S8 | 7 |
| Chấm bài, điểm danh, theo dõi lớp, lịch dạy | GV | S8, S9 | 4 |
| Chốt kết quả, tiến độ chương trình | QLĐT | S9 | 2 |
| Diễn đàn | Mọi người | S10 | 3 |
| Dashboard, báo cáo, hồ sơ đào tạo | QLĐT, GV, NV | S11 | 6 |
| **Tổng** | | | **khoảng 48** |

**Component dùng chung nên làm ngay ở S0–S1** (tiết kiệm nhiều thời gian về sau): bảng có phân trang/lọc phía máy chủ; ô chọn đối tượng (phòng ban, chức danh, nhân viên); nhãn trạng thái (màu + chữ); xử lý lỗi API và thông báo thành công/thất bại; ô tải tệp có tiến độ.

---

## 8. Rủi ro khi làm một mình

| Rủi ro | Cách giảm |
|---|---|
| Ước lượng thiếu, trễ dây chuyền | Kiểm tra ở 4 mốc M1–M4; trễ mốc nào thì áp dụng ngay phần tương ứng của mục 6, không dồn về cuối |
| Sa đà làm đẹp giao diện | Dùng nguyên component Ant Design; chỉnh giao diện chỉ ở S12 |
| Logic T1–T4, xét hoàn thành, tiến độ chương trình sai | Viết test đơn vị trước khi viết code cho 3 phần này |
| Không có người kiểm thử chéo | Viết checklist kiểm thử từ AT-01 → AT-15 ngay S0; tự chạy cuối mỗi sprint; nhờ bạn bè thử ở S12 |
| Mất dữ liệu, mất mã | Push lên GitHub mỗi ngày; sao lưu DB dev hằng tuần |
| Video lớn làm chậm | Giới hạn 500 MB, yêu cầu MP4 H.264; HLS ghi vào hướng phát triển |
| Mất động lực giữa chừng | Mỗi sprint kết thúc bằng một demo chạy được (ghi màn hình), dùng luôn làm minh chứng cho báo cáo |
