# BRAVO LMS — Bối cảnh dự án (bàn giao giữa các phiên làm việc)

> File này được Claude Code tự đọc khi mở thư mục `D:\TrustInMyself`. Giữ tệp này **ngắn** (nạp vào mọi lượt): chi tiết sprint và quyết định đầy đủ ghi ở `docs/nhat-ky-sprint.md`, ở đây mỗi sprint 1 dòng.

## 1. Dự án là gì

- **Đề tài khóa luận:** "Xây dựng ứng dụng web quản lý hoạt động đào tạo nội bộ tại Công ty Cổ phần Phần mềm BRAVO" (BRAVO LMS).
- **Loại hệ thống:** Corporate LMS nội bộ, hỗ trợ **Self-paced** và **Blended learning**.
- **4 tác nhân:** NV (Nhân viên), GV (Giảng viên), QLĐT (Quản lý đào tạo), QTH (Quản trị hệ thống).
- **BFD 6 nhóm:** F01 Quản trị hệ thống, F02 Khóa đào tạo và kho tài liệu, F03 Tổ chức đào tạo, F04 Học tập và đánh giá, F05 Diễn đàn, F06 Báo cáo.
- **5 quy trình (Activity Diagram):** AD01 Xây dựng và xuất bản khóa đào tạo, AD02 Tổ chức và phân công đào tạo, AD03 Đăng ký khóa đào tạo, AD04 Học Self-paced, AD05 Học Blended.
- **Người làm:** một người làm toàn bộ (phân tích, backend, frontend, kiểm thử).
- **Cách gọi:** giao diện và tài liệu dùng "khóa đào tạo", không dùng "khóa học"; mã và tên bảng vẫn là `Course`.
- **Ngôn ngữ làm việc:** tiếng Việt. Tài liệu viết tiếng Việt; tên bảng/cột/code tiếng Anh.

## 2. Bản đồ tệp

| Tệp | Nội dung | Ghi chú |
|---|---|---|
| `tai-lieu-goc/BRAVO-LMS-Scope.md` | Phạm vi ban đầu | Chưa cập nhật theo 27 bảng (còn nhắc Roles, DocumentBookmarks ở phần gợi ý dữ liệu) — cố ý giữ nguyên |
| `tai-lieu-goc/BRAVO-LMS-Dac-Ta-Yeu-Cau.md` | Đặc tả FR/NFR, BR-01→BR-16, AT-01→AT-15, chính sách PL-01→PL-07 (mục 2.4a) | **Bản 1.5**; thay đổi đánh dấu *(cập nhật 1.1)* → *(cập nhật 1.5)* |
| `tai-lieu-goc/BRAVO-LMS-Mo-Ta-5-Quy-Trinh.md` | Mô tả AD01–AD05 | **Bản 1.5** |
| `tai-lieu-goc/*.drawio` | BFD/Use Case (27 bảng), 5 Activity Diagram, 3 State Diagram, Use Case chuẩn UML | Người dùng tự vẽ/sửa trong draw.io |
| `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md` | Nghiệp vụ bị loại (X-01→X-08), đơn giản hóa (S-01→S-13), chính sách cố định (3a), ghi danh dùng chung giữa chương trình (mục 4: P-01→P-04, T1→T4), ràng buộc C-01→C-10 | Tài liệu ưu tiên khi mâu thuẫn về dữ liệu/nghiệp vụ |
| `BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md` | **Đặc tả chi tiết 27 bảng**: cột, kiểu SQL Server, ràng buộc, 4 view báo cáo, đối chiếu BR, danh sách cột đã bỏ | Nguồn chuẩn để viết migration |
| `BRAVO-LMS-CSDL-27-Bang.png/.drawio` | Sơ đồ CSDL đầy đủ cột, tô nền theo 6 vùng nhóm | Sinh bằng script |
| `BRAVO-LMS-CSDL-27-Bang-A4.png/.drawio` | Sơ đồ CSDL khổ dọc A4, chỉ cột khóa, tô màu tiêu đề bảng | Sinh bằng script |
| `erd/gen_erd.py` | Script sinh 2 sơ đồ trên (Python + Pillow, tự định tuyến đường nối) | `python erd/gen_erd.py full` / `python erd/gen_erd.py a4` |
| `BRAVO-LMS-Ke-Hoach-Trien-Khai.md` | Đề xuất công nghệ + kế hoạch 13 sprint cho **một người** | Bản 1.1 |
| `backend/` | ASP.NET Core 8: `BravoLms.Api` (entity, migration, SQL thuần, seed, API) + `BravoLms.Tests` | Hướng dẫn chạy, tài khoản mẫu: `README.md` |
| `frontend/` | React + TS + Vite + Ant Design; menu theo vai trò ở `src/menu.tsx` | `npm run gen:api` sinh kiểu từ Swagger |
| `design.md` | Hệ thống thiết kế giao diện (navy/teal): token, thành phần, mẫu trang | Bắt buộc đọc trước khi sửa giao diện; mã **đã** áp dụng (`src/theme/`, `components/PageHeader`, `FilterBar`…) |
| `docs/dac-ta-dieu-huong.md` | Đặc tả sidebar và màn hình theo 4 vai trò; mục 11: đường dẫn thật, phần chưa làm | Đọc trước khi thêm trang hoặc mục menu |
| `frontend/e2e/` | E2E Playwright AD01–AD05: `npm run e2e` (tự build, API cổng 5090, CSDL `BravoLms27_E2E`) | Kết quả ở `e2e/ket-qua/`, không commit |
| `README.md` | Cách chạy dự án, tài khoản và kịch bản dữ liệu mẫu | |
| `docs/nhat-ky-sprint.md` | Chi tiết từng sprint (API, quy tắc, test, dữ liệu chạy thử) + nhật ký quyết định đầy đủ | Đọc khi làm tiếp phần liên quan |
| `docs/huong-dan-cai-dat.md`, `huong-dan-su-dung.md`, `ket-qua-kiem-thu.md` | Cài đặt/sao lưu/khôi phục; sử dụng 4 vai trò; kết quả AT, bảo mật, tải | Sprint 12 |
| `deploy/` | Script publish, quyền CSDL, sao lưu, khôi phục | `.ps1` phải lưu UTF-8 có BOM |
| `tests/k6/` | Kịch bản tải: k6 và `tai-100-nguoi.mjs` (Node) | Máy chưa cài k6 |
| `.github/workflows/ci.yml` | CI build/test backend + build frontend + E2E | Chạy trên GitHub khi push |
| `_backup-claude-md/` | CLAUDE.md đầy đủ trước khi rút gọn (sau Sprint 7) | Chỉ để tham chiếu |
| `_backup-v1.0/` | Hai tài liệu gốc bản 1.0 | Chỉ để tham chiếu |
| `_backup-29-bang/` | Bản 29 bảng, tài liệu gốc bản 1.1, kế hoạch nhóm 4 người | Chỉ để tham chiếu |

**Quan trọng:** bản chính của các tài liệu gốc giờ nằm trong `tai-lieu-goc/`. Các bản cùng tên trong `C:\Users\PC\Downloads\` là bản sao cũ (đến 12/12/2026 thì giống hệt); từ nay chỉ sửa bản trong `tai-lieu-goc/`. Nếu sửa tên tệp hoặc đường dẫn, cập nhật cả mục "Tài liệu căn cứ" trong các tài liệu.

## 3. Thiết kế CSDL đã chốt (27 bảng, SQL Server)

| Nhóm | Bảng |
|---|---|
| Hệ thống và tổ chức (6) | Departments, Positions, Users, UserRoles, Notifications, AuditLogs |
| Khóa đào tạo và đánh giá (7) | Categories, Courses, CourseVersions, Modules, LearningActivities, Questions, InstructorAssignments |
| Kho tài liệu (3) | Documents, DocumentVersions, DocumentAccess |
| Tổ chức đào tạo (6) | LearningPaths, LearningPathCourses, TrainingAssignments, Classes, ClassSessions, Enrollments |
| Học tập (4) | ActivityProgress, QuizAttempts, AssignmentSubmissions, Attendances |
| Diễn đàn (1) | ForumPosts |

**Các quy tắc thiết kế cốt lõi (đừng phá):**

- Phân cấp: Course → CourseVersion → Module → LearningActivity. Phiên bản đã xuất bản không được sửa; mỗi khóa tối đa 1 phiên bản `PUBLISHED`.
- Self-paced ghi danh thẳng vào phiên bản, không có lớp; Blended bắt buộc qua `Classes` đúng phiên bản (BR-02, khóa ngoại kép).
- **Ghi danh thuộc về nhân viên + khóa đào tạo, không thuộc chương trình.** Tối đa 1 ghi danh đang hiệu lực mỗi (UserId, CourseId) — unique index có lọc (BR-15). Tiến độ chương trình tính theo nhân viên + khóa với `AcceptPriorResult` (BR-16). `Enrollments.TrainingAssignmentId` chỉ là nguồn tạo.
- Khi giao học: xét T1 (chưa có → tạo mới), T2 (đang học → dùng chung), T3 (đã đạt → công nhận), T4 (trượt/hủy → tạo mới).
- `TrainingAssignments` Mode `ASSIGN` = mỗi nhân viên một dòng (chốt danh sách lúc giao, chung `BatchId`); Mode `OPEN` = nhóm đối tượng được tự đăng ký.
- Sức chứa lớp: `UPDATE Classes SET EnrolledCount += 1 WHERE EnrolledCount < Capacity` trong transaction.
- Khóa ngoại kép qua `CourseVersionId`/`ClassId` để CSDL tự chặn dữ liệu sai phiên bản/lớp (BR-07, BR-08).
- Vai trò là mã cố định `RoleCode` (`EMP`, `INS`, `TM`, `ADM`), không có bảng Roles.
- Lịch sử thao tác (người duyệt, người ẩn bài, lý do hủy lớp, lý do rút học…) ghi vào **AuditLogs**, không lưu thành cột.
- Giá trị suy ra được (tỷ lệ xem, nộp muộn, đạt/không, hạn quiz) tính khi cần, không lưu. Ngoại lệ có chủ ý: `Enrollments.ProgressPercent`, `Classes.EnrolledCount`.
- Chính sách cố định thay cấu hình: PL-01 lấy điểm cao nhất; PL-02 đáp án hiện khi đạt/hết lượt; PL-03 luôn xáo câu; PL-04 thang 0–100; PL-05 mọi câu cùng trọng số; PL-06 loại tệp theo cấu hình chung; PL-07 thành viên được đăng bài + 1 tệp khi diễn đàn mở.
- Thời gian lưu UTC, hiển thị Asia/Ho_Chi_Minh. Trạng thái `CLOSED` = kết thúc chưa đạt: QLĐT chốt, hoặc hệ thống tự kết thúc khóa Self-paced khi hết lượt kiểm tra (`FinalizedBy` NULL); "quá hạn" là cờ tính toán.

## 4. Công nghệ đã chọn

SQL Server 2022 · ASP.NET Core 8 + EF Core 8 (modular monolith, 2 project `Api` + `Tests`) · cookie auth + antiforgery · `BackgroundService` · Serilog · ClosedXML · React 18 + TypeScript + Vite + Ant Design 5 + TanStack Query + client sinh từ Swagger · xUnit, Playwright, k6. Chi tiết và lý do: `BRAVO-LMS-Ke-Hoach-Trien-Khai.md`.

## 5. Trạng thái (cập nhật 12/12/2026, đủ 13 sprint + E2E)

Phân tích, CSDL 27 bảng, kế hoạch 13 sprint: xong. Chi tiết mỗi sprint: `docs/nhat-ky-sprint.md` mục 1.

| Sprint | Nội dung | Test |
|---|---|---|
| 0 | Khung API (cookie auth, antiforgery, ProblemDetails, AuditLogs), migration 27 bảng + FK kép + view, FE đăng nhập/menu | 11 |
| 1 | F01 quản trị: tài khoản, vai trò, phòng ban/chức danh, nhật ký, hồ sơ | 28 |
| 2 | Soạn khóa đào tạo: danh mục, khóa, phiên bản, chương, hoạt động, tải tệp | 38 |
| 3 | Câu hỏi, gửi duyệt/trả về/xuất bản, thông báo → **AD01** | 60 |
| 4 | Kho tài liệu: phạm vi xem, phiên bản, duyệt, tìm kiếm | 79 |
| 5 | Chương trình đào tạo, lớp Blended, buổi học | 97 |
| 6 | Giao học T1–T4, mở đăng ký, ghi danh → **AD02** | 113 |
| 7 | Khám phá, tự đăng ký, Khóa đào tạo của tôi, Nhiệm vụ, trang học (video chặn tua, tiếp tục, xác nhận đọc) → **AD03** | 130 |
| 8 | Làm quiz (xáo đề, tự lưu, đồng hồ máy chủ, chống nộp trùng, hết giờ), nộp/chấm bài tập theo phạm vi GV, xét hoàn thành + thông báo → **AD04** | 149 |
| 9 | Điểm danh (BR-08) → hoàn thành buổi học, ma trận theo dõi lớp, chốt kết quả lớp (CLOSED/FAILED), lịch tháng NV/GV/QLĐT, tiến độ chương trình cho QLĐT, nhắc hạn/nhắc buổi → **AD05** (đủ 5 quy trình) | 163 |
| 10 | Diễn đàn chung khóa + riêng lớp: chủ đề/phản hồi + 1 tệp, sửa bài mình, chọn câu trả lời, ghim/ẩn (AuditLogs), chỉ đọc/tắt, người đã rời chỉ xem, thông báo phản hồi, AT-12 | 183 |
| 11 | Báo cáo đọc 4 view: dashboard KPI-01→06 (có tử/mẫu số), triển khai, kết quả (+ chi tiết khóa), phòng ban/chương trình, lớp (GV chỉ lớp mình), hồ sơ đào tạo `/my/profile`; xuất XLSX theo bộ lọc (ClosedXML, ghi AuditLogs); test so bộ dữ liệu kỳ vọng (AT-13) | 208 |
| 12 | Kiểm tra chữ ký tệp, CSP + header, quét phân quyền mọi endpoint; `deploy/` (publish, quyền CSDL tối thiểu, sao lưu, khôi phục — đã thử thật); tài liệu cài đặt, sử dụng, kết quả AT-01→15; tải 100 người p95 366 ms (dữ liệu nhỏ) | 233 |
| + | E2E Playwright 5 quy trình AD01–AD05; sửa 5 lỗi tìm thấy (ghi tiến độ song song, nhịp video, danh sách GV cắt ở 50, ô nhiều lựa chọn, nhãn danh mục) | 235 + 5 E2E |
| + | Áp dụng `design.md` cho toàn bộ giao diện: token navy/teal, khung, thành phần chung, trang chủ theo vai trò, lịch, báo cáo; không đổi API, nghiệp vụ | 5 E2E |
| + | Điều hướng theo vai trò đang dùng (`X-Active-Role`), sidebar riêng 4 vai trò; màn Kiểm duyệt, Quản lý ghi danh, Hồ sơ đào tạo, Chương trình của tôi; trang học 6 tab; GV theo dõi khóa Self-paced | 239 + 6 E2E |
| + | Nâng cấp giao diện đợt 1: thanh trên trắng + ô tìm nhanh, Tổng quan NV/GV có khối việc kế tiếp và lịch (bỏ mục menu lịch), thẻ khóa có bìa | 239 + 6 E2E |
| + | Nâng cấp 11 màn QLĐT (TM-01→11): bộ lọc trên đường dẫn, hàng việc cần xử lý, báo cáo xuất Excel/PDF theo mã BC-DT01→05, HS-DT01; nhãn "Tự học trực tuyến"/"Học kết hợp" | 243 + 7 E2E |
| + | Giao diện có điểm nhấn đợt 1: trang học chế độ tập trung, tổng quan QLĐT/GV/QTH, bìa khóa đào tạo có họa tiết, lệnh `seed-demo` | 243 + 7 E2E |
| + | Nối liền 5 quy trình: hết lượt kiểm tra thì chốt điểm cao nhất (Self-paced tự kết thúc chưa đạt), khóa tiên quyết trong chương trình chặn thật, báo khi mở đăng ký, lớp quá ngày vào việc cần xử lý, thông báo chấm bài dẫn đúng trang; hướng dẫn `docs/huong-dan-5-quy-trinh.md` | 248 + 7 E2E |
| + | Giao diện đợt 2: tổng quan QLĐT lưới 7/5 (lịch trái, việc cần xử lý mở/gập có nút Hoàn thành bên phải), bóng thẻ, đăng nhập, hình trạng thái rỗng, bảng thành thẻ trên điện thoại | 248 + 7 E2E |
| + | Giao học: bảng chọn học viên lọc đồng thời phòng ban và chức danh, lọc nhân viên mới (`Users.HireDate`) và người chưa có nội dung, thêm bớt từng người kể cả ở bước xem trước | 250 + 7 E2E |
| + | Điểm danh 3 trạng thái (vắng có phép kèm lý do), QLĐT "Đăng ngay" khóa và tài liệu, nhãn "Phù hợp với", đổi "khóa học" thành "khóa đào tạo" | 250 + 7 E2E |
| + | Giao diện thêm màu: menu navy, bìa khóa đào tạo nền đậm theo danh mục, ô chỉ số, lịch và biểu đồ tô theo ý nghĩa (bảng màu: `design.md` 3.5) | 250 + 7 E2E |
| + | Đổi menu navy sang teal đậm, nền trang ngả teal, khối nổi nền trắng; màn Chương trình đào tạo của NV vẽ thành chặng đường uốn lượn | 250 + 7 E2E |

- [ ] **Tiếp theo (ngoài kế hoạch 13 sprint):** cài thật trên IIS, video thật cho dữ liệu demo (`seed/kho-nghiep-vu.mp4`, `seed/sql-truy-van.mp4` chưa có tệp).
- **Còn treo từ các sprint trước:** đo NFR-P02 với 10.000 dòng (test tự động chỉ dùng mẫu nhỏ theo yêu cầu); xuất CSV; E2E cho thao tác diễn đàn/quản trị; lịch dạng tuần (có tháng + danh sách); nhắc hạn chương trình; chốt kết quả theo đợt Self-paced; chuyển học viên sang lớp khác; nhân viên tự rút học; bài tập không cho nộp lại bị chấm chưa đạt trong khóa Self-paced chưa tự kết thúc; nhánh `FREETEXT` chưa kiểm (máy không có FTS); kịch bản k6 `dang-ky-lop.js` chưa chạy (tải 100 người đã chạy bằng Node); chưa có wireframe.

**Môi trường máy hiện tại:** SQL Server 2022 **Express** `.\SQLEXPRESS` (Windows auth), **không có Full-Text Search**, không có Docker. CSDL phát triển `BravoLms27_Dev`, kiểm thử `BravoLms27_Test`, E2E `BravoLms27_E2E`. **Không đụng** các CSDL cũ trên máy (`BravoLMS`, `BravoLms_Cu`, `BravoLearningDemo`, `BravoLMS_Test_*` — của dự án trước, khác thiết kế). API cổng 5080, Vite 5173.

**Lưu ý kỹ thuật:**
- API đứng 10–20 giây, SQL báo chờ `RESOURCE_SEMAPHORE`: do Windows thiếu RAM nên SQL Server tự co lại, không phải lỗi mã. Đóng bớt ứng dụng rồi chạy lại; E2E chạy tuần tự (`workers: 1`) vì lý do này nhưng vẫn có thể trượt quá hạn.
- Dữ liệu trình diễn: lệnh `seed-demo` (chỉ thêm, chạy lại không nhân đôi), tách khỏi `DevSeeder` vì bộ test dựa vào dữ liệu nền; thêm khóa mẫu thì sửa `Data/Seed/demo/noi-dung.json`.
- Bảng mới dùng `components/DataTable` (tự thành thẻ dưới 768px), trạng thái rỗng dùng `components/EmptyState`; không dùng thẳng `Table`, `Empty` của Ant Design.
- Tệp PDF in từ trình duyệt (`pages/reports/printReport.tsx` + `print.css`); tập dữ liệu dùng chung với Excel ở `ReportExports`.
- Giao diện xét quyền theo **vai trò đang dùng** (`useActiveRole`), không theo `me.roles`; API nhận header `X-Active-Role` (chỉ thu hẹp quyền). Trang mới khai ở `App.tsx` (`PAGES`) và `menu.tsx`.
- Tham số `[FromQuery]` kiểu lớp **không được đặt tên `q`** (hay trùng tên khóa trong query string): ASP.NET coi đó là tiền tố và bỏ qua mọi bộ lọc. Quy ước đặt tên `f`.
- Sắp xếp (`OrderBy`) phải đặt **trước** khi `Select` sang record DTO, nếu không EF không dịch được.
- Bản API cũ ở cổng 5080 (chạy code trước S4) đã dừng từ 12/12/2026 → build/test bình thường. Nếu có tiến trình khóa `bin/` thì build/test bằng `--artifacts-path <thư mục tạm>` và chạy thử ở cổng khác (cấu hình `api-build-tam`, `web-api-5081` trong `.claude/launch.json`, Vite đọc biến `API_TARGET`).
- Mọi `DateTime` đọc từ CSDL mang `Kind = Utc` (bộ chuyển đổi trong `ConfigureConventions`) để JSON có `Z`; FE đọc giờ bằng `dayjs.utc`.
- Thao tác mới ghi tiến độ/ghi danh của người học: mở giao dịch và gọi `LearningService.LockAsync` (theo lớp: `LockClassAsync`) **trước khi đọc**, nếu không các yêu cầu song song sẽ báo 409.
- Endpoint công khai mới phải khai trong `SecurityTests.Anonymous`; tệp tải lên trong test phải có chữ ký đúng (dùng `TestFiles`).
- Cấu hình chạy thử trong `.claude/launch.json`: `api` (cổng 5080) và `web` (Vite 5173).
- thời điểm so với phiên đăng nhập (`PasswordChangedAt`) phải lưu bằng `Clock.UtcNowSeconds()` — cột `datetime2(0)` làm tròn lên giây sau, có thể tự đăng xuất người vừa đổi mật khẩu.

**Việc nhỏ còn treo:**
- Vùng "Diễn đàn" trên sơ đồ đầy đủ còn trống nhiều (chỉ 1 bảng).
- Các tệp `.drawio` do script sinh chưa được mở thử trong ứng dụng draw.io (chỉ kiểm tra XML hợp lệ).
- 7 điểm nghiệp vụ còn mở (mục 8 đặc tả yêu cầu) đang dùng giả định mặc định ở mục 3.1 kế hoạch triển khai.

## 6. Quyết định chính (đầy đủ: `docs/nhat-ky-sprint.md` mục 2)

- 27 bảng, ghi danh dùng chung giữa chương trình (BR-15, BR-16, T1–T4); vai trò là mã cố định; lịch sử thao tác ở AuditLogs; chính sách cố định PL-01→07.
- Không có API xóa dữ liệu nghiệp vụ (khóa/ngừng dùng để giữ lịch sử). Lý do hủy/rút/trả về luôn ghi AuditLogs.
- Phòng ban làm đối tượng giao/mở đăng ký luôn gồm phòng ban con; phạm vi tài liệu RESTRICTED thì **không** gồm con.
- Người học = tài khoản hoạt động có vai trò EMP. Ghi danh `SELF` có `TrainingAssignmentId` NULL.
- Thêm quyết định mới vào `docs/nhat-ky-sprint.md`; chỉ ghi ở đây nếu là quy tắc dùng chung cho mọi sprint sau.

## 7. Cách làm việc mong muốn

- Trả lời và viết tài liệu bằng tiếng Việt, rõ ràng, dạng bảng khi so sánh.
- Khi đổi thiết kế CSDL: cập nhật **đồng bộ** đặc tả CSDL, tài liệu thống nhất nghiệp vụ, tài liệu gốc (đánh dấu *(cập nhật x.y)*), `erd/gen_erd.py`, rồi xuất lại cả 2 sơ đồ.
- Trước khi ghi đè tài liệu lớn, sao lưu bản cũ vào thư mục `_backup-...`.
- Các con số tải, SLA, chính sách mặc định trong tài liệu là **đề xuất**, không phải quy định đã được BRAVO xác nhận; giữ câu lưu ý đó.
- **Chạy xong một sprint thì tự commit** lên nhánh hiện tại (người dùng đồng ý ngày 12/12/2026): build + toàn bộ test đạt, cập nhật CLAUDE.md và `docs/nhat-ky-sprint.md`, không đưa `.claude/` vào commit. **Không thêm dòng `Co-Authored-By` hay ghi công công cụ vào commit/PR**: tác giả chỉ là người dùng. Remote `origin` = https://github.com/Ndatba/neu_Bravo_LMS.git, chỉ push khi người dùng yêu cầu.
- Chạy thử trên trình duyệt chỉ cho phần giao diện mới/khó; phần nghiệp vụ dựa vào test tích hợp. Mỗi sprint nên mở phiên mới.
