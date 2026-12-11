# BRAVO LMS — Phạm vi và định hướng phân tích thiết kế hệ thống

**Phiên bản:** 1.0 · **Ngày tổng hợp:** 11/12/2026

> Tài liệu tổng hợp riêng từ cuộc trao đổi hiện tại. Bốn tác nhân là phạm vi người dùng đã xác định; các quyết định về kiến trúc, quy tắc và chức năng dưới đây là phương án thiết kế đã được đề xuất trong cuộc trao đổi. Các chính sách cụ thể chưa được doanh nghiệp xác nhận được ghi nhận là giả định hoặc nội dung cần khảo sát. Ví dụ, tên lớp, lịch học, số liệu, tiêu chí đánh giá đều là dữ liệu minh họa.

## 1. Định hướng sản phẩm

- **Tên đề xuất:** BRAVO Learning Management System (BRAVO LMS).
- **Đối tượng:** Nhân viên nội bộ của Công ty Cổ phần Phần mềm BRAVO.
- **Mô hình:** Corporate LMS hỗ trợ học tập tự chủ (self-paced) và đào tạo kết hợp (blended learning).
- **Trọng tâm:** Chuẩn hóa nội dung đào tạo, số hóa chuyển giao tri thức, theo dõi học tập và đánh giá kết quả.
- **Hai nghiệp vụ nổi bật:** Đào tạo hội nhập (onboarding) và học tập liên tục, cập nhật chuyên môn (continuous learning).
- **Ba trụ cột:** học tập có cấu trúc qua khóa học; tra cứu tri thức qua kho tài liệu; trao đổi chuyên môn qua diễn đàn khóa học.

### 1.1. Bối cảnh và bài toán

Theo tài liệu công khai của BRAVO, doanh nghiệp đã từng tổ chức đào tạo hội nhập, văn hóa, kế toán, phần mềm, ISO, chuyên môn theo phòng ban và seminar cập nhật kiến thức. Đặc thù nhân viên triển khai ERP là cần kết hợp kiến thức sản phẩm, kỹ thuật, nghiệp vụ quản trị doanh nghiệp, tài chính – kế toán và hỗ trợ khách hàng.

| Giả thuyết vấn đề | Giải pháp đề xuất |
|---|---|
| Nội dung hội nhập và chuyên môn có thể phải đào tạo lặp lại | Chuẩn hóa thành khóa học và chương trình có thể tái sử dụng |
| Kiến thức chuyên môn có thể phân tán ở nhiều người | Số hóa học liệu, kho tài liệu dùng chung, diễn đàn hỏi đáp |
| Nhân viên cần cập nhật kiến thức sản phẩm, nghiệp vụ | Cho phép học chủ động, giao các khóa cập nhật |
| Quản lý cần nắm được mức độ tiếp thu | Theo dõi tiến độ, kiểm tra, đánh giá thực hành và hồ sơ học tập |

Các giả thuyết trên cần được khảo sát, không được trình bày như thực trạng đã được kiểm chứng.

### 1.2. Nội dung đào tạo phù hợp

| Nhóm | Ví dụ | Hình thức gợi ý |
|---|---|---|
| Hội nhập | Văn hóa, nội quy, giới thiệu tổ chức | Self-paced |
| Nghiệp vụ | Kế toán, mua hàng, bán hàng, kho | Self-paced hoặc Blended |
| Sản phẩm | Sử dụng và cấu hình phân hệ ERP | Blended |
| Kỹ thuật | SQL, lập trình, xử lý lỗi | Self-paced hoặc Blended |
| Quy trình | ISO, triển khai, hỗ trợ khách hàng | Self-paced |
| Kỹ năng | Giao tiếp, tư vấn, thuyết trình | Blended, có hoạt động thực hành |
| Cập nhật | Tính năng và phiên bản phần mềm mới | Self-paced, seminar |

## 2. Phạm vi tác nhân (chốt 4 tác nhân)

| Tác nhân | Vai trò và chức năng |
|---|---|
| Nhân viên (Employee/Learner) | Khám phá và đăng ký khóa học/lớp; tiếp nhận nhiệm vụ đào tạo; học tập, tham gia buổi học, nộp bài, làm quiz; trao đổi diễn đàn; tra cứu tài liệu, lịch học và kết quả cá nhân |
| Quản trị hệ thống (System Administrator) | Quản lý tài khoản, phòng ban, chức danh, vai trò và phân quyền; cấu hình hệ thống; quản lý lưu trữ, bảo mật, nhật ký hoạt động |
| Quản lý đào tạo (Training Manager) | Quản lý danh mục, khóa học, chương trình, nội dung; kiểm duyệt và xuất bản; phân công học tập, mở lớp và lập lịch; quản lý diễn đàn, thư viện tài liệu; giám sát kết quả và báo cáo |
| Giảng viên (Instructor) | Xây dựng nội dung và học liệu; đề xuất tài liệu; giảng dạy trong lớp được phân công; theo dõi tiến độ; điểm danh, chấm bài; giải đáp và điều hành diễn đàn trong phạm vi phụ trách |

**Nguyên tắc phân quyền:**

- Giảng viên nội bộ vẫn có thể là nhân viên/học viên ở các khóa học khác.
- Một tài khoản có thể có nhiều vai trò: Users – UserRoles – Roles.
- Quyền thao tác của giảng viên được giới hạn theo khóa học/lớp được phụ trách.
- Quản trị hệ thống phụ trách kỹ thuật, không mặc nhiên kiểm duyệt nội dung hoặc thực hiện nghiệp vụ đào tạo.
- Không bổ sung trưởng bộ phận, CEO hoặc ban giám đốc làm tác nhân riêng trong phạm vi hiện tại.
- Quản lý đào tạo có thể tổng hợp và xuất báo cáo phục vụ các bên liên quan bên ngoài hệ thống.

## 3. Phân rã chức năng (BFD)

```mermaid
flowchart TD
    LMS[BRAVO LMS]
    LMS --> F01[01. Quản trị hệ thống]
    LMS --> F02[02. Quản lý khóa học]
    LMS --> F03[03. Quản lý chương trình đào tạo]
    LMS --> F04[04. Tổ chức lớp và ghi danh]
    LMS --> F05[05. Quản lý hoạt động học tập]
    LMS --> F06[06. Kiểm tra và đánh giá]
    LMS --> F07[07. Diễn đàn khóa học]
    LMS --> F08[08. Kho tài liệu]
    LMS --> F09[09. Báo cáo và hồ sơ đào tạo]
    F01 --> A1[Tài khoản, tổ chức, vai trò, phân quyền]
    F02 --> A2[Danh mục, phiên bản, chương, hoạt động, học liệu]
    F03 --> A3[Chương trình, thứ tự, điều kiện, phân công]
    F04 --> A4[Giao học, đăng ký, mở lớp, lịch, ghi danh]
    F05 --> A5[Tự học, tiến độ, tham dự, lịch cá nhân]
    F06 --> A6[Câu hỏi, quiz, bài tập, điểm danh, kết quả]
    F07 --> A7[Chủ đề, phản hồi, điều hành]
    F08 --> A8[Danh mục tài liệu, công bố, phiên bản, tra cứu]
    F09 --> A9[Hồ sơ cá nhân, thống kê, cảnh báo]
```

| Mã | Nhóm chức năng | Nội dung chính |
|---|---|---|
| F01 | Quản trị hệ thống | Quản lý tài khoản, phòng ban, chức danh, vai trò, quyền, cấu hình, nhật ký |
| F02 | Quản lý khóa học | Danh mục, khóa học, phiên bản, chương, hoạt động, học liệu, điều kiện hoàn thành, kiểm duyệt, xuất bản |
| F03 | Quản lý chương trình đào tạo | Tập hợp khóa học theo mục tiêu, thứ tự, điều kiện tiên quyết, giao chương trình, tổng hợp kết quả |
| F04 | Tổ chức lớp và ghi danh | Giao khóa học theo cá nhân hoặc nhóm đối tượng, tự đăng ký, mở lớp, lịch, giảng viên, sức chứa, danh sách học viên |
| F05 | Quản lý hoạt động học tập | Xem video, đọc tài liệu, học theo trình tự, tiếp tục học, ghi nhận tiến độ, lịch học, tham dự lớp |
| F06 | Kiểm tra và đánh giá | Ngân hàng câu hỏi, quiz, làm bài/thi lại, nộp bài thực hành, chấm điểm, điểm danh, công nhận kết quả |
| F07 | Diễn đàn khóa học | Tạo diễn đàn, chủ đề, phản hồi, ghim, đánh dấu giải đáp, kiểm duyệt |
| F08 | Kho tài liệu | Danh mục, tải lên, kiểm duyệt, xuất bản, phân quyền, tìm kiếm, lưu yêu thích, tái sử dụng trong bài học |
| F09 | Báo cáo và hồ sơ đào tạo | Tiến độ cá nhân/lớp/phòng ban, hoàn thành, điểm, quá hạn, hồ sơ học tập, xuất báo cáo |

Thông báo và nhắc học là chức năng hỗ trợ xuyên suốt: giao học, hạn hoàn thành, lịch học, bài tập và phản hồi diễn đàn.

## 4. Mô hình khóa học

### 4.1. Phân biệt các đối tượng

| Đối tượng | Ý nghĩa | Ví dụ |
|---|---|---|
| Course | Định nghĩa khóa học có thể tái sử dụng | Nghiệp vụ quản lý kho trên ERP |
| CourseVersion | Phiên bản nội dung và quy tắc được xuất bản | Phiên bản 1.0 |
| Module | Chương hoặc nhóm nội dung | Kiến thức nền tảng |
| LearningActivity/Lesson | Hoạt động mà học viên cần thực hiện | Video, tài liệu, quiz, bài tập, buổi thực hành |
| LearningPath | Chương trình tập hợp các khóa học hướng đến một mục tiêu | Onboarding nhân viên triển khai |
| Class | Một đợt tổ chức đào tạo cụ thể có lịch, học viên, giảng viên | Lớp ERP-2027-01 |
| ClassSession | Một buổi học theo lịch của lớp | Thực hành 18/03, 09:00–11:00 |
| Enrollment | Lượt một nhân viên tham gia học một phiên bản khóa học | Nhân viên A học bản 1.0 |
| ActivityProgress | Tiến độ của một lượt ghi danh đối với một hoạt động | Video 1 hoàn thành |

**Nguyên tắc:** Khóa học quản lý nội dung; lớp quản lý việc tổ chức theo lịch; ghi danh quản lý quá trình học và kết quả của từng cá nhân.

```mermaid
flowchart TD
    LP[Chương trình đào tạo] --> C[Khóa học]
    C --> V[Phiên bản khóa học]
    V --> M[Chương]
    M --> A[Hoạt động học tập]
    V --> CL[Lớp nếu Blended]
    CL --> S[Buổi học có lịch]
    V --> E[Ghi danh]
    CL -. Ghi danh Blended .-> E
    E --> P[Tiến độ từng hoạt động]
    E --> R[Kết quả học tập]
    A -. Hoạt động đồng bộ .-> S
```

### 4.2. Hình thức đào tạo

| Tiêu chí | Self-paced (e-learning tự học) | Blended |
|---|---|---|
| Phương thức | Học không đồng bộ | Kết hợp không đồng bộ và đồng bộ |
| Nội dung | Video, tài liệu, quiz, bài tập tự học | Nội dung tự học và buổi có giảng viên |
| Mở lớp | Không cần | Bắt buộc theo mô hình đề xuất |
| Lịch học | Cá nhân chủ động | Có lịch buổi đồng bộ |
| Ghi danh | Ghi danh trực tiếp vào khóa học | Ghi danh vào lớp thuộc khóa học |
| Thời hạn | Cá nhân hoặc theo đợt giao học | Theo lớp, có thể có hạn riêng |
| Điểm danh | Không | Có nếu quy định |
| Đánh giá | Tự động hoặc thủ công | Tự động và/hoặc thủ công |
| Giới hạn số người | Thường không | Có thể cấu hình sức chứa |

**Thuật ngữ:** Đồng bộ (synchronous) là học viên và giảng viên cùng tham gia theo lịch, trực tiếp hoặc qua họp trực tuyến. Không đồng bộ (asynchronous) là học viên học vào thời điểm chủ động. Online không đồng nghĩa với không đồng bộ: Zoom có giảng viên vẫn là học đồng bộ. Instructor-led thuần túy là hình thức có thể mở rộng; hai luồng triển khai hiện tại tập trung Self-paced và Blended.

### 4.3. Loại hoạt động học tập

| Loại | Dữ liệu cấu hình | Điều kiện hoàn thành ví dụ |
|---|---|---|
| Video | Tệp/URL nội bộ, thời lượng, tỷ lệ xem yêu cầu | Xem đủ 90% thời lượng |
| Tài liệu | Tệp hoặc phiên bản tài liệu tham chiếu | Xác nhận đã đọc |
| Quiz | Bộ câu hỏi, điểm đạt, thời gian, số lần thi | Đạt 80/100 |
| Bài tập | Đề bài, yêu cầu nộp, thang điểm, hạn | Nộp bài và được chấm đạt |
| Buổi học | Nội dung, thời lượng dự kiến, quy tắc tham dự | Đáp ứng điều kiện điểm danh |
| Khảo sát (tùy chọn) | Biểu mẫu phản hồi | Gửi phản hồi |

Tỷ lệ xem, điểm đạt và yêu cầu điểm danh là thông số có thể cấu hình, không phải chính sách cố định. Xác nhận đọc không đồng nghĩa đã hiểu; ghi nhận thời lượng video không chứng minh tuyệt đối học viên tập trung.

### 4.4. Tạo và xuất bản khóa học

1. Giảng viên hoặc quản lý đào tạo tạo khóa học nháp: mã, tên, danh mục, mô tả, hình ảnh đại diện, mục tiêu, đối tượng và hình thức.
2. Tạo phiên bản, sắp xếp chương và các hoạt động.
3. Cấu hình nội dung; liên kết tài liệu; xây quiz/bài tập; xác định thứ tự, điều kiện tiên quyết và điều kiện hoàn thành.
4. Với Blended, định nghĩa hoạt động có giảng viên và thời lượng dự kiến; chưa cần định ngày, giờ hoặc phòng cụ thể.
5. Cấu hình khả năng tự đăng ký, quy tắc học, thời hạn mặc định nếu có và diễn đàn.
6. Quản lý đào tạo kiểm duyệt, trả lại để điều chỉnh hoặc xuất bản.
7. Sau xuất bản mới được triển khai, giao học hoặc mở lớp.

**Trạng thái đề xuất:** Draft → Pending review → Published → Archived, có thể trả về Draft khi cần chỉnh sửa.

### 4.5. Phiên bản nội dung

- Khi nội dung hoặc quy tắc hoàn thành thay đổi đáng kể, tạo phiên bản mới.
- Lớp và lượt ghi danh tham chiếu phiên bản cụ thể.
- Không sửa theo cách làm mất tính toàn vẹn của phiên bản đã có người học.
- Hồ sơ kết quả lưu chính xác nội dung/phiên bản đã học.
- Khi cập nhật sản phẩm ERP, có thể giao phiên bản mới hoặc khóa cập nhật riêng; chính sách tái học cần khảo sát.

## 5. Quản lý thời gian

Khóa học không mang ngày bắt đầu và kết thúc cố định của từng đợt đào tạo.

| Dữ liệu | Nơi quản lý | Ý nghĩa |
|---|---|---|
| EstimatedDuration | Course hoặc CourseVersion | Tổng thời gian học dự kiến |
| DefaultCompletionDays | CourseVersion hoặc cấu hình triển khai | Số ngày mặc định để hoàn thành, có thể không giới hạn |
| AvailableFrom, AvailableUntil (tùy chọn) | Cấu hình công bố/đăng ký | Khoảng thời gian khả dụng, khác với thời gian học |
| StartDate, EndDate | Classes | Thời gian tổ chức lớp Blended |
| StartTime, EndTime | ClassSessions | Thời gian của từng buổi học |
| EnrolledAt | Enrollments | Ngày ghi danh |
| StartedAt | Enrollments | Ngày bắt đầu học thực tế |
| DueDate | Enrollments | Hạn hoàn thành áp dụng cho người học |
| CompletedAt | Enrollments | Ngày hoàn thành thực tế |

Ví dụ: Khóa SQL có tổng thời lượng 8 giờ và thời hạn mặc định 30 ngày. Nhân viên A ghi danh 01/03 thì hạn có thể là 31/03; nhân viên B ghi danh 15/03 thì hạn có thể là 14/04. Lớp Blended có thể tổ chức 10/03–25/03 với buổi thực hành ngày 18/03. Tất cả mốc thời gian này có vai trò khác nhau.

## 6. Tổ chức và triển khai khóa học

### 6.1. Self-paced

```mermaid
flowchart LR
    A[Khóa đã xuất bản] --> B[Giao học hoặc tự đăng ký]
    B --> C[Ghi danh]
    C --> D[Tự học và lưu tiến độ]
    D --> E[Kiểm tra hoặc bài tập]
    E --> F[Xác nhận kết quả]
```

- Quản lý đào tạo giao khóa học tới cá nhân, phòng ban hoặc chức danh.
- Khóa cho phép tự đăng ký có thể hiện trong danh mục khám phá.
- Tạo Enrollment và gán hạn hoàn thành từ cấu hình giao học/mặc định nếu có.
- Học viên học độc lập, không tạo lớp giả chỉ để quản lý khóa tự học.
- Kết quả được xác định theo điều kiện của phiên bản khóa học.

### 6.2. Blended

```mermaid
flowchart LR
    A[Khóa đã xuất bản] --> B[Mở lớp]
    B --> C[Lập lịch các hoạt động đồng bộ]
    C --> D[Phân công giảng viên và ghi danh]
    D --> E[Tự học và tham dự lớp]
    E --> F[Điểm danh, chấm bài, kiểm tra]
    F --> G[Xác nhận kết quả]
```

- Một khóa có thể mở nhiều lớp, dùng cùng phiên bản nội dung hoặc phiên bản phù hợp.
- Khi mở lớp, xác định mã, tên, phiên bản khóa học, ngày bắt đầu/kết thúc, sức chứa, giảng viên, địa điểm hoặc link họp.
- Lập lịch cho các hoạt động đồng bộ bắt buộc; kiểm tra lịch hợp lệ trong thời gian lớp.
- Ghi danh do quản lý đào tạo phân công hoặc nhân viên tự chọn lớp được phép đăng ký.
- Theo dõi cả tiến độ cá nhân và kết quả điểm danh/bài tập/quiz.
- Khi lớp kết thúc, tổng hợp kết quả; lưu lịch sử.

**Trạng thái lớp đề xuất:** Draft → Scheduled/Open → In progress → Completed; có thể Cancelled.

**Trạng thái ghi danh đề xuất:** Enrolled/Not started → In progress → Completed; trường hợp không đạt, quá hạn, hủy hoặc rút học được quản lý riêng theo chính sách. Nên tách trạng thái tiến độ khỏi kết quả đạt/không đạt. Quá hạn có thể là cờ tính theo DueDate, không nhất thiết là trạng thái loại trừ.

**Quy tắc chưa chốt:** Đăng ký vượt sức chứa, phê duyệt đăng ký, danh sách chờ, rút học, chuyển lớp, xử lý vắng mặt/buổi bù, gia hạn và tái ghi danh. MVP cần ít nhất kiểm tra sức chứa và chống ghi danh trùng trái quy tắc.

### 6.3. Chương trình đào tạo (Learning Path)

- Chương trình là tập hợp nhiều khóa hướng tới một mục tiêu.
- Có thể cấu hình thứ tự, khóa bắt buộc/tùy chọn và điều kiện tiên quyết.
- Có thể giao chương trình theo cá nhân hoặc đối tượng; tạo/gắn các lượt ghi danh phù hợp.
- Với khóa Blended, cần lựa chọn lớp tương ứng khi triển khai.
- Hệ thống tổng hợp tiến độ chương trình dựa trên các khóa bắt buộc đã hoàn thành.
- Chương trình không phải là khung năng lực hay lộ trình nghề nghiệp toàn diện.

**Ví dụ:** Onboarding nhân viên triển khai trong 30 ngày: hội nhập → kế toán cơ bản → tổng quan ERP → thực hành phần mềm → đánh giá.

## 7. Học tập, kiểm tra và hoàn thành

### 7.1. Quy tắc tiến độ

- Lưu tiến độ theo từng Enrollment và LearningActivity, không chỉ lưu một tỷ lệ tổng.
- Tỷ lệ minh họa = số hoạt động bắt buộc đã hoàn thành / tổng số hoạt động bắt buộc × 100%; có thể mở rộng trọng số nếu doanh nghiệp yêu cầu.
- Có thể yêu cầu hoàn thành hoạt động trước để mở khóa hoạt động sau.
- Tách trạng thái hoàn thành bài học, tiến độ khóa học và kết quả đạt/không đạt.
- Khóa có thể yêu cầu kết quả quiz, bài tập và/hoặc buổi thực hành đạt ngưỡng.
- Lưu lịch sử lần thi, bài nộp, điểm và kết quả chốt.

### 7.2. Kiểm tra đánh giá

- Quản lý ngân hàng câu hỏi, các lựa chọn và đáp án.
- Cấu hình quiz: bộ câu hỏi, thang điểm, thời gian, điểm đạt, số lần được làm.
- Tự chấm câu hỏi trắc nghiệm; giảng viên chấm bài tập thực hành.
- Giảng viên điểm danh theo buổi của lớp phụ trách nếu buổi yêu cầu.
- Hệ thống tổng hợp kết quả theo quy tắc khóa học/phiên bản.
- Chính sách thi lại, làm tròn điểm và lựa chọn điểm lấy kết quả cần xác nhận.

### 7.3. Case minh họa Blended

**Khóa:** Nghiệp vụ quản lý kho trên ERP. **Lớp:** ERP-2027-01, 10/03–25/03/2027; giảng viên Nguyễn Minh Anh; 20 học viên (giả lập).

| STT | Hoạt động | Loại | Yêu cầu |
|---|---|---|---|
| 1 | Tổng quan nghiệp vụ quản lý kho | Video | Xem đủ 90% |
| 2 | Quy trình nhập – xuất – tồn | Video | Xem đủ 90% |
| 3 | Tài liệu hướng dẫn nghiệp vụ | PDF | Xác nhận đọc |
| 4 | Thực hành phần mềm | Đồng bộ | 18/03, 09:00–11:00; tham dự theo quy định |
| 5 | Bài tập nghiệp vụ kho | Assignment | Hạn 20/03; đạt ít nhất 70/100 |
| 6 | Kiểm tra cuối khóa | Quiz | 20 câu, 30 phút; đạt 80/100 |

Học viên hoàn thành ba hoạt động đầu có tiến độ minh họa 50%, đủ điều kiện tham dự thực hành theo cấu hình. Giảng viên biết ai chưa hoàn thành lý thuyết để chuẩn bị buổi học. Đây là mô hình lớp học đảo ngược (flipped classroom).

## 8. Giao diện và trải nghiệm người dùng

### 8.1. Nhân viên

Menu đề xuất:

- Tổng quan: nhiệm vụ học, nhắc hạn, thống kê.
- Khóa học của tôi: đã ghi danh/được giao; chưa bắt đầu, đang học, hoàn thành, quá hạn.
- Khám phá khóa học: danh mục được phép đăng ký.
- Chương trình đào tạo: chương trình đã được giao.
- Lịch học: buổi đồng bộ, hạn hoàn thành và hạn nộp bài.
- Kho tài liệu: tìm kiếm, lọc, xem, tải, lưu yêu thích.
- Hồ sơ học tập: lịch sử, kết quả, phiên bản, ngày hoàn thành.

Không tách menu khóa Self-paced và Blended. Sử dụng cùng danh sách, nhãn hình thức và thông tin theo ngữ cảnh.

| Màn hình | Self-paced | Blended |
|---|---|---|
| Thẻ khóa học của tôi | Tiến độ, thời lượng, hạn cá nhân, bài tiếp theo | Tiến độ, thời gian lớp, buổi sắp tới, giảng viên |
| Khám phá | Đăng ký trực tiếp khóa | Chọn lớp có lịch/sức chứa phù hợp |
| Chi tiết học tập | Chương, video, tài liệu, quiz, bài tập | Các nội dung tương tự và thông tin buổi đồng bộ |
| Thảo luận | Diễn đàn khóa học | Diễn đàn khóa học và/hoặc lớp |

Màn chi tiết Blended đặt buổi thực hành ngay trong cấu trúc hoạt động, hiển thị lịch, giảng viên, phòng/link, yêu cầu chuẩn bị và trạng thái tham dự.

### 8.2. Giảng viên

- Khóa học/nội dung được phụ trách.
- Lớp được phân công và thông tin tổ chức.
- Tổng quan lớp: tổng học viên, số đã hoàn thành lý thuyết, đủ điều kiện dự lớp, hoàn thành khóa.
- Tiến độ: tỷ lệ theo học viên và theo hoạt động.
- Điểm danh: theo buổi, có mặt/đi muộn/vắng (theo chính sách).
- Chấm bài: danh sách nộp bài, hạn, điểm, nhận xét.
- Diễn đàn: hỏi đáp, ghim, điều hành thảo luận.
- Đề xuất/cập nhật tài liệu chuyên môn.

### 8.3. Quản lý đào tạo

- Dashboard đào tạo, danh mục/khóa học/phiên bản.
- Kiểm duyệt, xuất bản nội dung khóa học và tài liệu.
- Quản lý chương trình, giao học, lớp, lịch, danh sách học viên.
- Theo dõi tiến độ, đánh giá, quá hạn, diễn đàn và báo cáo.

### 8.4. Quản trị hệ thống

- Quản lý tài khoản, cơ cấu tổ chức, vai trò, quyền.
- Cấu hình hệ thống, chính sách lưu trữ/tệp, nhật ký và bảo mật.

## 9. Diễn đàn khóa học (Course Discussion)

### 9.1. Phạm vi

Diễn đàn phục vụ hỏi đáp bài giảng, chia sẻ tình huống nghiệp vụ, kinh nghiệm và tài liệu; giảng viên giải đáp ngoài buổi học. Đây là trao đổi không đồng bộ.

| Phạm vi | Nội dung | Người tham gia |
|---|---|---|
| Diễn đàn chung khóa học | Câu hỏi chuyên môn, tri thức tích lũy qua nhiều đợt | Người có quyền truy cập khóa học và người phụ trách |
| Diễn đàn riêng lớp | Lịch học, chuẩn bị thực hành, bài tập và vấn đề riêng của lớp | Học viên lớp, giảng viên lớp, quản lý đào tạo |

- Self-paced: diễn đàn chung.
- Blended: có thể bật diễn đàn chung, riêng lớp hoặc cả hai.
- Cấu hình bật/tắt, đối tượng được tạo chủ đề, đính kèm, đánh dấu giải đáp và thông báo.
- Diễn đàn chung có thể tiếp tục hoạt động sau khi lớp kết thúc; diễn đàn riêng lớp có thể chuyển chỉ đọc.
- Chính sách quyền truy cập của học viên đã hoàn thành/rút học cần xác nhận.
- Nên có nhãn phiên bản sản phẩm/khóa học đối với nội dung có thể thay đổi.

### 9.2. Chức năng và quyền

| Chức năng | Nhân viên | Giảng viên | Quản lý đào tạo |
|---|---|---|---|
| Xem, phản hồi | Có quyền truy cập | Trong phạm vi phụ trách | Có |
| Tạo chủ đề | Theo cấu hình | Có | Có |
| Sửa bài viết | Bài của mình | Bài của mình | Bài của mình |
| Đánh dấu đã giải đáp | Chủ câu hỏi | Có thể xác nhận chuyên môn | Có |
| Ghim, ẩn bài vi phạm | Không | Phạm vi phụ trách | Có |
| Cấu hình và đóng diễn đàn | Không | Không mặc định | Có |

Không mở rộng thành mạng xã hội nội bộ, nhắn riêng, gọi trực tuyến hay diễn đàn toàn doanh nghiệp.

### 9.3. Dữ liệu

- Forums: ForumId, CourseId, ClassId (nullable), Name, Status, PostingPolicy.
- ForumTopics: TopicId, ForumId, CreatedBy, Title, Content, IsPinned, Status, CreatedAt, AcceptedReplyId (nếu có).
- ForumReplies: ReplyId, TopicId, CreatedBy, Content, ParentReplyId (nullable), CreatedAt.
- ForumAttachments: AttachmentId, TopicId hoặc ReplyId, FileReference.
- ForumSubscriptions: ForumId, UserId, NotificationEnabled.

ClassId NULL là diễn đàn chung. Nếu có ClassId, lớp phải thuộc CourseId tương ứng; tệp đính kèm phải thuộc đúng một chủ đề hoặc phản hồi. Không để người ngoài phạm vi đọc nội dung qua URL trực tiếp.

## 10. Kho tài liệu dùng chung (Learning Resource Library)

### 10.1. Vai trò và phạm vi

| Kho tài liệu | Học liệu khóa học |
|---|---|
| Tra cứu độc lập theo nhu cầu công việc | Là một phần cấu trúc học tập |
| Theo danh mục, từ khóa, phiên bản | Theo khóa, chương, hoạt động |
| Không bắt buộc ghi danh | Theo quyền truy cập khóa học |
| Không cần tính tiến độ | Có thể là hoạt động bắt buộc |

Kho tài liệu là thư viện tri thức phục vụ học tập/chuyên môn, không phải DMS quản trị văn bản hành chính, ký số, luân chuyển công văn hay phê duyệt đa cấp.

### 10.2. Danh mục minh họa

- Kiến thức sản phẩm: hướng dẫn sử dụng, phân hệ ERP, cập nhật phiên bản.
- Kiến thức nghiệp vụ: tài chính – kế toán, mua – bán, kho, sản xuất.
- Kỹ thuật: SQL, lập trình, xử lý lỗi.
- Quy trình: ISO, triển khai, hỗ trợ khách hàng.
- Kỹ năng và hội nhập: văn hóa, giao tiếp, tư vấn.

### 10.3. Quy trình công bố và sử dụng

1. Giảng viên/quản lý đào tạo tải lên tài liệu, tiêu đề, mô tả, danh mục, từ khóa, phạm vi.
2. Giảng viên gửi kiểm duyệt; quản lý đào tạo duyệt hoặc yêu cầu sửa.
3. Công bố tài liệu theo quyền người dùng/phòng ban/vai trò.
4. Nhân viên tìm kiếm, lọc, xem/tải, lưu yêu thích.
5. Khi cập nhật, tạo phiên bản mới; giữ phiên bản cũ phục vụ lịch sử khóa học.
6. Quản lý đào tạo có thể ngừng công bố tài liệu, không phá vỡ lịch sử khóa học.

Trạng thái đề xuất: Draft, PendingReview, Published, Archived.

### 10.4. Tái sử dụng trong khóa học

Khi tạo hoạt động tài liệu, có thể tải tệp mới dạng học liệu riêng hoặc chọn tài liệu đã công bố trong thư viện. Dùng kho lưu trữ tài nguyên chung, không sao chép cùng tệp nhiều lần.

- Bài học tham chiếu DocumentVersion cụ thể.
- Một phiên bản tài liệu có thể dùng ở nhiều bài học/khóa học.
- Học liệu riêng không tự động được công bố vào thư viện.
- Quyền thư viện và quyền học liệu phải được kiểm tra theo ngữ cảnh; tài liệu hạn chế cần được cấp quyền phù hợp trước khi đưa vào khóa học.

### 10.5. Dữ liệu

- DocumentCategories: CategoryId, ParentId, Name.
- Documents: DocumentId, CategoryId, Title, Description, Visibility, Status, CreatedBy.
- DocumentVersions: VersionId, DocumentId, VersionNumber, FileReference, FileSize, UploadedAt.
- LessonResources (hoặc ActivityResources): ActivityId, DocumentVersionId.
- DocumentBookmarks: UserId, DocumentId.
- DocumentAccess: DocumentId, DepartmentId hoặc RoleId — thiết kế chi tiết cần xác định quy tắc kết hợp quyền.

## 11. Báo cáo và hồ sơ đào tạo

| Báo cáo | Nội dung/Chỉ tiêu | Đối tượng |
|---|---|---|
| Theo dõi khóa học | Đã ghi danh, chưa bắt đầu, đang học, hoàn thành, quá hạn | Quản lý đào tạo |
| Theo dõi lớp | Danh sách học viên, tiến độ, điểm danh, bài nộp, kết quả | Giảng viên, quản lý đào tạo |
| Tiến độ theo hoạt động | Số đã hoàn thành và chưa hoàn thành từng hoạt động | Giảng viên, quản lý đào tạo |
| Kết quả đánh giá | Điểm, số lần thi, tỷ lệ đạt/không đạt | Giảng viên, quản lý đào tạo |
| Đào tạo theo phòng ban | Tiến độ và tỷ lệ hoàn thành theo đối tượng | Quản lý đào tạo |
| Onboarding/chương trình | Số chương trình được giao, hoàn thành từng khóa, quá hạn | Quản lý đào tạo |
| Hồ sơ học tập cá nhân | Khóa, phiên bản, lớp nếu có, ngày học, ngày hoàn thành, kết quả | Nhân viên, quản lý đào tạo |

Định nghĩa KPI đề xuất:
- Tỷ lệ hoàn thành = lượt yêu cầu hoàn thành đã hoàn thành / tổng lượt ghi danh hợp lệ trong tập thống kê.
- Tỷ lệ đạt = số lượt có kết quả đạt / số lượt đã được đánh giá kết quả.
- Tỷ lệ quá hạn chưa hoàn thành = lượt có hạn đã qua và chưa hoàn thành / tổng lượt hợp lệ có hạn.
- Tỷ lệ tham dự = số lượt đáp ứng yêu cầu tham dự / số lượt tham dự được yêu cầu.

Báo cáo phải thống nhất kỳ, đối tượng, phiên bản, trạng thái loại trừ (hủy/rút học) và mẫu số; khi mẫu số bằng 0, hiển thị không có dữ liệu thay vì 0% gây hiểu nhầm.

## 12. Mô hình CSDL logic tổng quan

Đây là danh sách thực thể đề xuất, không phải ERD vật lý đã chốt. Tên bảng có thể thống nhất lại trong thiết kế chi tiết.

| Nhóm | Bảng đề xuất | Thuộc tính/quan hệ nổi bật |
|---|---|---|
| Tổ chức | Departments, Positions, Employees, Users, Roles, UserRoles | Cơ cấu, tài khoản, nhiều vai trò |
| Nội dung | CourseCategories, Courses, CourseVersions, Modules, LearningActivities | Course → Version → Module → Activity |
| Giảng viên | CourseInstructors (nếu cần) | Giảng viên phụ trách nội dung |
| Học liệu | Documents, DocumentVersions, ActivityResources | Tham chiếu phiên bản tệp |
| Chương trình | LearningPaths, LearningPathCourses, PathAssignments | Khóa thuộc chương trình, người được giao |
| Triển khai | CourseAssignments, Enrollments | Giao học, ghi danh, hạn, trạng thái |
| Lớp | Classes, ClassSessions | Lớp tham chiếu Version; buổi tham chiếu hoạt động đồng bộ |
| Tiến độ | ActivityProgress | Enrollment + Activity |
| Điểm danh | Attendances | Session + Enrollment |
| Quiz | Quizzes, Questions, QuestionOptions, QuizQuestions | Câu hỏi, lựa chọn, cấu hình |
| Bài làm quiz | QuizAttempts, AttemptAnswers | Lần làm, câu trả lời, điểm |
| Bài tập | Assignments, AssignmentSubmissions | Cấu hình, bài nộp, điểm và nhận xét |
| Kết quả | CourseResults | Enrollment, kết quả, ngày hoàn thành |
| Diễn đàn | Forums, ForumTopics, ForumReplies, ForumAttachments, ForumSubscriptions | Chung khóa hoặc riêng lớp |
| Thư viện | DocumentCategories, Documents, DocumentVersions, DocumentBookmarks, DocumentAccess | Phân loại, phiên bản, quyền |
| Hỗ trợ | Notifications, AuditLogs | Nhắc học, nhật ký thao tác |

### 12.1. Các bảng cốt lõi

| Bảng | Thuộc tính gợi ý |
|---|---|
| Courses | CourseId, Code, Name, CategoryId, Description, Status |
| CourseVersions | VersionId, CourseId, VersionNumber, DeliveryMode, EstimatedDuration, DefaultCompletionDays, Status |
| Modules | ModuleId, VersionId, Title, SortOrder |
| LearningActivities | ActivityId, ModuleId, ActivityType, IsRequired, SortOrder, EstimatedDuration |
| CourseAssignments | AssignmentId, VersionId, AssignedBy, AssignedAt, DueDate (nếu có) |
| Classes | ClassId, VersionId, Code, StartDate, EndDate, Capacity, Status |
| ClassSessions | SessionId, ClassId, ActivityId, TrainerId, StartTime, EndTime, LocationOrMeetingLink |
| Enrollments | EnrollmentId, EmployeeId, VersionId, ClassId nullable, AssignmentId nullable, EnrolledAt, StartedAt, DueDate, CompletedAt, Status |
| ActivityProgress | EnrollmentId, ActivityId, Progress, Status, CompletedAt |
| Attendances | SessionId, EnrollmentId, AttendanceStatus, RecordedBy, RecordedAt |
| QuizAttempts | AttemptId, EnrollmentId, QuizId, AttemptNumber, Score, SubmittedAt |
| CourseResults | EnrollmentId, Result, Score (nếu có), CompletedAt |

DeliveryMode có thể đặt ở Course nếu cố định; lưu trên CourseVersion nếu cho phép đổi phương thức giữa các phiên bản. Quy tắc phiên bản phải thống nhất.

### 12.2. Ràng buộc chính

- Enrollment cho Self-paced không cần ClassId; Blended phải có ClassId theo phương án hiện tại.
- Class.VersionId phải trùng Enrollment.VersionId khi Enrollment tham chiếu lớp.
- ActivityProgress.ActivityId phải thuộc phiên bản mà Enrollment đang học.
- ClassSession.ActivityId phải thuộc phiên bản của lớp và là hoạt động đồng bộ.
- Attendance chỉ ghi cho Enrollment thuộc Class của Session.
- Chống ghi danh trùng ngoài chính sách tái học; khóa quyền truy cập theo vai trò và phạm vi.
- Phân biệt giao khóa học với ghi danh của từng người; nếu giao theo nhiều đối tượng, cần bảng đối tượng giao hoặc cơ chế ghi danh theo từng người.
- Trạng thái và dữ liệu lịch sử được bảo toàn khi khóa/lớp/tài liệu ngừng công bố; không xóa cứng tùy tiện.

## 13. Phạm vi MVP và ngoài phạm vi

### 13.1. Ưu tiên triển khai

| Mức | Phạm vi |
|---|---|
| Cốt lõi | Quản trị và phân quyền; khóa học, chương/hoạt động, tài liệu/video; ghi danh/giao học; theo dõi tiến độ; quiz; kết quả và báo cáo; chương trình đào tạo |
| Trong phạm vi mở rộng đã đề xuất | Lớp Blended, lịch, điểm danh, bài tập, phiên bản khóa học; diễn đàn khóa/lớp; thư viện tài liệu dùng chung |
| Có thể đơn giản hóa trong MVP | Luồng kiểm duyệt một cấp; diễn đàn chủ đề/phản hồi/ghim/giải đáp; thư viện tìm kiếm và phiên bản cơ bản; quyền theo vai trò/phòng ban; báo cáo cơ bản |

Diễn đàn và kho tài liệu là chức năng thuộc scope đã được người dùng đề xuất/bổ sung; mức triển khai chi tiết có thể chia giai đoạn. Vì Blended đã là hướng thiết kế, tổ chức lớp và lịch là nghiệp vụ bắt buộc nếu MVP triển khai Blended thực sự, không thể chỉ để giao diện minh họa.

### 13.2. Ngoài phạm vi hiện tại

- Lập nhu cầu đào tạo, kế hoạch năm, ngân sách, chi phí đào tạo, cử đi học ngoài và phê duyệt quản trị cấp cao.
- Khung năng lực, đánh giá khoảng cách năng lực, lộ trình nghề nghiệp toàn diện.
- Mua bán khóa học, khách hàng bên ngoài, thanh toán.
- DMS doanh nghiệp, ký số, luân chuyển công văn.
- Mạng xã hội toàn doanh nghiệp, nhắn tin riêng, gọi trực tuyến tích hợp.
- AI đề xuất khóa học, gamification nâng cao, tích hợp HR/ERP hoặc hội nghị trực tuyến sâu.

Các nghiệp vụ quản trị nhu cầu/kế hoạch có thể do ERP/TMS đảm nhận. Tài liệu giới thiệu ERP BRAVO có đề cập chúng, nhưng chưa xác nhận BRAVO đang dùng chức năng này nội bộ.

## 14. Nội dung cần khảo sát hoặc quyết định tiếp

- Hiện trạng hệ thống, luồng tạo/duyệt học liệu, nhu cầu hội nhập và học tập thường xuyên thực tế.
- Quy định chọn đối tượng học, hạn học, tự đăng ký, phê duyệt, sức chứa và danh sách chờ.
- Chính sách hoàn thành video/đọc tài liệu/điểm danh, thi lại, bài tập, điểm đạt, vắng học và bù lớp.
- Phiên bản khóa học, chuyển phiên bản, tái học và công nhận kết quả đã học.
- Phạm vi đăng nhập diễn đàn sau hoàn thành lớp, trách nhiệm chuyên môn và quyền kiểm duyệt.
- Chính sách tài liệu nội bộ nhạy cảm, quyền xem/tải và tái sử dụng.
- Chỉ tiêu báo cáo, cách tính KPI, nhóm đối tượng và chu kỳ thống kê.
- Khả năng bổ sung Instructor-led thuần túy, khảo sát sau đào tạo, tích hợp ERP/HRM và đồng bộ dữ liệu trong tương lai.

## 15. Tài liệu tham khảo công khai đã dùng trong cuộc trao đổi

1. BRAVO, [Nhân sự – nền tảng để 20 năm xây dựng và phát triển doanh nghiệp bền vững](https://www.bravo.com.vn/bravo/hoat-dong-su-kien/nhan-su-nen-tang-de-20-nam-xay-dung-va-phat-trien-ben-vung/): đào tạo nhân viên mới và seminar.
2. BRAVO Focus số 11, [nội san tháng 11/2016](https://www.bravo.com.vn/wp-content/uploads/2022/11/BRAVO_Focus_Out_No11.pdf#page=4): nội dung đào tạo hội nhập và chuyên môn.
3. BRAVO, [Tuyển nhân viên triển khai phần mềm](https://www.bravo.com.vn/bravo-ha-noi/nhan-vien-ky-thuat/): đặc thù công việc triển khai và hỗ trợ nghiệp vụ.
4. BRAVO Focus số 85, [tài liệu giới thiệu chức năng quản lý nhân sự trên ERP](https://www.bravo.com.vn/wp-content/uploads/2023/02/Noi_san_BRAVO_Focus_So_85.pdf#page=9).
5. BRAVO Focus số 74, [tài liệu về nghiệp vụ quản lý đào tạo trên phần mềm BRAVO](https://www.bravo.com.vn/wp-content/uploads/2022/11/Noi_san_BRAVO_Focus_So_74.pdf#page=10).

---

**Kết luận phạm vi:** BRAVO LMS là nền tảng học tập nội bộ với 4 tác nhân, 9 nhóm chức năng; dùng chung mô hình khóa học và hoạt động để triển khai Self-paced/Blended, đồng thời tích hợp chương trình đào tạo, diễn đàn và kho tài liệu nhằm chuẩn hóa, lan tỏa và tái sử dụng tri thức chuyên môn.
