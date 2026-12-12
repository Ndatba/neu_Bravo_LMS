# BRAVO LMS — Đặc tả chi tiết cơ sở dữ liệu (27 bảng)

**Phiên bản:** 1.1  
**Ngày:** 12/12/2026  
**Căn cứ:** `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md`, `BRAVO-LMS-Dac-Ta-Yeu-Cau.md` (1.2), `BRAVO-LMS-Mo-Ta-5-Quy-Trinh.md` (1.2).  
**Sơ đồ:** `BRAVO-LMS-CSDL-27-Bang-A4.png` (cột khóa), `BRAVO-LMS-CSDL-27-Bang.png` (đầy đủ cột).

> Mô hình dữ liệu logic–vật lý đề xuất, viết theo kiểu dữ liệu SQL Server. Các giá trị mặc định (điểm đạt, tỷ lệ xem…) là tham số cấu hình minh họa, không phải chính sách đã được BRAVO xác nhận.
>
> **Thay đổi 1.1 so với 1.0 (29 bảng):** bỏ bảng `Roles` (vai trò lưu bằng mã cố định) và `DocumentBookmarks` (bỏ chức năng lưu yêu thích); bỏ các thuộc tính suy ra được, đã ghi trong AuditLogs hoặc không có trong yêu cầu; thay 7 tham số cấu hình bằng chính sách cố định (mục 1.4).

---

## 1. Quy ước chung

### 1.1. Đặt tên và kiểu dữ liệu

| Quy ước | Nội dung |
|---|---|
| Tên bảng | Tiếng Anh, PascalCase, số nhiều |
| Khóa chính | `<TênThựcThể>Id`, `INT IDENTITY` (bảng phát sinh nhiều dùng `BIGINT`) |
| Khóa ngoại | Trùng tên với khóa chính được tham chiếu; phân biệt rõ `CourseVersionId` và `DocumentVersionId` |
| Chuỗi | `NVARCHAR` cho nội dung tiếng Việt; `VARCHAR` cho mã, mã trạng thái, đường dẫn kỹ thuật |
| Thời điểm | `DATETIME2(0)`, lưu **UTC**, hiển thị theo Asia/Ho_Chi_Minh (NFR-D06) |
| Ngày | `DATE` cho hạn học, ngày bắt đầu/kết thúc lớp |
| Điểm | `DECIMAL(5,2)`, thang **0–100** cho mọi quiz và bài tập |
| Cờ | `BIT`, `NOT NULL` kèm giá trị mặc định |
| Trạng thái, mã | `VARCHAR(20)` + ràng buộc `CHECK` trên danh sách giá trị (mục 1.3) |
| JSON | `NVARCHAR(MAX)` + `CHECK (ISJSON(col) = 1)` |

### 1.2. Cột theo dõi

Các bảng nghiệp vụ có thể chỉnh sửa có thêm 4 cột sau; bảng chi tiết bên dưới không nhắc lại:

| Cột | Kiểu | Ghi chú |
|---|---|---|
| CreatedAt | DATETIME2(0) NOT NULL | Mặc định `SYSUTCDATETIME()` |
| CreatedBy | INT NULL → Users | NULL nếu do hệ thống tạo |
| UpdatedAt | DATETIME2(0) NULL | |
| UpdatedBy | INT NULL → Users | |

Áp dụng cho: Departments, Positions, Users, Categories, Courses, CourseVersions, Modules, LearningActivities, Questions, Documents, LearningPaths, TrainingAssignments, Classes, ClassSessions, Enrollments, ForumPosts.

**Không xóa cứng** dữ liệu đã có tham chiếu nghiệp vụ (NFR-D04): dùng `IsActive`, `ARCHIVED`, `CANCELLED`… Ngoại lệ: dòng phân công (UserRoles, InstructorAssignments) được xóa khi thu hồi, và thao tác thu hồi được ghi vào AuditLogs.

**Lịch sử thao tác** (người gửi duyệt, người duyệt, người ẩn bài, người chấp nhận câu trả lời, lý do hủy lớp, lý do rút học…) **không lưu thành cột** mà ghi vào AuditLogs với `Action`, `EntityType`, `EntityId`, `Note`.

### 1.3. Danh sách giá trị

| Nhóm | Cột | Giá trị |
|---|---|---|
| Tài khoản | Users.Status | `ACTIVE`, `LOCKED` |
| Vai trò | UserRoles.RoleCode, DocumentAccess.RoleCode | `EMP` (Nhân viên), `INS` (Giảng viên), `TM` (Quản lý đào tạo), `ADM` (Quản trị hệ thống) |
| Danh mục | Categories.CategoryType | `COURSE`, `DOCUMENT` |
| Hình thức | Courses.DeliveryMode | `SELF_PACED`, `BLENDED` |
| Khóa đào tạo | Courses.Status | `ACTIVE`, `ARCHIVED` (ngừng công bố) |
| Phiên bản khóa | CourseVersions.Status | `DRAFT`, `PENDING`, `PUBLISHED`, `ARCHIVED` |
| Loại hoạt động | LearningActivities.ActivityType | `VIDEO`, `DOCUMENT`, `QUIZ`, `ASSIGNMENT`, `SESSION` |
| Loại câu hỏi | Questions.QuestionType | `SINGLE`, `MULTIPLE`, `TRUE_FALSE` |
| Tài liệu | Documents.Status | `DRAFT`, `PENDING`, `PUBLISHED`, `UNPUBLISHED` |
| Phiên bản tài liệu | DocumentVersions.Status | `DRAFT`, `PENDING`, `APPROVED`, `REJECTED` |
| Phạm vi tài liệu | Documents.Visibility | `ALL`, `RESTRICTED` |
| Chương trình | LearningPaths.Status | `DRAFT`, `ACTIVE`, `ARCHIVED` |
| Giao học | TrainingAssignments.Mode | `ASSIGN` (giao học), `OPEN` (mở tự đăng ký) |
| Đối tượng | TrainingAssignments.TargetType | `ALL`, `DEPARTMENT`, `POSITION`, `USER` |
| Lượt giao | TrainingAssignments.Status | `ACTIVE`, `CANCELLED` |
| Lớp | Classes.Status | `DRAFT`, `SCHEDULED`, `IN_PROGRESS`, `COMPLETED`, `CANCELLED` |
| Buổi học | ClassSessions.Status | `PLANNED`, `DONE`, `CANCELLED` |
| Nguồn ghi danh | Enrollments.Source | `ASSIGNED`, `SELF` |
| Ghi danh | Enrollments.Status | `NOT_STARTED`, `IN_PROGRESS`, `COMPLETED`, `CLOSED`, `WITHDRAWN`, `CANCELLED` |
| Kết quả | Enrollments.Result | NULL (chưa có), `PASSED`, `FAILED` |
| Tiến độ hoạt động | ActivityProgress.Status | `NOT_STARTED`, `IN_PROGRESS`, `COMPLETED` |
| Lần làm quiz | QuizAttempts.Status | `IN_PROGRESS`, `SUBMITTED`, `EXPIRED` |
| Bài nộp | AssignmentSubmissions.Status | `SUBMITTED`, `GRADED` |
| Điểm danh | Attendances.Status | `PRESENT`, `ABSENT`, `EXCUSED` *(cập nhật 1.5: bỏ `LATE`)* |

**Trạng thái ghi danh:**

- `NOT_STARTED`, `IN_PROGRESS` là trạng thái **đang hiệu lực** (dùng cho BR-15).
- `COMPLETED`: đã đáp ứng mọi điều kiện bắt buộc; `Result` = `PASSED`.
- `CLOSED`: QLĐT đã chốt khi lớp/đợt kết thúc mà chưa đủ điều kiện, hoặc hệ thống tự kết thúc khóa Self-paced khi học viên đã hết lượt làm bài kiểm tra mà chưa đạt và không còn phần bắt buộc nào để làm *(cập nhật 1.3)*; `Result` = `FAILED`.
- `WITHDRAWN`, `CANCELLED`: rút học, hủy; không tính vào kết quả.
- **Quá hạn** không phải trạng thái: là cờ tính toán `DueDate < hôm nay` và đang hiệu lực.

### 1.4. Chính sách cố định (thay cho tham số cấu hình)

| Mã | Nội dung | Thay cho cột đã bỏ |
|---|---|---|
| PL-01 | Có nhiều lần làm quiz thì lấy **điểm cao nhất** | `ScorePolicy` |
| PL-02 | Sau khi nộp, học viên thấy **điểm và câu đúng/sai** của mình. **Đáp án đúng** chỉ hiện khi đã Đạt hoặc đã dùng hết số lần làm | `ShowAnswerPolicy` |
| PL-03 | Thứ tự câu hỏi **luôn được xáo trộn** ở mỗi lần làm | `ShuffleQuestions` |
| PL-04 | Quiz và bài tập dùng chung **thang điểm 0–100**; `PassScore` theo thang này | `MaxScore` |
| PL-05 | Mọi câu hỏi **cùng trọng số**; điểm quiz = số câu đúng / tổng số câu × 100. Câu `MULTIPLE` chỉ tính đúng khi chọn đủ và đúng mọi phương án | `Questions.Points` |
| PL-06 | Loại tệp được nộp bài/đính kèm dùng **cấu hình hệ thống chung** (cấu hình triển khai) | `AllowedFileTypes` |
| PL-07 | Khi diễn đàn đang mở, **mọi thành viên** được tạo chủ đề, phản hồi và đính kèm một tệp | `ForumLearnerCanPost`, `ForumAllowAttachment` |

---

## 2. Sơ đồ quan hệ tổng quan

```mermaid
erDiagram
    Departments ||--o{ Departments : "cha-con"
    Departments ||--o{ Users : ""
    Positions ||--o{ Users : ""
    Users ||--o{ UserRoles : ""
    Users ||--o{ Notifications : ""
    Users ||--o{ AuditLogs : ""

    Categories ||--o{ Categories : "cha-con"
    Categories ||--o{ Courses : ""
    Categories ||--o{ Documents : ""
    Courses ||--o{ CourseVersions : ""
    CourseVersions ||--o{ Modules : ""
    Modules ||--o{ LearningActivities : ""
    LearningActivities |o--o{ LearningActivities : "tiên quyết"
    DocumentVersions |o--o{ LearningActivities : "học liệu"
    LearningActivities ||--o{ Questions : ""
    Users ||--o{ InstructorAssignments : ""
    Courses |o--o{ InstructorAssignments : "GV nội dung"
    Classes |o--o{ InstructorAssignments : "GV lớp"

    Documents ||--o{ DocumentVersions : ""
    Documents ||--o{ DocumentAccess : ""
    Departments |o--o{ DocumentAccess : ""

    LearningPaths ||--o{ LearningPathCourses : ""
    Courses ||--o{ LearningPathCourses : ""
    CourseVersions |o--o{ TrainingAssignments : ""
    LearningPaths |o--o{ TrainingAssignments : ""
    Classes |o--o{ TrainingAssignments : ""
    CourseVersions ||--o{ Classes : ""
    Classes ||--o{ ClassSessions : ""
    LearningActivities ||--o{ ClassSessions : ""
    Users ||--o{ Enrollments : ""
    CourseVersions ||--o{ Enrollments : ""
    Classes |o--o{ Enrollments : ""
    TrainingAssignments |o--o{ Enrollments : "nguồn"

    Enrollments ||--o{ ActivityProgress : ""
    LearningActivities ||--o{ ActivityProgress : ""
    Enrollments ||--o{ QuizAttempts : ""
    Enrollments ||--o{ AssignmentSubmissions : ""
    Enrollments ||--o{ Attendances : ""
    ClassSessions ||--o{ Attendances : ""

    Courses ||--o{ ForumPosts : ""
    Classes |o--o{ ForumPosts : ""
    ForumPosts |o--o{ ForumPosts : "chủ đề-phản hồi"
```

---

## 3. Đặc tả từng bảng

Ký hiệu: **PK** khóa chính, **FK** khóa ngoại, **UQ** duy nhất, **NN** NOT NULL, **DF** mặc định, **CK** CHECK.

### Nhóm A — Hệ thống và tổ chức (6 bảng)

#### 3.1. Departments — Phòng ban

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| DepartmentId | INT IDENTITY | PK | |
| Code | VARCHAR(20) | NN, UQ | Mã phòng ban |
| Name | NVARCHAR(200) | NN | Tên phòng ban |
| ParentId | INT | FK → Departments, NULL | Phòng ban cha |
| IsActive | BIT | NN, DF 1 | Ngừng sử dụng thay vì xóa (FR01-07) |

#### 3.2. Positions — Chức danh

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| PositionId | INT IDENTITY | PK | |
| Code | VARCHAR(20) | NN, UQ | |
| Name | NVARCHAR(150) | NN | |
| IsActive | BIT | NN, DF 1 | |

#### 3.3. Users — Tài khoản kèm hồ sơ nhân viên

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| UserId | INT IDENTITY | PK | |
| EmployeeCode | VARCHAR(20) | NN, UQ | Mã nhân viên; người dùng không tự sửa (FR01-03) |
| Username | VARCHAR(50) | NN, UQ | Tên đăng nhập |
| PasswordHash | VARCHAR(255) | NN | Băm bằng thuật toán chuyên dụng (bcrypt/Argon2) (NFR-S01) |
| FullName | NVARCHAR(150) | NN | |
| Email | VARCHAR(150) | NN, UQ | |
| DepartmentId | INT | FK → Departments, NN | |
| PositionId | INT | FK → Positions, NULL | |
| HireDate | DATE | NULL | Ngày vào làm, để lọc nhân viên mới khi giao học; trống = chưa khai *(cập nhật 1.4)* |
| Status | VARCHAR(20) | NN, DF `ACTIVE`, CK | `ACTIVE` / `LOCKED` |
| FailedLoginCount | INT | NN, DF 0 | Đếm đăng nhập sai (NFR-S09) |
| LockoutUntil | DATETIME2(0) | NULL | Khóa tạm thời do đăng nhập sai |
| PasswordChangedAt | DATETIME2(0) | NULL | Phiên tạo trước thời điểm này bị vô hiệu (NFR-S02) |
| LastLoginAt | DATETIME2(0) | NULL | |

Chỉ lưu thông tin nhân viên cần cho nghiệp vụ đào tạo (NFR-S10). Hồ sơ cá nhân (FR01-03) cho phép người dùng tự sửa `FullName` và đổi mật khẩu; các trường còn lại do QTH quản lý.

#### 3.4. UserRoles — Vai trò của tài khoản

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| UserId | INT | PK, FK → Users | |
| RoleCode | VARCHAR(10) | PK, CK | `EMP`, `INS`, `TM`, `ADM` |
| GrantedBy | INT | FK → Users, NULL | |
| GrantedAt | DATETIME2(0) | NN, DF | |

Bốn vai trò cố định; quyền của từng vai trò định nghĩa trong mã nguồn (FR01-08). Thu hồi vai trò = xóa dòng và ghi AuditLogs (NFR-S11).

#### 3.5. Notifications — Thông báo

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| NotificationId | BIGINT IDENTITY | PK | |
| UserId | INT | FK → Users, NN | Người nhận |
| Type | VARCHAR(30) | NN | `ASSIGNMENT`, `SCHEDULE`, `DUE_REMINDER`, `REVIEW`, `PUBLISH`, `ENROLLMENT`, `GRADE`, `FORUM_REPLY` |
| Title | NVARCHAR(200) | NN | |
| Content | NVARCHAR(1000) | NULL | |
| RefType | VARCHAR(30) | NULL | Loại đối tượng để điều hướng: `COURSE` *(bổ sung S3: phân công GV nội dung)*, `COURSE_VERSION`, `CATALOG` *(1.3: khóa trong trang khám phá)*, `ENROLLMENT`, `CLASS`, `SESSION`, `FORUM_POST`, `DOCUMENT` |
| RefId | INT | NULL | Id đối tượng; khi mở vẫn kiểm tra quyền (FR01-05) |
| IsRead | BIT | NN, DF 0 | |
| ReadAt | DATETIME2(0) | NULL | |
| CreatedAt | DATETIME2(0) | NN, DF | |

Chỉ mục: (UserId, IsRead, CreatedAt DESC).

#### 3.6. AuditLogs — Nhật ký hoạt động

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| AuditLogId | BIGINT IDENTITY | PK | |
| UserId | INT | FK → Users, NULL | NULL nếu do hệ thống |
| Action | VARCHAR(50) | NN | Ví dụ `LOGIN_FAILED`, `ROLE_GRANT`, `ROLE_REVOKE`, `VERSION_SUBMIT`, `VERSION_RETURN`, `VERSION_PUBLISH`, `DOC_SUBMIT`, `DOC_APPROVE`, `DOC_PUBLISH`, `INSTRUCTOR_ASSIGN`, `INSTRUCTOR_REVOKE`, `CLASS_CANCEL`, `ENROLL_WITHDRAW`, `RESULT_FINALIZE`, `SUBMISSION_REGRADE`, `POST_HIDE`, `POST_ACCEPT` |
| EntityType | VARCHAR(50) | NN | Tên bảng/đối tượng |
| EntityId | BIGINT | NULL | |
| Note | NVARCHAR(1000) | NULL | Phản hồi kiểm duyệt, lý do hủy lớp, lý do rút học… |
| DataJson | NVARCHAR(MAX) | NULL, CK ISJSON | Giá trị trước/sau; **không** chứa mật khẩu, token (FR01-10) |
| IpAddress | VARCHAR(45) | NULL | |
| CreatedAt | DATETIME2(0) | NN, DF | |

Chỉ mục: (EntityType, EntityId, CreatedAt), (UserId, CreatedAt). Tài khoản ứng dụng chỉ có quyền INSERT/SELECT trên bảng này (NFR-S11).

**Tra cứu lịch sử thay cho cột đã bỏ:** người và thời điểm gửi duyệt/duyệt phiên bản khóa và tài liệu, người ẩn bài, người chấp nhận câu trả lời, ngày công bố tài liệu, lý do hủy lớp, lý do rút/hủy ghi danh, thời điểm thu hồi phân công giảng viên.

### Nhóm B — Khóa đào tạo và đánh giá (7 bảng)

#### 3.7. Categories — Danh mục khóa đào tạo và tài liệu

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| CategoryId | INT IDENTITY | PK | |
| CategoryType | VARCHAR(10) | NN, CK | `COURSE` / `DOCUMENT` |
| ParentId | INT | FK → Categories, NULL | |
| Name | NVARCHAR(200) | NN | Danh sách sắp theo tên |
| IsActive | BIT | NN, DF 1 | |

UQ (CategoryType, ParentId, Name). Danh mục cha cùng `CategoryType` (C-07, kiểm tra ở ứng dụng).

#### 3.8. Courses — Khóa đào tạo

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| CourseId | INT IDENTITY | PK | |
| Code | VARCHAR(30) | NN, UQ | Mã khóa (FR02-02) |
| Name | NVARCHAR(250) | NN | |
| CategoryId | INT | FK → Categories, NN | Danh mục loại `COURSE` |
| DeliveryMode | VARCHAR(20) | NN, CK | `SELF_PACED` / `BLENDED`. Cố định theo khóa; đổi hình thức = tạo khóa mới |
| Description | NVARCHAR(MAX) | NULL | |
| Objectives | NVARCHAR(MAX) | NULL | Mục tiêu |
| TargetAudience | NVARCHAR(500) | NULL | Nhãn "Phù hợp với": chữ giới thiệu, không dùng để giao học hay xét quyền |
| ThumbnailPath | VARCHAR(500) | NULL | Hình ảnh đại diện |
| Status | VARCHAR(20) | NN, DF `ACTIVE`, CK | `ARCHIVED` = ngừng công bố (FR02-10) |
| ForumEnabled | BIT | NN, DF 1 | Bật diễn đàn chung (PL-07) |
| ForumReadOnly | BIT | NN, DF 0 | |

#### 3.9. CourseVersions — Phiên bản khóa đào tạo

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| CourseVersionId | INT IDENTITY | PK | |
| CourseId | INT | FK → Courses, NN | |
| VersionNo | INT | NN | 1, 2, 3… |
| EstimatedHours | DECIMAL(5,1) | NULL | Thời lượng dự kiến |
| DefaultCompletionDays | INT | NULL, CK > 0 | NULL = không giới hạn |
| ChangeNote | NVARCHAR(1000) | NULL | Nội dung thay đổi so với bản trước |
| Status | VARCHAR(20) | NN, DF `DRAFT`, CK | |
| ReviewNote | NVARCHAR(1000) | NULL | Phản hồi duyệt gần nhất; lịch sử ở AuditLogs |
| PublishedAt | DATETIME2(0) | NULL | |

- UQ (CourseId, VersionNo); UQ (CourseVersionId, CourseId) để làm đích cho khóa ngoại kép.
- Unique index có lọc: (CourseId) WHERE Status = `PUBLISHED` → mỗi khóa có **tối đa một phiên bản đang nhận triển khai mới**. Xuất bản phiên bản mới chuyển phiên bản cũ sang `ARCHIVED`; ghi danh cũ vẫn học tiếp trên phiên bản cũ (FR02-09).
- Phiên bản `PUBLISHED`/`ARCHIVED` **không được sửa** cấu trúc, hoạt động, câu hỏi (BR-10).

#### 3.10. Modules — Chương

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| ModuleId | INT IDENTITY | PK | |
| CourseVersionId | INT | FK → CourseVersions, NN | |
| Title | NVARCHAR(250) | NN | |
| SortOrder | INT | NN | |

UQ (ModuleId, CourseVersionId) làm đích khóa ngoại kép.

#### 3.11. LearningActivities — Hoạt động học tập

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| ActivityId | INT IDENTITY | PK | |
| ModuleId | INT | NN | |
| CourseVersionId | INT | NN | FK kép (ModuleId, CourseVersionId) → Modules: bảo đảm hoạt động thuộc đúng phiên bản |
| Title | NVARCHAR(250) | NN | |
| Description | NVARCHAR(MAX) | NULL | Nội dung, yêu cầu chuẩn bị |
| ActivityType | VARCHAR(20) | NN, CK | |
| IsRequired | BIT | NN, DF 1 | Bắt buộc để hoàn thành khóa |
| SortOrder | INT | NN | |
| EstimatedMinutes | INT | NULL | |
| PrerequisiteActivityId | INT | NULL | FK kép (PrerequisiteActivityId, CourseVersionId) → LearningActivities: cùng phiên bản (C-02) |
| *Học liệu (VIDEO, DOCUMENT)* | | | |
| ContentPath | VARCHAR(500) | NULL | Tệp riêng hoặc URL video nội bộ |
| DocumentVersionId | INT | FK → DocumentVersions, NULL | Học liệu chọn từ kho (FR02-16) |
| VideoDurationSec | INT | NULL | |
| MinWatchPercent | TINYINT | NULL, CK 1–100 | Ví dụ 90 |
| RequireReadConfirm | BIT | NN, DF 0 | Tài liệu cần xác nhận đọc |
| *Quiz (QUIZ)* | | | |
| TimeLimitMinutes | INT | NULL | |
| MaxAttempts | INT | NULL | NULL = không giới hạn |
| *Bài tập (ASSIGNMENT)* | | | |
| Instructions | NVARCHAR(MAX) | NULL | Đề bài |
| DueOffsetDays | INT | NULL | Hạn nộp tương đối: tính từ ngày bắt đầu lớp (Blended) hoặc ngày ghi danh (Self-paced) |
| AllowResubmit | BIT | NN, DF 0 | |
| *Dùng chung QUIZ / ASSIGNMENT* | | | |
| PassScore | DECIMAL(5,2) | NULL, CK 0–100 | Điểm đạt, ví dụ 80 (PL-04) |
| *Buổi học (SESSION)* | | | |
| RequireAttendance | BIT | NN, DF 1 | Hoàn thành hoạt động khi có mặt |

**Ràng buộc CHECK theo loại (C-03):**

- VIDEO, DOCUMENT: có đúng một trong `ContentPath`, `DocumentVersionId`.
- QUIZ: `PassScore` NOT NULL; cột học liệu và `Instructions` NULL.
- ASSIGNMENT: `Instructions`, `PassScore` NOT NULL.
- SESSION: cột học liệu, quiz, bài tập NULL.
- Không tạo vòng lặp tiên quyết; tiên quyết ≠ chính nó (kiểm tra ở ứng dụng khi gửi duyệt).
- UQ (ActivityId, CourseVersionId) làm đích khóa ngoại kép.

**Kiểm tra khi gửi duyệt (FR02-06, FR02-07):** khóa `SELF_PACED` không có hoạt động `SESSION`; khóa `BLENDED` có ít nhất một `SESSION` và ít nhất một hoạt động tự học; quiz có ít nhất một câu hỏi; `DocumentVersionId` trỏ tới phiên bản tài liệu `APPROVED`.

#### 3.12. Questions — Câu hỏi của bài kiểm tra

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| QuestionId | INT IDENTITY | PK | |
| ActivityId | INT | FK → LearningActivities, NN | Hoạt động loại `QUIZ` |
| QuestionType | VARCHAR(20) | NN, CK | |
| Content | NVARCHAR(MAX) | NN | |
| OptionsJson | NVARCHAR(MAX) | NN, CK ISJSON | Phương án và đáp án |
| SortOrder | INT | NN | Thứ tự soạn; khi làm bài luôn xáo trộn (PL-03) |

Cấu trúc `OptionsJson`:

```json
[
  {"key": "A", "text": "Phiếu nhập kho", "isCorrect": true},
  {"key": "B", "text": "Phiếu xuất kho", "isCorrect": false}
]
```

`SINGLE`/`TRUE_FALSE` có đúng một phương án đúng; `MULTIPLE` có ít nhất một. API trả câu hỏi cho học viên **phải loại bỏ** `isCorrect` (FR04-08, PL-02). Mọi câu cùng trọng số (PL-05).

#### 3.13. InstructorAssignments — Phân công giảng viên

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| InstructorAssignmentId | INT IDENTITY | PK | |
| UserId | INT | FK → Users, NN | Tài khoản có vai trò `INS` |
| CourseId | INT | FK → Courses, NULL | GV phụ trách **nội dung** |
| ClassId | INT | FK → Classes, NULL | GV phụ trách **lớp** |
| IsPrimary | BIT | NN, DF 0 | Người phụ trách chính |
| AssignedBy | INT | FK → Users, NN | |
| AssignedAt | DATETIME2(0) | NN, DF | |

- CK: đúng một trong `CourseId`, `ClassId` khác NULL (C-01, BR-04).
- Unique có lọc: (UserId, CourseId) WHERE CourseId IS NOT NULL; (UserId, ClassId) WHERE ClassId IS NOT NULL.
- Unique có lọc: (CourseId) WHERE IsPrimary = 1 — mỗi khóa tối đa một người phụ trách chính.
- Thu hồi phân công = xóa dòng và ghi AuditLogs (`INSTRUCTOR_REVOKE`).

**Phạm vi quyền GV:** sửa nội dung khi có dòng `CourseId`; điểm danh, chấm bài, xem tiến độ lớp khi có dòng `ClassId` (hoặc là `InstructorId` của buổi). Với khóa Self-paced có bài tập, người chấm là GV phụ trách nội dung khóa.

### Nhóm C — Kho tài liệu (3 bảng)

#### 3.14. Documents — Tài liệu

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| DocumentId | INT IDENTITY | PK | |
| CategoryId | INT | FK → Categories, NN | Danh mục loại `DOCUMENT` |
| Title | NVARCHAR(300) | NN | |
| Description | NVARCHAR(MAX) | NULL | |
| Keywords | NVARCHAR(500) | NULL | Từ khóa tìm kiếm, phân tách bằng dấu phẩy |
| Visibility | VARCHAR(20) | NN, DF `ALL`, CK | |
| Status | VARCHAR(20) | NN, DF `DRAFT`, CK | Trạng thái công bố của tài liệu |
| CurrentVersionId | INT | FK → DocumentVersions, NULL | Phiên bản đang hiển thị trong kho |

Chỉ mục toàn văn (full-text) trên Title, Keywords, Description (FR02-14). Tài liệu `UNPUBLISHED` không hiện trong kho nhưng các hoạt động đã tham chiếu vẫn mở được phiên bản tương ứng cho người đang học (BR-11).

#### 3.15. DocumentVersions — Phiên bản tài liệu

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| DocumentVersionId | INT IDENTITY | PK | |
| DocumentId | INT | FK → Documents, NN | |
| VersionNo | INT | NN | |
| FilePath | VARCHAR(500) | NN | Đường dẫn trong vùng lưu trữ được kiểm soát (NFR-S07) |
| FileName | NVARCHAR(255) | NN | Tên gốc |
| MimeType | VARCHAR(100) | NN | |
| FileSizeBytes | BIGINT | NN, CK > 0 | |
| ChangeNote | NVARCHAR(1000) | NULL | |
| Status | VARCHAR(20) | NN, DF `DRAFT`, CK | |
| ReviewNote | NVARCHAR(1000) | NULL | Phản hồi duyệt gần nhất |
| UploadedBy | INT | FK → Users, NN | |
| UploadedAt | DATETIME2(0) | NN, DF | |

UQ (DocumentId, VersionNo). Phiên bản `APPROVED` không bị sửa hoặc thay tệp; cập nhật = tạo phiên bản mới (FR02-11). Khi phiên bản mới được duyệt, `Documents.CurrentVersionId` trỏ sang phiên bản mới; các hoạt động đã tham chiếu phiên bản cũ **không đổi**.

#### 3.16. DocumentAccess — Phạm vi truy cập tài liệu

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| DocumentAccessId | INT IDENTITY | PK | |
| DocumentId | INT | FK → Documents, NN | |
| DepartmentId | INT | FK → Departments, NULL | Phòng ban được xem |
| RoleCode | VARCHAR(10) | NULL, CK | Vai trò được xem |

- CK: đúng một trong `DepartmentId`, `RoleCode` khác NULL.
- Unique có lọc: (DocumentId, DepartmentId) WHERE DepartmentId IS NOT NULL; (DocumentId, RoleCode) WHERE RoleCode IS NOT NULL.

**Quy tắc kết hợp quyền (FR02-13):**

- `Visibility = ALL`: mọi tài khoản đang hoạt động được xem; bảng này không có dòng nào cho tài liệu.
- `Visibility = RESTRICTED`: phải có ít nhất một dòng. Người dùng được xem nếu **thuộc bất kỳ** phòng ban **hoặc** có **bất kỳ** vai trò trong danh sách (phép OR). Không tự động bao gồm phòng ban con.
- QLĐT luôn xem được mọi tài liệu; GV xem được tài liệu do mình tải lên.
- Kiểm tra quyền ở máy chủ cho cả trang chi tiết và đường dẫn tải tệp (NFR-S04).

### Nhóm D — Tổ chức đào tạo (6 bảng)

#### 3.17. LearningPaths — Chương trình đào tạo

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| LearningPathId | INT IDENTITY | PK | |
| Code | VARCHAR(30) | NN, UQ | |
| Name | NVARCHAR(250) | NN | |
| Description | NVARCHAR(MAX) | NULL | Mô tả và mục tiêu chương trình |
| DefaultDurationDays | INT | NULL, CK > 0 | Hạn mặc định khi giao, ví dụ 30 ngày onboarding |
| Status | VARCHAR(20) | NN, DF `DRAFT`, CK | Chỉ `ACTIVE` mới được giao |

#### 3.18. LearningPathCourses — Khóa trong chương trình

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| LearningPathId | INT | PK, FK → LearningPaths | |
| CourseId | INT | PK, FK → Courses | Tham chiếu **khóa**, không phải phiên bản: mọi phiên bản đều được công nhận (BR-16) |
| SortOrder | INT | NN | Thứ tự gợi ý |
| IsRequired | BIT | NN, DF 1 | |
| PrerequisiteCourseId | INT | NULL | FK kép (LearningPathId, PrerequisiteCourseId) → LearningPathCourses: khóa tiên quyết phải thuộc cùng chương trình. Chặn học khi ghi danh khóa sau chưa bắt đầu *(cập nhật 1.3)* |
| AcceptPriorResult | BIT | NN, DF 1 | Công nhận kết quả Đạt có trước ngày giao (C-10) |

#### 3.19. TrainingAssignments — Lượt giao học / mở đăng ký

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| TrainingAssignmentId | INT IDENTITY | PK | |
| BatchId | UNIQUEIDENTIFIER | NN | Gom các dòng cùng một đợt thao tác |
| Mode | VARCHAR(10) | NN, CK | `ASSIGN` / `OPEN` |
| CourseVersionId | INT | FK → CourseVersions, NULL | Giao/mở khóa Self-paced |
| ClassId | INT | FK → Classes, NULL | Giao/mở lớp Blended |
| LearningPathId | INT | FK → LearningPaths, NULL | Giao chương trình |
| TargetType | VARCHAR(20) | NN, CK | |
| TargetId | INT | NULL | UserId / DepartmentId / PositionId; NULL khi `ALL` |
| TargetLabel | NVARCHAR(200) | NULL | Mô tả đối tượng gốc, ví dụ "Phòng Triển khai" |
| DueDate | DATE | NULL | Hạn hoàn thành (`ASSIGN`) |
| OpenFrom | DATETIME2(0) | NULL | Thời gian mở đăng ký (`OPEN`) |
| OpenUntil | DATETIME2(0) | NULL | |
| Status | VARCHAR(20) | NN, DF `ACTIVE`, CK | |

**Ràng buộc (C-04):**

- Đúng một trong `CourseVersionId`, `ClassId`, `LearningPathId` khác NULL.
- `TargetType = ALL` ⇔ `TargetId` IS NULL.
- `Mode = ASSIGN` ⇒ `TargetType = USER` (danh sách được chốt tại thời điểm giao, S-10); `OpenFrom`, `OpenUntil` NULL.
- `Mode = OPEN` ⇒ `LearningPathId` IS NULL (chương trình chỉ giao); `DueDate` NULL; `OpenUntil` > `OpenFrom` nếu có.
- `CourseVersionId` phải thuộc khóa `SELF_PACED`; khóa `BLENDED` phải giao/mở qua `ClassId` (BR-02).
- Unique có lọc: (TargetId, LearningPathId) WHERE Mode = `ASSIGN` AND Status = `ACTIVE` AND LearningPathId IS NOT NULL — không giao trùng một chương trình cho một người.

**Khi giao chương trình:** mỗi nhân viên một dòng `LearningPathId`. Với khóa Blended trong chương trình, QLĐT chọn lớp ngay khi giao; lớp được ghi vào Enrollment tạo ra, không ghi lại trên dòng này.

#### 3.20. Classes — Lớp Blended

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| ClassId | INT IDENTITY | PK | |
| CourseVersionId | INT | NN | |
| CourseId | INT | NN | FK kép (CourseVersionId, CourseId) → CourseVersions; dùng cho diễn đàn và kiểm tra |
| Code | VARCHAR(30) | NN, UQ | Ví dụ `ERP-2027-01` |
| Name | NVARCHAR(250) | NN | |
| StartDate | DATE | NN | |
| EndDate | DATE | NN, CK ≥ StartDate | |
| Capacity | INT | NULL, CK > 0 | NULL = không giới hạn |
| EnrolledCount | INT | NN, DF 0, CK ≥ 0 | Số ghi danh đang tính chỗ; dùng để chặn vượt sức chứa |
| Status | VARCHAR(20) | NN, DF `DRAFT`, CK | Lý do hủy ghi AuditLogs (`CLASS_CANCEL`) |
| ForumEnabled | BIT | NN, DF 0 | Diễn đàn riêng lớp |
| ForumReadOnly | BIT | NN, DF 0 | Chuyển 1 khi lớp kết thúc (FR05-07) |

- CK: `Capacity` IS NULL OR `EnrolledCount` ≤ `Capacity`.
- UQ (ClassId, CourseVersionId) làm đích khóa ngoại kép.
- Chỉ mở lớp từ phiên bản `PUBLISHED` của khóa `BLENDED` (FR03-03).
- Lớp chuyển `SCHEDULED` khi mọi hoạt động `SESSION` bắt buộc đã có buổi học (FR03-04).

#### 3.21. ClassSessions — Buổi học

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| SessionId | INT IDENTITY | PK | |
| ClassId | INT | NN | |
| CourseVersionId | INT | NN | FK kép (ClassId, CourseVersionId) → Classes |
| ActivityId | INT | NN | FK kép (ActivityId, CourseVersionId) → LearningActivities; hoạt động loại `SESSION` |
| InstructorId | INT | FK → Users, NN | GV phụ trách buổi |
| StartTime | DATETIME2(0) | NN | |
| EndTime | DATETIME2(0) | NN, CK > StartTime | |
| Location | NVARCHAR(300) | NULL | Phòng học |
| MeetingUrl | VARCHAR(500) | NULL | Link họp trực tuyến |
| Preparation | NVARCHAR(1000) | NULL | Yêu cầu chuẩn bị riêng của buổi |
| Status | VARCHAR(20) | NN, DF `PLANNED`, CK | |

- UQ (SessionId, ClassId) làm đích khóa ngoại kép.
- Thời gian buổi nằm trong [StartDate, EndDate] của lớp (AT-05, kiểm tra ở ứng dụng).
- Một hoạt động `SESSION` có thể có nhiều buổi (buổi chính, buổi bù); không cần cờ phân biệt.

#### 3.22. Enrollments — Ghi danh

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| EnrollmentId | INT IDENTITY | PK | |
| UserId | INT | FK → Users, NN | |
| CourseId | INT | NN | |
| CourseVersionId | INT | NN | FK kép (CourseVersionId, CourseId) → CourseVersions (C-08) |
| ClassId | INT | NULL | FK kép (ClassId, CourseVersionId) → Classes: lớp đúng phiên bản (BR-02) |
| TrainingAssignmentId | INT | FK → TrainingAssignments, NULL | **Nguồn tạo** ghi danh; không dùng tính tiến độ chương trình (C-09) |
| Source | VARCHAR(10) | NN, CK | `ASSIGNED` / `SELF` |
| EnrolledAt | DATETIME2(0) | NN, DF | |
| StartedAt | DATETIME2(0) | NULL | Lần đầu mở học |
| DueDate | DATE | NULL | Hạn cá nhân |
| Status | VARCHAR(20) | NN, DF `NOT_STARTED`, CK | Lý do rút/hủy ghi AuditLogs |
| ProgressPercent | DECIMAL(5,2) | NN, DF 0, CK 0–100 | Giá trị lưu đệm, tính lại từ ActivityProgress (phục vụ NFR-P01) |
| CompletedAt | DATETIME2(0) | NULL | |
| Result | VARCHAR(10) | NULL, CK | `PASSED` / `FAILED` |
| FinalScore | DECIMAL(5,2) | NULL | Điểm tổng nếu khóa có cấu hình |
| FinalizedBy | INT | FK → Users, NULL | QLĐT chốt kết quả (FR04-19); NULL khi hệ thống tự kết thúc *(cập nhật 1.3)* |
| FinalizedAt | DATETIME2(0) | NULL | |

**Ràng buộc:**

- UQ (EnrollmentId, CourseVersionId), UQ (EnrollmentId, ClassId) làm đích khóa ngoại kép.
- **Unique có lọc** (UserId, CourseId) WHERE Status IN (`NOT_STARTED`, `IN_PROGRESS`) — tối đa một ghi danh đang hiệu lực mỗi khóa (BR-15, C-08). Đây là chốt chặn cuối cùng khi đăng ký đồng thời.
- `Source = SELF` ⇒ `TrainingAssignmentId` IS NULL; `ASSIGNED` ⇒ NOT NULL.
- Khóa `BLENDED` ⇒ `ClassId` NOT NULL; `SELF_PACED` ⇒ `ClassId` NULL (BR-02; kiểm tra ở ứng dụng hoặc trigger vì cần đọc Courses).
- `Status = COMPLETED` ⇔ `Result = PASSED` và `CompletedAt` NOT NULL.
- `Status = CLOSED` ⇒ `Result = FAILED` và `FinalizedAt` NOT NULL; `FinalizedBy` NULL nghĩa là hệ thống tự kết thúc *(cập nhật 1.3)*.
- Chỉ mục: (UserId, Status), (ClassId), (CourseVersionId, Status), (DueDate) WHERE Status IN (đang hiệu lực).

**Ghi danh lớp có giới hạn (NFR-P03, AT-06)**, trong một giao dịch:

1. `UPDATE Classes SET EnrolledCount = EnrolledCount + 1 WHERE ClassId = @id AND Status IN ('SCHEDULED','IN_PROGRESS') AND (Capacity IS NULL OR EnrolledCount < Capacity)`.
2. Nếu không có dòng nào được cập nhật → từ chối "lớp đầy/không mở".
3. `INSERT Enrollments`; nếu vi phạm unique có lọc → rollback, báo "đã ghi danh".
4. Khi rút/hủy ghi danh lớp → giảm `EnrolledCount` trong cùng giao dịch.

### Nhóm E — Học tập (4 bảng)

#### 3.23. ActivityProgress — Tiến độ hoạt động

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| EnrollmentId | INT | PK | |
| ActivityId | INT | PK | |
| CourseVersionId | INT | NN | FK kép (EnrollmentId, CourseVersionId) → Enrollments và (ActivityId, CourseVersionId) → LearningActivities: hoạt động thuộc đúng phiên bản đang học (BR-07) |
| Status | VARCHAR(20) | NN, DF `NOT_STARTED`, CK | |
| WatchedSeconds | INT | NULL | Tổng giây đã xem thực tế (không tính tua) |
| LastPositionSec | INT | NULL | Vị trí để tiếp tục xem (FR04-05) |
| ReadConfirmedAt | DATETIME2(0) | NULL | Xác nhận đọc |
| BestScore | DECIMAL(5,2) | NULL | Điểm cao nhất của quiz (PL-01) hoặc điểm bài tập đã chấm gần nhất |
| LastAccessAt | DATETIME2(0) | NULL | |
| CompletedAt | DATETIME2(0) | NULL | |

**Điều kiện chuyển `COMPLETED` theo loại hoạt động:**

| Loại | Điều kiện |
|---|---|
| VIDEO | `WatchedSeconds / VideoDurationSec × 100 ≥ MinWatchPercent` (tỷ lệ xem hiển thị cũng tính theo công thức này) |
| DOCUMENT | `ReadConfirmedAt` NOT NULL nếu `RequireReadConfirm`; ngược lại khi mở |
| QUIZ | `BestScore ≥ PassScore` |
| ASSIGNMENT | Có bài nộp `GRADED` với điểm ≥ `PassScore` |
| SESSION | Có ít nhất một bản ghi Attendances `PRESENT` ở buổi của hoạt động (nếu `RequireAttendance`) |

Trạng thái khóa/mở của hoạt động **không lưu**: tính từ `PrerequisiteActivityId` (FR04-03).

#### 3.24. QuizAttempts — Lần làm bài kiểm tra

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| QuizAttemptId | BIGINT IDENTITY | PK | |
| EnrollmentId | INT | NN | |
| ActivityId | INT | NN | |
| CourseVersionId | INT | NN | FK kép như ActivityProgress |
| AttemptNo | INT | NN | |
| StartedAt | DATETIME2(0) | NN, DF | Hạn nộp = `StartedAt + TimeLimitMinutes`, tính theo giờ máy chủ |
| SubmittedAt | DATETIME2(0) | NULL | |
| AnswersJson | NVARCHAR(MAX) | NULL, CK ISJSON | Ví dụ `[{"questionId":12,"selected":["A"]}]`, lưu cả thứ tự câu đã xáo trộn |
| Score | DECIMAL(5,2) | NULL | Thang 100 (PL-05); đạt khi `Score ≥ PassScore` |
| Status | VARCHAR(20) | NN, DF `IN_PROGRESS`, CK | |

- UQ (EnrollmentId, ActivityId, AttemptNo).
- Chống nộp trùng (NFR-D03): chấm điểm bằng `UPDATE … WHERE QuizAttemptId = @id AND Status = 'IN_PROGRESS'`.
- Không cho tạo lần mới khi `AttemptNo` > `MaxAttempts` hoặc đang có lần `IN_PROGRESS`.

#### 3.25. AssignmentSubmissions — Bài nộp

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| SubmissionId | INT IDENTITY | PK | |
| EnrollmentId | INT | NN | |
| ActivityId | INT | NN | |
| CourseVersionId | INT | NN | FK kép như ActivityProgress |
| SubmissionNo | INT | NN | Lần nộp thứ mấy |
| FilePath | VARCHAR(500) | NN | |
| FileName | NVARCHAR(255) | NN | |
| SubmittedAt | DATETIME2(0) | NN, DF | Nộp muộn = so với hạn tính từ `DueOffsetDays` |
| Status | VARCHAR(20) | NN, DF `SUBMITTED`, CK | |
| Score | DECIMAL(5,2) | NULL, CK 0–100 | (FR04-13, PL-04) |
| Feedback | NVARCHAR(2000) | NULL | Nhận xét |
| GradedBy | INT | FK → Users, NULL | |
| GradedAt | DATETIME2(0) | NULL | |

- UQ (EnrollmentId, ActivityId, SubmissionNo).
- `Status = GRADED` ⇔ `Score`, `GradedBy`, `GradedAt` NOT NULL.
- Chỉ nộp lần > 1 khi `AllowResubmit = 1`. Chấm lại bài đã chấm → ghi AuditLogs (`SUBMISSION_REGRADE`).

#### 3.26. Attendances — Điểm danh

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| SessionId | INT | PK | |
| EnrollmentId | INT | PK | |
| ClassId | INT | NN | FK kép (SessionId, ClassId) → ClassSessions và (EnrollmentId, ClassId) → Enrollments: **học viên phải thuộc lớp của buổi** (BR-08) |
| Status | VARCHAR(20) | NN, CK | |
| Note | NVARCHAR(500) | NULL | |
| RecordedBy | INT | FK → Users, NN | GV của buổi/lớp |
| RecordedAt | DATETIME2(0) | NN, DF | |

### Nhóm F — Diễn đàn (1 bảng)

#### 3.27. ForumPosts — Chủ đề và phản hồi

| Cột | Kiểu | Ràng buộc | Mô tả |
|---|---|---|---|
| PostId | INT IDENTITY | PK | |
| CourseId | INT | FK → Courses, NN | |
| ClassId | INT | FK → Classes, NULL | NULL = diễn đàn chung khóa |
| ParentPostId | INT | FK → ForumPosts, NULL | NULL = chủ đề; khác NULL = phản hồi của chủ đề đó |
| Title | NVARCHAR(250) | NULL | Bắt buộc với chủ đề |
| Content | NVARCHAR(MAX) | NN | Lọc/mã hóa HTML khi hiển thị (NFR-S06) |
| AttachmentPath | VARCHAR(500) | NULL | Tối đa một tệp (PL-07) |
| AttachmentName | NVARCHAR(255) | NULL | |
| IsPinned | BIT | NN, DF 0 | Chỉ chủ đề |
| IsHidden | BIT | NN, DF 0 | Ẩn nội dung vi phạm; người ẩn ghi AuditLogs (`POST_HIDE`) |
| AcceptedReplyId | INT | FK → ForumPosts, NULL | Câu trả lời được chấp nhận (chỉ chủ đề); người chấp nhận ghi AuditLogs (`POST_ACCEPT`) |

**Ràng buộc (C-06):**

- Chủ đề: `ParentPostId` NULL ⇒ `Title` NOT NULL.
- Phản hồi: `ParentPostId` NOT NULL ⇒ `IsPinned = 0`, `AcceptedReplyId` NULL; cha phải là chủ đề (không lồng nhiều cấp); `CourseId`, `ClassId` trùng với chủ đề.
- `AcceptedReplyId` phải là phản hồi có `ParentPostId` = chủ đề này.
- `ClassId` khác NULL ⇒ lớp thuộc `CourseId` (so với `Classes.CourseId`) (BR-12).
- Danh sách chủ đề sắp theo thời điểm phản hồi mới nhất, tính bằng `MAX(CreatedAt)` của các phản hồi.
- Chỉ mục: (CourseId, ClassId, ParentPostId, CreatedAt DESC).

---

## 4. Đối chiếu quy tắc nghiệp vụ với cơ chế bảo đảm

| Quy tắc | Cơ chế trong CSDL | Phần kiểm tra ở ứng dụng |
|---|---|---|
| BR-01 Chỉ phiên bản xuất bản được triển khai | — | Kiểm tra `Status = PUBLISHED` khi tạo lớp, giao học, mở đăng ký |
| BR-02 Self-paced không lớp, Blended có lớp đúng phiên bản | FK kép Enrollments (ClassId, CourseVersionId) → Classes | Đối chiếu `Courses.DeliveryMode` |
| BR-04 Hai loại phân công GV | CK InstructorAssignments; `ClassSessions.InstructorId` | — |
| BR-05 Quyền theo phạm vi | CK `UserRoles.RoleCode` | Kiểm tra UserRoles + InstructorAssignments ở máy chủ cho mọi API |
| BR-06 Chống trùng, không vượt sức chứa | Unique có lọc Enrollments; CK `EnrolledCount ≤ Capacity` | Giao dịch tăng `EnrolledCount` |
| BR-07 Tiến độ/quiz thuộc đúng ghi danh và phiên bản | FK kép qua `CourseVersionId` ở ActivityProgress, QuizAttempts, AssignmentSubmissions | — |
| BR-08 Điểm danh đúng lớp | FK kép qua `ClassId` ở Attendances | — |
| BR-09 Hoàn thành khi đủ điều kiện bắt buộc | CK Status/Result trên Enrollments | Hàm xét hoàn thành chạy sau mỗi cập nhật tiến độ |
| BR-10 Bảo toàn lịch sử phiên bản | Unique có lọc phiên bản `PUBLISHED`; phiên bản tài liệu `APPROVED` bất biến | Chặn sửa phiên bản đã xuất bản |
| BR-11 Quyền tài liệu theo ngữ cảnh | DocumentAccess | Kiểm tra quyền khi tải tệp |
| BR-12 Diễn đàn đúng khóa/lớp | FK ForumPosts → Courses, Classes | Đối chiếu `Classes.CourseId` |
| BR-15 Một ghi danh hiệu lực mỗi khóa | Unique có lọc (UserId, CourseId) | Xử lý T1–T4 khi giao |
| BR-16 Tiến độ chương trình theo nhân viên + khóa | `LearningPathCourses.CourseId`, `AcceptPriorResult` | View `vw_PathProgress` |

---

## 5. View phục vụ báo cáo (không phải bảng)

| View | Nội dung | Phục vụ |
|---|---|---|
| vw_EnrollmentStatus | Ghi danh kèm cờ `IsOverdue` (`DueDate` < hôm nay và đang hiệu lực), phòng ban, chức danh, hình thức | FR06-01, KPI-01, 02, 04 |
| vw_PathProgress | Mỗi dòng giao chương trình × khóa bắt buộc: ghi danh được công nhận (mục 4.4 tài liệu thống nhất), trạng thái đạt, tiến độ %, ngày hoàn thành, cờ quá hạn chương trình | FR04-20, FR06-03, KPI-06 |
| vw_ClassAttendance | Học viên × buổi có yêu cầu điểm danh, trạng thái tham dự | FR06-04, KPI-05 |
| vw_AssessmentResult | Điểm quiz/bài tập theo hoạt động, số lần làm, đạt/không đạt, nộp muộn | FR06-02, KPI-03 |

Quy tắc mẫu số: loại trừ `WITHDRAWN`, `CANCELLED`; khi mẫu số = 0 trả NULL để giao diện hiển thị "Không có dữ liệu" (BR-14).

---

## 6. Thống kê

| Nhóm | Số bảng | Bảng |
|---|:---:|---|
| A. Hệ thống và tổ chức | 6 | Departments, Positions, Users, UserRoles, Notifications, AuditLogs |
| B. Khóa đào tạo và đánh giá | 7 | Categories, Courses, CourseVersions, Modules, LearningActivities, Questions, InstructorAssignments |
| C. Kho tài liệu | 3 | Documents, DocumentVersions, DocumentAccess |
| D. Tổ chức đào tạo | 6 | LearningPaths, LearningPathCourses, TrainingAssignments, Classes, ClassSessions, Enrollments |
| E. Học tập | 4 | ActivityProgress, QuizAttempts, AssignmentSubmissions, Attendances |
| F. Diễn đàn | 1 | ForumPosts |
| **Tổng** | **27** | |

### Thuộc tính đã bỏ so với phiên bản 1.0

| Bảng | Cột đã bỏ | Thay bằng |
|---|---|---|
| Roles (bảng) | — | `UserRoles.RoleCode`, `DocumentAccess.RoleCode` |
| DocumentBookmarks (bảng) | — | Bỏ chức năng lưu yêu thích |
| Users | Phone, AvatarPath | Tối thiểu hóa dữ liệu |
| Categories | SortOrder | Sắp theo tên |
| Courses | ForumLearnerCanPost, ForumAllowAttachment | PL-07 |
| CourseVersions | SubmittedBy, SubmittedAt, ReviewedBy, ReviewedAt | AuditLogs |
| Modules | Description | — |
| LearningActivities | ExternalUrl (gộp vào ContentPath), ShuffleQuestions, ScorePolicy, ShowAnswerPolicy, MaxScore, AllowedFileTypes | PL-01 → PL-06 |
| Questions | Points, Explanation | PL-05 |
| InstructorAssignments | IsActive, RevokedAt | Xóa dòng + AuditLogs |
| Documents | PublishedAt | AuditLogs |
| DocumentVersions | ReviewedBy, ReviewedAt | AuditLogs |
| LearningPaths | Objectives | Description |
| TrainingAssignments | Note | — |
| Classes | DefaultLocation, CancelReason | Địa điểm theo buổi; AuditLogs |
| ClassSessions | IsMakeup | — |
| Enrollments | EndReason | AuditLogs |
| ActivityProgress | ProgressPercent, FirstAccessAt | Tính từ WatchedSeconds; LastAccessAt |
| QuizAttempts | DeadlineAt, IsPassed | Tính từ StartedAt, Score |
| AssignmentSubmissions | IsLate, LearnerNote | Tính từ SubmittedAt |
| ForumPosts | VersionLabel, HiddenBy, HiddenAt, AcceptedBy, AcceptedAt, LastActivityAt | AuditLogs; tính từ phản hồi |
