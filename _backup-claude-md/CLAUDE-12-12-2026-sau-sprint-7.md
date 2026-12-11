# BRAVO LMS — Bối cảnh dự án (bàn giao giữa các phiên làm việc)

> File này được Claude Code tự đọc khi mở thư mục `D:\TrustInMyself`. Cập nhật mục "Trạng thái" và "Nhật ký quyết định" mỗi khi chốt điều gì mới.

## 1. Dự án là gì

- **Đề tài khóa luận:** "Xây dựng ứng dụng web quản lý hoạt động đào tạo nội bộ tại Công ty Cổ phần Phần mềm BRAVO" (BRAVO LMS).
- **Loại hệ thống:** Corporate LMS nội bộ, hỗ trợ **Self-paced** và **Blended learning**.
- **4 tác nhân:** NV (Nhân viên), GV (Giảng viên), QLĐT (Quản lý đào tạo), QTH (Quản trị hệ thống).
- **BFD 6 nhóm:** F01 Quản trị hệ thống, F02 Khóa học và kho tài liệu, F03 Tổ chức đào tạo, F04 Học tập và đánh giá, F05 Diễn đàn, F06 Báo cáo.
- **5 quy trình (Activity Diagram):** AD01 Xây dựng và xuất bản khóa học, AD02 Tổ chức và phân công đào tạo, AD03 Đăng ký khóa học, AD04 Học Self-paced, AD05 Học Blended.
- **Người làm:** một người làm toàn bộ (phân tích, backend, frontend, kiểm thử).
- **Ngôn ngữ làm việc:** tiếng Việt. Tài liệu viết tiếng Việt; tên bảng/cột/code tiếng Anh.

## 2. Bản đồ tệp

| Tệp | Nội dung | Ghi chú |
|---|---|---|
| `tai-lieu-goc/BRAVO-LMS-Scope.md` | Phạm vi ban đầu | Chưa cập nhật theo 27 bảng (còn nhắc Roles, DocumentBookmarks ở phần gợi ý dữ liệu) — cố ý giữ nguyên |
| `tai-lieu-goc/BRAVO-LMS-Dac-Ta-Yeu-Cau.md` | Đặc tả FR/NFR, BR-01→BR-16, AT-01→AT-15, chính sách PL-01→PL-07 (mục 2.4a) | **Bản 1.2**; thay đổi đánh dấu *(cập nhật 1.1)*, *(cập nhật 1.2)* |
| `tai-lieu-goc/BRAVO-LMS-Mo-Ta-5-Quy-Trinh.md` | Mô tả AD01–AD05 | **Bản 1.2** |
| `tai-lieu-goc/*.drawio` | BFD/Use Case (27 bảng), 5 Activity Diagram, 3 State Diagram, Use Case chuẩn UML | Người dùng tự vẽ/sửa trong draw.io |
| `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md` | Nghiệp vụ bị loại (X-01→X-08), đơn giản hóa (S-01→S-13), chính sách cố định (3a), ghi danh dùng chung giữa chương trình (mục 4: P-01→P-04, T1→T4), ràng buộc C-01→C-10 | Tài liệu ưu tiên khi mâu thuẫn về dữ liệu/nghiệp vụ |
| `BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md` | **Đặc tả chi tiết 27 bảng**: cột, kiểu SQL Server, ràng buộc, 4 view báo cáo, đối chiếu BR, danh sách cột đã bỏ | Nguồn chuẩn để viết migration |
| `BRAVO-LMS-CSDL-27-Bang.png/.drawio` | Sơ đồ CSDL đầy đủ cột, tô nền theo 6 vùng nhóm | Sinh bằng script |
| `BRAVO-LMS-CSDL-27-Bang-A4.png/.drawio` | Sơ đồ CSDL khổ dọc A4, chỉ cột khóa, tô màu tiêu đề bảng | Sinh bằng script |
| `erd/gen_erd.py` | Script sinh 2 sơ đồ trên (Python + Pillow, tự định tuyến đường nối) | `python erd/gen_erd.py full` / `python erd/gen_erd.py a4` |
| `BRAVO-LMS-Ke-Hoach-Trien-Khai.md` | Đề xuất công nghệ + kế hoạch 13 sprint cho **một người** | Bản 1.1 |
| `backend/` | ASP.NET Core 8: `BravoLms.Api` (entity, migration, SQL thuần, seed, API) + `BravoLms.Tests` | Hướng dẫn chạy, tài khoản mẫu: `README.md` |
| `frontend/` | React + TS + Vite + Ant Design; menu theo vai trò ở `src/menu.tsx` | `npm run gen:api` sinh kiểu từ Swagger |
| `README.md` | Cách chạy dự án, tài khoản và kịch bản dữ liệu mẫu | |
| `.github/workflows/ci.yml` | CI build/test backend + build frontend | Chưa có remote GitHub |
| `_backup-v1.0/` | Hai tài liệu gốc bản 1.0 | Chỉ để tham chiếu |
| `_backup-29-bang/` | Bản 29 bảng, tài liệu gốc bản 1.1, kế hoạch nhóm 4 người | Chỉ để tham chiếu |

**Quan trọng:** bản chính của các tài liệu gốc giờ nằm trong `tai-lieu-goc/`. Các bản cùng tên trong `C:\Users\PC\Downloads\` là bản sao cũ (đến 12/12/2026 thì giống hệt); từ nay chỉ sửa bản trong `tai-lieu-goc/`. Nếu sửa tên tệp hoặc đường dẫn, cập nhật cả mục "Tài liệu căn cứ" trong các tài liệu.

## 3. Thiết kế CSDL đã chốt (27 bảng, SQL Server)

| Nhóm | Bảng |
|---|---|
| Hệ thống và tổ chức (6) | Departments, Positions, Users, UserRoles, Notifications, AuditLogs |
| Khóa học và đánh giá (7) | Categories, Courses, CourseVersions, Modules, LearningActivities, Questions, InstructorAssignments |
| Kho tài liệu (3) | Documents, DocumentVersions, DocumentAccess |
| Tổ chức đào tạo (6) | LearningPaths, LearningPathCourses, TrainingAssignments, Classes, ClassSessions, Enrollments |
| Học tập (4) | ActivityProgress, QuizAttempts, AssignmentSubmissions, Attendances |
| Diễn đàn (1) | ForumPosts |

**Các quy tắc thiết kế cốt lõi (đừng phá):**

- Phân cấp: Course → CourseVersion → Module → LearningActivity. Phiên bản đã xuất bản không được sửa; mỗi khóa tối đa 1 phiên bản `PUBLISHED`.
- Self-paced ghi danh thẳng vào phiên bản, không có lớp; Blended bắt buộc qua `Classes` đúng phiên bản (BR-02, khóa ngoại kép).
- **Ghi danh thuộc về nhân viên + khóa học, không thuộc chương trình.** Tối đa 1 ghi danh đang hiệu lực mỗi (UserId, CourseId) — unique index có lọc (BR-15). Tiến độ chương trình tính theo nhân viên + khóa với `AcceptPriorResult` (BR-16). `Enrollments.TrainingAssignmentId` chỉ là nguồn tạo.
- Khi giao học: xét T1 (chưa có → tạo mới), T2 (đang học → dùng chung), T3 (đã đạt → công nhận), T4 (trượt/hủy → tạo mới).
- `TrainingAssignments` Mode `ASSIGN` = mỗi nhân viên một dòng (chốt danh sách lúc giao, chung `BatchId`); Mode `OPEN` = nhóm đối tượng được tự đăng ký.
- Sức chứa lớp: `UPDATE Classes SET EnrolledCount += 1 WHERE EnrolledCount < Capacity` trong transaction.
- Khóa ngoại kép qua `CourseVersionId`/`ClassId` để CSDL tự chặn dữ liệu sai phiên bản/lớp (BR-07, BR-08).
- Vai trò là mã cố định `RoleCode` (`EMP`, `INS`, `TM`, `ADM`), không có bảng Roles.
- Lịch sử thao tác (người duyệt, người ẩn bài, lý do hủy lớp, lý do rút học…) ghi vào **AuditLogs**, không lưu thành cột.
- Giá trị suy ra được (tỷ lệ xem, nộp muộn, đạt/không, hạn quiz) tính khi cần, không lưu. Ngoại lệ có chủ ý: `Enrollments.ProgressPercent`, `Classes.EnrolledCount`.
- Chính sách cố định thay cấu hình: PL-01 lấy điểm cao nhất; PL-02 đáp án hiện khi đạt/hết lượt; PL-03 luôn xáo câu; PL-04 thang 0–100; PL-05 mọi câu cùng trọng số; PL-06 loại tệp theo cấu hình chung; PL-07 thành viên được đăng bài + 1 tệp khi diễn đàn mở.
- Thời gian lưu UTC, hiển thị Asia/Ho_Chi_Minh. Trạng thái `CLOSED` = QLĐT chốt chưa đạt; "quá hạn" là cờ tính toán.

## 4. Công nghệ đã chọn

SQL Server 2022 · ASP.NET Core 8 + EF Core 8 (modular monolith, 2 project `Api` + `Tests`) · cookie auth + antiforgery · `BackgroundService` · Serilog · ClosedXML · React 18 + TypeScript + Vite + Ant Design 5 + TanStack Query + client sinh từ Swagger · xUnit, Playwright, k6. Chi tiết và lý do: `BRAVO-LMS-Ke-Hoach-Trien-Khai.md`.

## 5. Trạng thái (cập nhật 12/12/2026, sau Sprint 7)

- [x] Phân tích yêu cầu, 5 quy trình, tài liệu gốc bản 1.2
- [x] Thiết kế CSDL 27 bảng + đặc tả chi tiết + sơ đồ (PNG, draw.io)
- [x] Kế hoạch triển khai một người, 13 sprint / 26 tuần (có phương án MVP tối thiểu ~17 tuần)
- [x] **Sprint 0** — backend + frontend chạy được:
  - CSDL: 27 bảng, 56 CHECK, 9 unique có lọc (migration `InitialSchema`); 16 khóa ngoại kép `FK2_*`, 4 view, full-text có điều kiện (migration `DbObjects`, SQL trong `Data/Sql/`).
  - Khung API: cookie auth (thu hồi phiên khi khóa/đổi mật khẩu), antiforgery header `X-XSRF-TOKEN`, rate limit đăng nhập, khóa sau 5 lần sai, ProblemDetails, Serilog, Swagger, phân trang, AuditLogs; API `auth/csrf|login|logout|me`, `health`.
  - Dữ liệu mẫu nhỏ (7 tài khoản, 3 khóa, 1 chương trình, 1 lớp) — xem README.
  - 11 test tích hợp CSDL (BR-02/07/08/15/16, C-03, sức chứa, 1 phiên bản xuất bản) — đều đạt.
  - Frontend: đăng nhập, layout, menu theo vai trò, chặn trang theo vai trò (403), trang chờ ghi sprint dự kiến.
- [x] **Sprint 1** — F01 quản trị (FR01-01→04, 06→08, 10):
  - API `account/profile|change-password`; `admin/users` (lọc, phân trang, tạo, sửa, vai trò, khóa/mở khóa, đặt lại mật khẩu); `org/departments|positions` (đọc: mọi người, ghi: QTH; cây phòng ban, chặn vòng lặp, không xóa — chỉ ngừng dùng); `admin/audit-logs` (+ `facets`).
  - Thu hồi phiên: khóa tài khoản, đổi/đặt lại mật khẩu, **đổi vai trò** (OnValidatePrincipal so vai trò trong cookie với CSDL).
  - Ràng buộc: không tự khóa/tự bỏ vai trò QTH, luôn còn ≥ 1 QTH hoạt động; mật khẩu ≥ 8 ký tự, có chữ và số, không chứa tên đăng nhập.
  - `ScopeService` (khung kiểm tra phạm vi GV khóa/lớp, dùng từ S2). `LoginGuard`, `PasswordPolicy`, `Clock` ở `Domain/AccountRules.cs`.
  - FE: trang Tài khoản và vai trò, Phòng ban/chức danh, Nhật ký, Hồ sơ cá nhân + đổi mật khẩu; lỗi thao tác hiện thông báo chung, 401 tự về trang đăng nhập.
  - Test: 28 (11 CSDL + 7 đơn vị + 10 API qua `WebApplicationFactory`) — đều đạt.
- [x] **Sprint 2** — soạn khóa học (FR02-01→06):
  - API `categories` (cây, đọc mọi người, ghi QLĐT); `courses` (QLĐT thấy hết, GV chỉ khóa được phân công; tạo khóa → v1 Nháp; hình thức chỉ đổi khi chưa từng xuất bản; `instructors` đặt lại danh sách GV + 1 người chính + thông báo); nội dung: `course-versions/{vid}/outline|modules|files`, `modules/{id}`, `activities/{id}` (+ `move?direction=up|down`), `activities/{id}/content` (phát tệp có Range, quyền: QLĐT, GV phụ trách, người có ghi danh đúng phiên bản).
  - Quy tắc: chỉ bản **Nháp** sửa được (409 `VERSION_LOCKED`); Self-paced không có SESSION; tiên quyết cùng phiên bản, không vòng lặp; xóa hoạt động thì gỡ tiên quyết trỏ tới nó; VIDEO/DOCUMENT cần đúng một học liệu (tệp tải lên **trước**, rồi mới tạo hoạt động — CHECK C-03 không cho hoạt động thiếu học liệu).
  - `FileStorage` (`Common/FileStorage.cs`): thư mục `storage/` ngoài wwwroot, tên tệp GUID, kiểm tra đuôi theo `Storage:AllowedExtensions` + theo loại (video chỉ .mp4). Tệp không bị xóa khi xóa hoạt động (phiên bản sau có thể dùng chung đường dẫn).
  - FE: Danh mục khóa học, Danh sách khóa (QLĐT/GV), Chi tiết khóa (thông tin, phân công GV, phiên bản), **Trình soạn** (cây chương–hoạt động trái, form phải; tải tệp có thanh tiến độ; đọc thời lượng video trên trình duyệt; chọn tài liệu kho).
  - Test: 28 → **38** (thêm soạn khóa, phạm vi GV, bản xuất bản chỉ đọc, tiên quyết, tải tệp, CHECK theo loại hoạt động).
- [x] **Sprint 3** — câu hỏi, kiểm duyệt, xuất bản (FR02-07→10, FR04-08/09, FR01-05) → trọn **AD01**:
  - `Domain/ContentRules.cs`: `QuestionRules` (SINGLE/TRUE_FALSE đúng 1 đáp án, MULTIPLE ≥ 1, 2–8 phương án, không trùng; chuẩn hóa khóa A, B, C) và `SubmitRules` (bộ kiểm tra gửi duyệt: có GV, thời lượng, chương không rỗng, ≥ 1 hoạt động bắt buộc, Self-paced không buổi học, Blended có buổi học + tự học, quiz có câu hỏi hợp lệ, video có thời lượng…). Hàm thuần, có test đơn vị.
  - API `activities/{id}/questions` (+ `copy`), `questions/{id}` (+ `move`), `quiz-sources`; `course-versions/{vid}/check|submit|return|publish`; `courses/{id}/versions` (sao chép sâu, ánh xạ lại tiên quyết), `courses/{id}/archive|restore|history`; `reviews/pending`; `notifications` (+ `unread-count`, `{id}/read`, `read-all`, trả `Link` để mở trang).
  - Gửi duyệt lỗi → **422** `CONTENT_INVALID` kèm `issues[]` (ProblemDetails mở rộng qua `BusinessException.Issues`). Gửi lại thì xóa `ReviewNote` cũ (vẫn còn trong lịch sử). Xuất bản: bản xuất bản cũ → `ARCHIVED` trong cùng giao dịch. Mỗi khóa chỉ một bản Nháp/Chờ duyệt. Khóa ngừng công bố chặn gửi duyệt/xuất bản/tạo bản mới.
  - `Notifier` (`Common/Notifier.cs`): thêm thông báo vào DbContext, lưu cùng thao tác, bỏ qua người tự thực hiện. Loại `ASSIGNMENT`, `REVIEW`, `PUBLISH`.
  - `VersionAccess` (`Features/Courses/VersionAccess.cs`): nạp phiên bản + phạm vi + khóa sửa, dùng chung cho nội dung, câu hỏi, quy trình.
  - FE: soạn câu hỏi trong form quiz (modal, sao chép từ quiz khác), thanh Kiểm tra/Gửi duyệt/Trả về/Xuất bản trên trình soạn (bấm lỗi → mở đúng hoạt động), khung "Phiên bản chờ duyệt" ở danh sách khóa (QLĐT), tạo phiên bản mới, ngừng công bố/khôi phục, lịch sử kiểm duyệt, chuông thông báo (gọi lại 60 giây) + trang Thông báo.
  - Test: 38 → **60** (13 đơn vị quy tắc nội dung + 4 tích hợp: trọn AD01, câu hỏi/sao chép/phạm vi, thông báo, ngừng công bố).
- [x] **Sprint 4** — kho tài liệu (FR02-11→16):
  - `Domain/DocumentRules.cs` (hàm thuần): kiểm tra phạm vi (`RESTRICTED` cần ≥ 1 phòng ban/vai trò), `CanManage` (QLĐT hoặc GV người đăng = `Documents.CreatedBy`), `CanView` (người quản lý luôn xem; người khác chỉ khi `PUBLISHED` và `ALL` hoặc đúng phòng ban **hoặc** có vai trò trong danh sách — không tự gồm phòng ban con), chuyển trạng thái duyệt, tách từ khóa tìm kiếm, chuẩn hóa từ khóa.
  - `Features/Documents/DocumentPolicy.cs`: `Visible`/`Managed` lọc bằng truy vấn EF (dùng chung cho kho, chi tiết, tải tệp, hộp chọn tài liệu trong trình soạn). `DocumentSearch`: dùng `FREETEXT` nếu CSDL có chỉ mục full-text, nếu không thì `LIKE` không phân biệt dấu (`COLLATE Latin1_General_100_CI_AI`), mọi từ phải khớp tiêu đề/từ khóa/mô tả.
  - API `documents` (kho — chỉ tài liệu được xem), `documents/manage` (QLĐT tất cả + lọc chờ duyệt, GV tài liệu mình đăng), `{id}`, `{id}/file` (Range, kiểm tra quyền mọi lần → AT-12; người xem chỉ tải bản hiện hành), tạo (multipart), sửa thông tin, `{id}/access`, `{id}/versions`, `submit|return|approve|unpublish|republish`, `{id}/history`. Thông báo loại `DOCUMENT` → `/documents/{id}`.
  - Phiên bản: tối đa 1 bản đang mở (Nháp/Chờ duyệt/Yêu cầu sửa); tải tệp khi đang có bản Nháp/Yêu cầu sửa thì **thay tệp của bản đó** (giữ số bản); đang Chờ duyệt thì chặn. Duyệt → bản hiện hành mới; hoạt động khóa học đã gắn bản cũ giữ nguyên (BR-10, AT-11); tài liệu ngừng công bố vẫn mở được trong khóa (BR-11).
  - Trình soạn khóa học: hộp chọn tài liệu kho chỉ liệt kê bản đã duyệt của tài liệu đang công bố mà người soạn được xem; lưu hoạt động chỉ kiểm tra lại khi đổi `DocumentVersionId`.
  - Dữ liệu mẫu: `Data/Seed/SeedFiles.cs` sinh tệp PDF 1 trang cho tài liệu mẫu nếu thiếu.
  - FE: Kho tài liệu (`/documents`: tìm, lọc danh mục), Chi tiết (`/documents/:id`: xem trước PDF, tải về, thanh thao tác theo trạng thái, tab Phiên bản/Phạm vi/Lịch sử), Tài liệu của tôi (`/teach/documents`) và Tài liệu và duyệt (`/manage/documents`, lọc Chờ duyệt), Danh mục tài liệu (`/manage/document-categories`). Menu: mục có `roles` riêng được xét riêng (`visibleMenu` trong `menu.tsx`); mục đang chọn theo tiền tố dài nhất.
  - Test: 60 → **79** (14 đơn vị quy tắc tài liệu + 5 tích hợp: trọn demo S4 kể cả AT-12, phiên bản/trả về/thay tệp/AT-11, quyền quản lý, ngừng/công bố lại, tìm không dấu + danh mục con). Đã chạy thử trên trình duyệt: GV đăng → gửi duyệt → QLĐT duyệt → NV phòng khác không thấy, tải trực tiếp bị 403.
  - **Chưa kiểm:** nhánh `FREETEXT` (máy không có Full-Text Search) — chỉ nhánh `LIKE` đã chạy.
- [x] **Sprint 5** — chương trình và lớp (FR03-01, 03, 04, 11):
  - `Domain/TrainingRules.cs` (hàm thuần): `PathRules` (mã không dấu `^[A-Z0-9][A-Z0-9._-]{0,29}$`; danh sách khóa không trùng, khóa tiên quyết phải thuộc chương trình và **đứng trước** — nên không thể có vòng lặp; điều kiện áp dụng: có khóa, ≥ 1 khóa bắt buộc, mọi khóa đang công bố và có bản xuất bản), `ClassRules` (ngày so theo giờ VN +7; buổi trong khoảng ngày lớp, cùng một ngày; trùng giờ; trạng thái theo lịch; điều kiện bắt đầu/kết thúc).
  - API `learning-paths` (chỉ QLĐT): danh sách, chi tiết (kèm `ActivationIssues`, `CoursesLocked`), tạo, sửa, `{id}/courses` (đặt lại cả danh sách theo thứ tự), `activate` (Nháp/Ngừng → Đang áp dụng, 422 `PATH_INVALID` kèm `issues`), `archive`. Đã giao (có `TrainingAssignments` ACTIVE) → không đổi danh sách khóa (409 `PATH_LOCKED`).
  - API `classes` (QLĐT quản lý; GV xem lớp được phân công): danh sách, `sources` (bản xuất bản của khóa Blended đang công bố), chi tiết (buổi học, hoạt động SESSION + số buổi đã xếp, GV lớp), tạo (chặn Self-paced `NOT_BLENDED`, bản chưa xuất bản `VERSION_NOT_PUBLISHED`, khóa ngừng công bố — AT-03), sửa (buổi phải còn trong khoảng mới, sức chứa ≥ số học viên), `instructors` (tối đa 1 chính; không bỏ GV còn buổi chưa dạy; thông báo GV mới), `sessions` thêm/sửa/`cancel` (lý do)/xóa (chỉ khi chưa điểm danh), `complete`, `cancel` (lý do), `history`.
  - Buổi học: hoạt động SESSION đúng phiên bản lớp; GV buổi phải là GV lớp; trong thời gian lớp (AT-05); có phòng hoặc link http(s); không trùng giờ buổi khác của lớp, không trùng lịch dạy của GV ở lớp khác. Thay đổi lịch → thông báo `SCHEDULE` cho học viên đang học lớp và GV buổi.
  - Trạng thái lớp: Nháp ⇄ Đã lập lịch tự tính sau mỗi thay đổi buổi (đủ buổi cho mọi SESSION bắt buộc, ≥ 1 buổi); `ClassLifecycle` (BackgroundService, mỗi giờ; tắt ở môi trường `Testing`) chuyển Đã lập lịch → Đang diễn ra khi tới ngày bắt đầu; kết thúc lớp → diễn đàn chỉ đọc, **không** tự đánh dấu học viên hoàn thành; hủy lớp → buổi chưa diễn ra bị hủy, ghi danh đang hiệu lực của lớp → `CANCELLED`, giảm `EnrolledCount`, thông báo học viên + GV.
  - Thông báo loại `CLASS` → `/classes/{id}`; `LEARNING_PATH` → `/my/tasks`.
  - FE: Chương trình đào tạo (`/manage/paths`, `/paths/:id`: thêm khóa, lên/xuống, bắt buộc, tiên quyết, công nhận kết quả cũ, áp dụng/ngừng), Lớp Blended (`/manage/classes` QLĐT có "Mở lớp", `/teach/classes` GV), chi tiết lớp `/classes/:id` (thông tin, kết thúc/hủy, tab Lịch buổi học với form buổi theo giờ VN, Giảng viên, Lịch sử). Nhãn trạng thái riêng `PATH_STATUS`, `CLASS_STATUS`, `SESSION_STATUS` + `LabelTag`.
  - Test: 79 → **97** (13 đơn vị quy tắc + 5 tích hợp: demo chương trình 3 khóa, chương trình đã giao bị khóa + khóa Nháp chặn áp dụng, AT-03, demo lớp 3 buổi + AT-05 + trùng lịch GV + phạm vi GV, hủy/kết thúc lớp + tiến trình nền). Đã chạy thử trên trình duyệt: tạo chương trình ONB-TK-2027 (3 khóa) và lớp TK-201-2027-02 (3 buổi) trong CSDL dev.
  - **Chưa làm:** lịch dạng tháng (S9); GV lớp chưa có thao tác gì ngoài xem (điểm danh ở sprint sau); học viên chưa có trang lớp (thông báo lớp dẫn tới `/classes/{id}` sẽ báo không có quyền cho tới S7).
- [x] **Sprint 6** — giao học và ghi danh (FR03-02, 05, 08, 09, 10) → trọn **AD02**:
  - `Domain/EnrollmentRules.cs` (hàm thuần): `EnrollmentRules.Classify` xét ghi danh hiện có của một nhân viên cho cùng khóa → `AssignSituation` T1 `NEW` / T2 `SHARED` (đang hiệu lực, kể cả khi không công nhận kết quả cũ) / T3 `RECOGNIZED` (Đạt sớm nhất, khi `AcceptPriorResult`) / T4 `RETAKE`; Đạt nhưng không công nhận → tạo mới. `DueLaterThan` (cảnh báo hạn dùng chung), `NewDueDate` (Blended không hạn → ngày kết thúc lớp), `IsOpenAt`; `OrgRules.WithDescendants` (phòng ban gồm cả phòng ban con).
  - API `assignments` (chỉ QLĐT): `options` (khóa Self-paced đã xuất bản, lớp Đã lập lịch/Đang diễn ra, chương trình đang áp dụng kèm khóa), `learners` (tài khoản hoạt động có vai trò EMP), `preview` (chốt danh sách + T1–T4 từng người × khóa, `issues` chặn/`warnings`), `POST /` xác nhận (422 `ASSIGN_INVALID`; tính lại kế hoạch trong giao dịch; giữ chỗ lớp bằng `UPDATE … WHERE EnrolledCount + n <= Capacity` → 409 `CLASS_FULL`; vi phạm unique BR-15 → 409 `ENROLLMENT_EXISTS`), `open` (dòng `OPEN` cho khóa/lớp × mỗi phòng ban/chức danh, không tạo ghi danh), danh sách đợt (gom `BatchId`), `batches/{id}` (từng dòng + ghi danh do dòng tạo), `batches/{id}/cancel`.
  - Giao học: nội dung là khóa Self-paced (bản xuất bản hiện hành), lớp Blended, hoặc chương trình (mỗi khóa Blended chọn một lớp; khóa tự chọn không chọn lớp → bỏ qua). Mỗi nhân viên một dòng `ASSIGN`/`USER`, nhãn đối tượng gốc ở `TargetLabel`. Chương trình đã giao cho người đó (đang hiệu lực) → bỏ qua người đó. Hạn chương trình mặc định = hôm nay + `DefaultDurationDays`. Thông báo `ASSIGNMENT` → `/my/tasks`.
  - API `enrollments` (QLĐT; GV chỉ khi lọc `classId` lớp mình dạy): lọc khóa/lớp/trạng thái (`ACTIVE` = đang hiệu lực)/nguồn/quá hạn/tên; `SourceLabel` (Tự đăng ký / Giao khóa / Giao lớp / Chương trình X); `{id}/cancel` (`WITHDRAWN` hoặc `CANCELLED`, lý do → AuditLogs, trả chỗ lớp); `{id}/due-date`.
  - FE: `/manage/assign` (tab Đợt giao học, Mở tự đăng ký, Danh sách ghi danh; ngăn kéo chi tiết đợt + hủy đợt/đóng đăng ký; hộp Mở đăng ký), wizard `/manage/assign/new` (4 bước: nội dung → đối tượng → hạn và lớp → xem trước T1–T4 với nhãn Tạo mới/Dùng chung/Công nhận/Học lại, cảnh báo, số chỗ lớp), tab **Học viên** trong chi tiết lớp. `ReasonModal` chuyển sang `components/`.
  - Test: 97 → **113** (13 đơn vị T1–T4 + 3 tích hợp: demo AD02 giao chương trình cho Phòng Triển khai — nv.an công nhận SQL, nv.binh dùng chung, gv.minh tạo mới, giao chương trình thứ ba cùng SQL vẫn một ghi danh; sức chứa lớp + lớp Nháp + rút học + học lại T4 + hủy đợt; mở đăng ký). Đã chạy thử trên trình duyệt: giao ONB-TK-2027 (có lớp TK-201-2027-02) cho Phòng Triển khai trong CSDL dev.
  - **Chưa làm:** nhân viên chưa có trang Nhiệm vụ/đăng ký (S7 — dòng `OPEN` khóa Self-paced trỏ phiên bản lúc mở; S7 nên đăng ký vào bản xuất bản hiện hành của khóa); chưa có tiến độ chương trình trên giao diện (view `vw_PathProgress` đã có); chưa chuyển học viên sang lớp khác.
- [x] **Sprint 7** — đăng ký và học Self-paced (FR03-06→08, FR03-12, FR04-01→05, FR04-07) → trọn **AD03**, phần đầu AD04:
  - `Domain/LearningRules.cs` (hàm thuần): `LearningRules.AdvanceWatched` — `WatchedSeconds` = mốc xa nhất xem **liên tục** từ đầu; đoạn `[from, to]` chỉ tính khi bắt đầu không vượt mốc + 2 giây, và chỉ phần ≤ 2 × thời gian thực đã trôi (đo trên máy chủ từ `LastAccessAt`) + 2 giây, tối đa 60 giây/nhịp → tua tới, gửi đoạn dài, gửi dồn dập đều không được cộng; `WatchPercent`, `VideoCompleted` (≥ `MinWatchPercent`, mặc định 90), `DocumentCompleted`, `LockReason` (tiên quyết chưa hoàn thành, có tên hoạt động), `ProgressPercent`/`CourseCompleted` (theo hoạt động **bắt buộc**; không có hoạt động bắt buộc thì không tự hoàn thành), `SelfDueDate`; `RegistrationRules` (đối tượng mở đăng ký: ALL / phòng ban của mình **hoặc cấp trên** / đúng chức danh).
  - `Features/Learning/LearningService.cs`: nạp ghi danh của chính mình (người khác 403; WITHDRAWN/CANCELLED → 403 `ENROLLMENT_INACTIVE`), hoạt động đúng phiên bản (BR-07), khóa tiên quyết → 409 `ACTIVITY_LOCKED`, CLOSED chỉ xem (409 `ENROLLMENT_CLOSED` khi ghi); `Recompute` = CompletionService bản đầu: NOT_STARTED → IN_PROGRESS (`StartedAt`), `ProgressPercent`, mọi hoạt động bắt buộc xong → COMPLETED/PASSED + AuditLogs `ENROLLMENT_COMPLETE`, không hạ trạng thái; `OpenRowsForMeAsync`; `LearnerCanOpenAsync` dùng cho `activities/{id}/content` (giờ chặn ghi danh rút/hủy và hoạt động bị khóa).
  - API `catalog` (vai trò EMP): danh sách khóa đang công bố có bản xuất bản (tìm không dấu trong bộ nhớ, danh mục gồm con, hình thức, `openOnly`), chi tiết (mục lục, lớp đang mở cho mình kèm buổi học/GV/chỗ trống, `RegisterBlock`), `register` (kiểm tra lại khi xác nhận; Self-paced vào **bản xuất bản hiện hành**, hạn = hôm nay + `DefaultCompletionDays`; Blended bắt buộc lớp, hạn = ngày kết thúc lớp; giữ chỗ `UPDATE … WHERE EnrolledCount < Capacity` trong giao dịch → 409 `CLASS_FULL`; đã có ghi danh hiệu lực/unique BR-15 → 409 `ALREADY_ENROLLED`; chưa mở → 403 `REGISTRATION_CLOSED`). Ghi danh `SELF` có `TrainingAssignmentId` NULL (CHECK đặc tả 3.22) — dòng mở đăng ký đã dùng ghi ở AuditLogs `ENROLLMENT_SELF`.
  - API `my/courses` (lọc ACTIVE / DONE / ENDED, hình thức, nguồn, tên), `my/tasks` (chương trình từ `vw_PathProgress` qua `SqlQuery` — % theo khóa bắt buộc đã Đạt, công nhận kết quả cũ, gợi ý khóa tiên quyết trong chương trình chỉ **nhắc**, không chặn; khóa/lớp giao riêng; buổi học 30 ngày tới).
  - API `learn/{enrollmentId}` (mục lục + tiến độ + khóa + hoạt động tiếp tục), `…/activities/{id}/open` (ghi truy cập; tài liệu không yêu cầu xác nhận thì xong khi mở; buổi học không ghi), `…/heartbeat`, `…/confirm-read`.
  - FE: `/explore` (thẻ khóa, lọc, chỉ khóa mở cho tôi), `/explore/:id` (chi tiết, chọn lớp, hộp xác nhận, nút khóa khi đang gửi, lỗi hiện tại chỗ, đăng ký xong vào thẳng trang học), `/my/courses`, `/my/tasks`, **trang học** `/learn/:id` (mục lục trái có biểu tượng xong/đang học/khóa; < 992 px mục lục vào ngăn kéo; video tiếp tục từ vị trí đã lưu, gửi nhịp 10 giây + khi tạm dừng/tua/hết, chỉ gửi sau khi video nạp xong, tốc độ tối đa 2×; PDF xem ngay + "Tôi đã đọc xong"; quiz/bài tập hiện cấu hình, làm bài ở S8; buổi học hiện lịch). Hook ở `src/api/learning.ts`.
  - Test: 113 → **130** (14 đơn vị quy tắc học + 3 tích hợp: demo AD03 + học video/tài liệu/tua/tiếp tục/hoàn thành; **50 người cùng đăng ký lớp 5 chỗ → đúng 5** (AT-06), đóng đăng ký không hủy người đã đăng ký; nhiệm vụ chương trình nv.an, rút ghi danh mất quyền học rồi đăng ký lại, vai trò). Kịch bản k6 `tests/k6/dang-ky-lop.js` (máy **chưa cài k6**, chưa chạy).
  - Đã chạy thử trên trình duyệt (CSDL dev): QLĐT mở ERP-101 cho Phòng Lập trình; nv.chi đăng ký (ghi danh id 11), xem video, tua không được cộng, tải lại trang tiếp tục đúng giây, xác nhận đọc PDF → 33,33%; giao diện 360 px; trang Nhiệm vụ của nv.an. Video mẫu `storage/seed/erp-tong-quan.mp4` (60 giây, quay bằng MediaRecorder) — thư mục storage không nằm trong git; cấu hình vẫn ghi 900 giây nên trên dev không xem đủ 90% được.
  - **Chưa làm:** làm quiz (S8) — khóa có quiz bắt buộc chưa thể hoàn thành qua giao diện; nhân viên tự rút học; thông báo nhắc hạn; nộp bài tập; chặn học theo tiên quyết **khóa** trong chương trình (hiện chỉ nhắc).
- [ ] **Tiếp theo: Sprint 8** — đánh giá và xét hoàn thành (FR04-10→13, FR04-17, FR04-18) → AD04
- [ ] Chưa có: wireframe giao diện; repo chưa có commit và chưa có remote

**Môi trường máy hiện tại:** SQL Server 2022 **Express** `.\SQLEXPRESS` (Windows auth), **không có Full-Text Search**, không có Docker. CSDL phát triển `BravoLms27_Dev`, kiểm thử `BravoLms27_Test`. **Không đụng** các CSDL cũ trên máy (`BravoLMS`, `BravoLms_Cu`, `BravoLearningDemo`, `BravoLMS_Test_*` — của dự án trước, khác thiết kế). API cổng 5080, Vite 5173.

**Lưu ý kỹ thuật:**
- Tham số `[FromQuery]` kiểu lớp **không được đặt tên `q`** (hay trùng tên khóa trong query string): ASP.NET coi đó là tiền tố và bỏ qua mọi bộ lọc. Quy ước đặt tên `f`.
- Sắp xếp (`OrderBy`) phải đặt **trước** khi `Select` sang record DTO, nếu không EF không dịch được.
- Khi API cổng 5080 đang chạy (khóa tệp trong `bin/`), build/test bằng `--artifacts-path <thư mục tạm>`; chạy thử bản mới ở cổng khác (cấu hình `api-build-tam`, `web-api-5081` trong `.claude/launch.json`, Vite đọc biến `API_TARGET`).
- thời điểm so với phiên đăng nhập (`PasswordChangedAt`) phải lưu bằng `Clock.UtcNowSeconds()` — cột `datetime2(0)` làm tròn lên giây sau, có thể tự đăng xuất người vừa đổi mật khẩu.

**Việc nhỏ còn treo:**
- Vùng "Diễn đàn" trên sơ đồ đầy đủ còn trống nhiều (chỉ 1 bảng).
- Các tệp `.drawio` do script sinh chưa được mở thử trong ứng dụng draw.io (chỉ kiểm tra XML hợp lệ).
- 7 điểm nghiệp vụ còn mở (mục 8 đặc tả yêu cầu) đang dùng giả định mặc định ở mục 3.1 kế hoạch triển khai.

## 6. Nhật ký quyết định

| Ngày | Quyết định |
|---|---|
| 11/12/2026 | Thu gọn CSDL từ phương án đầy đủ 51 bảng xuống 29 bảng |
| 11/12/2026 | Ghi danh dùng chung giữa nhiều chương trình (BR-15, BR-16, T1–T4); sửa tài liệu gốc lên 1.1 |
| 12/12/2026 | Bỏ Roles, DocumentBookmarks và ~45 cột; thay 7 tham số cấu hình bằng PL-01→PL-07 → **27 bảng**; tài liệu gốc lên 1.2 |
| 12/12/2026 | Chọn stack .NET 8 + SQL Server + React/Ant Design; kế hoạch cho 1 người, 13 sprint |
| 12/12/2026 | Chuyển tài liệu gốc vào `tai-lieu-goc/` để làm việc tiếp từ tài khoản khác |
| 12/12/2026 | Sprint 1: không có API xóa tài khoản/phòng ban/chức danh (khóa hoặc ngừng dùng để giữ lịch sử); QTH đặt mật khẩu ban đầu và đặt lại mật khẩu (không gửi email); đổi vai trò buộc đăng nhập lại |
| 12/12/2026 | Sprint 3: câu hỏi chỉ sao chép, không dùng chung; QLĐT cũng được gửi duyệt (khi tự soạn); trả về bắt buộc có phản hồi; gửi lại xóa phản hồi cũ khỏi `ReviewNote` (lịch sử ở AuditLogs); ngừng công bố không đụng phiên bản đang xuất bản (ghi danh cũ học tiếp) |
| 12/12/2026 | Sprint 4: chủ tài liệu = `CreatedBy`; GV chỉ đổi phạm vi khi tài liệu còn Nháp (sau đó chỉ QLĐT); tải tệp khi bản Nháp/Yêu cầu sửa đang mở thì thay tệp, giữ số bản; duyệt khi tài liệu đang ngừng công bố thì vẫn ngừng (phải "Công bố lại"); phạm vi RESTRICTED = đúng phòng ban HOẶC vai trò, không gồm phòng ban con; tìm kiếm dự phòng `LIKE` không dấu; hộp chọn tài liệu trong khóa lọc theo quyền xem của người soạn |
| 12/12/2026 | Sprint 5: chương trình đã giao thì khóa danh sách khóa (tạo chương trình mới để đổi); khóa tiên quyết phải đứng trước trong danh sách; áp dụng chương trình yêu cầu mọi khóa đã xuất bản và đang công bố; GV buổi học phải thuộc GV lớp; lớp tự chuyển Nháp ⇄ Đã lập lịch theo buổi học, Đang diễn ra do tiến trình nền; hủy lớp hủy luôn ghi danh đang hiệu lực của lớp (học viên được giao lại lớp khác — T4); mã lớp không đổi sau khi tạo |
| 12/12/2026 | Sprint 6: giao theo phòng ban gồm cả phòng ban con; người học = tài khoản hoạt động có vai trò EMP; đang học thì luôn dùng chung (T2) kể cả khi chương trình không công nhận kết quả cũ; khóa tự chọn Blended không chọn lớp thì không ghi danh; lớp chỉ nhận học viên khi Đã lập lịch/Đang diễn ra; hạn Blended mặc định = ngày kết thúc lớp; hủy đợt giao chỉ hủy ghi danh **chưa bắt đầu** do đợt tạo; QLĐT rút (WITHDRAWN) hoặc hủy (CANCELLED) ghi danh, lý do ở AuditLogs; mở đăng ký không cho đối tượng cá nhân |
| 12/12/2026 | Sprint 7: tự đăng ký Self-paced vào bản xuất bản hiện hành (không theo phiên bản lúc mở); ghi danh SELF không trỏ dòng mở đăng ký (CHECK), ghi ở AuditLogs; mở cho phòng ban gồm cả phòng ban con; đã Đạt vẫn được đăng ký học lại; khám phá hiện mọi khóa đang công bố, chỉ đăng ký khi có dòng mở; xem video tính mốc xem liên tục, đo thời gian thực trên máy chủ, tối đa 2×; ghi danh Đã hoàn thành vẫn ghi tiến độ khi ôn, CLOSED chỉ xem; tiên quyết khóa trong chương trình chỉ nhắc |
| 12/12/2026 | Sprint 0 xong. Tên CSDL `BravoLms27_Dev` (tránh trùng CSDL `BravoLMS` cũ). Full-text chỉ tạo khi máy chủ có FTS; tìm kiếm tài liệu phải có phương án `LIKE` dự phòng. Kiểm thử chạy trên SQL Server thật thay vì Testcontainers (máy không có Docker) |

## 7. Cách làm việc mong muốn

- Trả lời và viết tài liệu bằng tiếng Việt, rõ ràng, dạng bảng khi so sánh.
- Khi đổi thiết kế CSDL: cập nhật **đồng bộ** đặc tả CSDL, tài liệu thống nhất nghiệp vụ, tài liệu gốc (đánh dấu *(cập nhật x.y)*), `erd/gen_erd.py`, rồi xuất lại cả 2 sơ đồ.
- Trước khi ghi đè tài liệu lớn, sao lưu bản cũ vào thư mục `_backup-...`.
- Các con số tải, SLA, chính sách mặc định trong tài liệu là **đề xuất**, không phải quy định đã được BRAVO xác nhận; giữ câu lưu ý đó.
