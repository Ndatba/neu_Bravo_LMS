# BRAVO LMS — Thống nhất nghiệp vụ theo phương án CSDL 27 bảng

**Phiên bản:** 1.1  
**Ngày:** 12/12/2026  
**Căn cứ:** `BRAVO-LMS-Scope.md`, `BRAVO-LMS-Dac-Ta-Yeu-Cau.md`, `BRAVO-LMS-Mo-Ta-5-Quy-Trinh.md`.

> Tài liệu ghi nhận những thay đổi về nghiệp vụ khi thu gọn mô hình dữ liệu từ phương án đầy đủ (51 bảng) xuống phương án triển khai **27 bảng**. Nội dung gồm: những gì **không còn hỗ trợ**, những gì **được đơn giản hóa**, những gì **giữ nguyên**, và các mục trong tài liệu đặc tả cần sửa cho khớp. Khi có mâu thuẫn với các tài liệu căn cứ, tài liệu này được ưu tiên ở phạm vi dữ liệu và nghiệp vụ được nêu.
>
> **Thay đổi 1.1:** bỏ bảng `Roles` và `DocumentBookmarks` (29 → 27 bảng); thay 7 tham số cấu hình quiz/bài tập/diễn đàn bằng chính sách cố định (mục 3a); bỏ các cột suy ra được hoặc đã ghi trong AuditLogs (danh sách ở tài liệu đặc tả CSDL, mục 6).

---

## 1. Danh sách 27 bảng đã chốt

| Nhóm | # | Bảng | Ghi chú gộp/thay thế so với bản đầy đủ |
|---|---|---|---|
| Hệ thống, tổ chức | 1 | Departments | — |
| | 2 | Positions | — |
| | 3 | Users | Gộp Employees + Users |
| | 4 | UserRoles | Vai trò lưu bằng **mã cố định** (`RoleCode`); thay Roles, Permissions, RolePermissions |
| | 5 | Notifications | — |
| | 6 | AuditLogs | Kiêm lịch sử kiểm duyệt (thay ContentReviews) và lịch sử thao tác (người duyệt, người ẩn bài, lý do hủy…) |
| Khóa đào tạo, đánh giá | 7 | Categories | Gộp CourseCategories + DocumentCategories |
| | 8 | Courses | Kiêm cấu hình diễn đàn chung |
| | 9 | CourseVersions | Kiêm trạng thái duyệt, phản hồi gần nhất |
| | 10 | Modules | — |
| | 11 | LearningActivities | Gộp Quizzes, Assignments (cấu hình), ActivityPrerequisites, ActivityResources |
| | 12 | Questions | Gộp QuestionOptions, QuizQuestions |
| | 13 | InstructorAssignments | Gộp CourseInstructors + ClassInstructors |
| Kho tài liệu | 14 | Documents | — |
| | 15 | DocumentVersions | Thay StoredFiles cho tài liệu |
| | 16 | DocumentAccess | Giữ nguyên; vai trò lưu bằng `RoleCode` |
| Tổ chức đào tạo | 17 | LearningPaths | — |
| | 18 | LearningPathCourses | — |
| | 19 | TrainingAssignments | Gộp TrainingDeployments, DeploymentTargets, PathEnrollments. Với Giao học, lưu **một dòng cho mỗi nhân viên** (xem mục 4) |
| | 20 | Classes | Kiêm cấu hình diễn đàn lớp |
| | 21 | ClassSessions | — |
| | 22 | Enrollments | Gộp CourseResults |
| Học tập | 23 | ActivityProgress | — |
| | 24 | QuizAttempts | Gộp AttemptAnswers |
| | 25 | AssignmentSubmissions | Giữ nguyên |
| | 26 | Attendances | Giữ nguyên |
| Diễn đàn | 27 | ForumPosts | Gộp Forums, ForumTopics, ForumReplies, ForumAttachments, ForumSubscriptions |

Báo cáo (F06) không có bảng riêng; mọi chỉ tiêu được tính từ dữ liệu nghiệp vụ.

---

## 2. Nghiệp vụ KHÔNG còn hỗ trợ so với phương án ban đầu

| Mã | Nghiệp vụ bị loại | Trước đây | Từ nay | Yêu cầu bị ảnh hưởng |
|---|---|---|---|---|
| X-01 | Tự định nghĩa vai trò/quyền mới | QTH tạo vai trò, tích chọn quyền chi tiết | Chỉ 4 vai trò cố định (NV, GV, QLĐT, QTH); quyền mỗi vai trò cố định trong mã nguồn. QTH chỉ **gán/thu hồi vai trò** cho tài khoản | FR01-08 (một phần) |
| X-02 | Màn hình cấu hình hệ thống | QTH chỉnh loại tệp, giới hạn tải lên, mặc định thông báo trên giao diện | Cấu hình qua tệp cấu hình triển khai, do kỹ thuật thay đổi; không có màn hình | FR01-09 (mức S, hoãn) |
| X-03 | Ngân hàng câu hỏi dùng chung | Câu hỏi thuộc khóa, chọn vào nhiều quiz | Câu hỏi thuộc **từng quiz**; muốn dùng lại phải sao chép. Không rút ngẫu nhiên câu hỏi từ ngân hàng | FR04-08 (một phần) |
| X-04 | Theo dõi/hủy theo dõi diễn đàn | Người dùng chọn nhận thông báo theo diễn đàn | Không có chức năng theo dõi. Thông báo mặc định gửi chủ chủ đề, người đã phản hồi trong chủ đề và GV phụ trách | FR05-04 (phần thông báo theo cấu hình) |
| X-05 | Nhiều diễn đàn trong một khóa/lớp | Bảng Forums cho phép tạo nhiều diễn đàn | Mỗi khóa tối đa **1** diễn đàn chung; mỗi lớp tối đa **1** diễn đàn riêng | FR05-01 |
| X-06 | Lưu trạng thái/ngày hoàn thành chương trình thành bản ghi riêng | PathEnrollments lưu tiến độ, ngày hoàn thành chương trình | Lượt giao chương trình cho từng nhân viên là một dòng TrainingAssignments. Tiến độ chương trình **tính động** theo quy tắc công nhận ở mục 4 (theo nhân viên + khóa đào tạo, không theo nguồn tạo ghi danh); ngày hoàn thành chương trình = ngày hoàn thành muộn nhất trong các ghi danh được công nhận cho khóa bắt buộc | FR04-20, FR06-03, KPI-06 (vẫn đáp ứng, cách tính khác) |
| X-07 | Lưu tài liệu yêu thích | Nhân viên đánh dấu tài liệu để xem lại nhanh | Không có chức năng lưu yêu thích; nhân viên tìm lại tài liệu bằng tìm kiếm/lọc | FR02-15 (phần lưu yêu thích) |
| X-08 | Cấu hình riêng từng quiz/bài tập/diễn đàn | Mỗi quiz chọn cách tính điểm, chính sách hiện đáp án, xáo câu, thang điểm, trọng số câu; mỗi bài tập chọn loại tệp; mỗi khóa chọn quyền đăng bài của học viên | Áp dụng **chính sách cố định** chung cho mọi khóa (mục 3a). Mỗi quiz chỉ còn cấu hình thời gian, số lần làm, điểm đạt | FR04-09, FR05-02, FR05-03 (một phần) |

---

## 3. Nghiệp vụ được ĐƠN GIẢN HÓA (vẫn đáp ứng yêu cầu chính)

| Mã | Nội dung | Quy tắc thống nhất mới | Yêu cầu liên quan |
|---|---|---|---|
| S-01 | Tài khoản và nhân viên | Mỗi nhân viên có đúng **một** bản ghi Users kèm thông tin hồ sơ, gồm ngày vào làm (có thể trống) để nhận ra nhân viên mới *(cập nhật 1.4)*. Nhân viên nghỉ việc → khóa tài khoản, không xóa | FR01-03, FR01-06 |
| S-02 | Danh mục | Danh mục khóa đào tạo và danh mục tài liệu là hai cây riêng trong cùng bảng, phân biệt bằng `CategoryType`; không dùng chéo | FR02-01 |
| S-03 | Lịch sử kiểm duyệt | CourseVersions/Documents chỉ giữ **trạng thái và phản hồi gần nhất**; toàn bộ lịch sử gửi duyệt, yêu cầu sửa, xuất bản tra cứu qua AuditLogs | FR02-07, FR02-08, FR02-12 |
| S-04 | Điều kiện tiên quyết | Mỗi hoạt động có **tối đa 1** hoạt động tiên quyết (cùng phiên bản). Hỗ trợ chuỗi A → B → C; không hỗ trợ điều kiện "B cần cả A1 và A2" | FR02-04, FR04-03 |
| S-05 | Học liệu của hoạt động | Mỗi hoạt động video/tài liệu gắn **1** học liệu: hoặc tệp riêng, hoặc 1 DocumentVersion trong kho. Nhiều tài liệu → tách thành nhiều hoạt động | FR02-05, FR02-16 |
| S-06 | Cấu hình quiz/bài tập | Mỗi hoạt động loại Quiz là một quiz, loại Bài tập là một bài tập; cấu hình (thời gian, điểm đạt, số lượt, thang điểm, hạn) nằm trực tiếp trên hoạt động | FR04-09 |
| S-07 | Phương án trả lời và câu trả lời | Phương án và đáp án lưu dạng JSON trong Questions; câu trả lời từng lần làm lưu dạng JSON trong QuizAttempts. Thống kê chi tiết theo từng phương án chỉ ở mức cơ bản | FR04-08, FR04-10, FR04-11 |
| S-08 | Phân công giảng viên | Một bảng InstructorAssignments; mỗi dòng gắn **đúng một** trong hai: khóa đào tạo (GV nội dung) hoặc lớp (GV lớp). Giữ nguyên BR-04 | FR02-03, FR03-04 |
| S-09 | Đợt triển khai và đối tượng | `Mode` = Giao học hoặc Mở đăng ký, cho một khóa, chương trình hoặc lớp. **Mở đăng ký:** mỗi dòng là một nhóm đối tượng (toàn bộ/phòng ban/chức danh/cá nhân). **Giao học:** nhóm đối tượng được triển khai thành **mỗi nhân viên một dòng** (`TargetType` = Cá nhân), các dòng cùng đợt chung `BatchId` và lưu mô tả đối tượng gốc (ví dụ "Phòng Triển khai") | FR03-02, FR03-05, FR03-09 |
| S-10 | Thời điểm xác định người được giao | Với Giao học, danh sách nhân viên được **chốt tại thời điểm giao** (chính là các dòng ở S-09). Nhân viên chuyển vào phòng ban sau đó **không** tự động được giao; QLĐT giao bổ sung. Ghi danh được tạo hoặc dùng lại theo mục 4 | FR03-02, FR03-09 |
| S-11 | Kết quả khóa đào tạo | Kết quả đạt/không đạt, điểm tổng, người chốt, thời điểm chốt lưu trên Enrollments. Mỗi lượt ghi danh có một kết quả; học lại = lượt ghi danh mới | FR04-17–19, FR06-05 |
| S-12 | Tệp đính kèm | Không có kho tệp chung. Tệp tham chiếu trực tiếp tại bảng sử dụng (hoạt động, phiên bản tài liệu, bài nộp, bài viết diễn đàn). Tái sử dụng không sao chép chỉ áp dụng cho tài liệu trong kho (qua DocumentVersion) | FR02-05, FR02-16 |
| S-13 | Diễn đàn | Chủ đề và phản hồi chung một bảng; mỗi bài viết tối đa **1** tệp đính kèm; bật/tắt, chỉ đọc cấu hình trên Courses/Classes; thao tác ghim/ẩn ghi AuditLogs | FR05-01–07 |


### 3a. Chính sách cố định thay cho tham số cấu hình

| Mã | Chính sách |
|---|---|
| PL-01 | Có nhiều lần làm quiz thì lấy **điểm cao nhất**. Hết lượt mà chưa đạt: điểm đó là kết quả cuối của bài, không công nhận đạt nhưng không chặn phần sau. *(cập nhật 1.3)* |
| PL-02 | Sau khi nộp, học viên thấy điểm và câu đúng/sai của mình; **đáp án đúng** chỉ hiện khi đã Đạt hoặc đã dùng hết số lần làm |
| PL-03 | Thứ tự câu hỏi luôn được xáo trộn ở mỗi lần làm |
| PL-04 | Quiz và bài tập dùng chung thang điểm **0–100** |
| PL-05 | Mọi câu hỏi cùng trọng số; điểm = số câu đúng / tổng số câu × 100; câu nhiều đáp án chỉ tính đúng khi chọn đủ và đúng |
| PL-06 | Loại tệp được nộp/đính kèm theo cấu hình hệ thống chung (cấu hình triển khai) |
| PL-07 | Khi diễn đàn đang mở, mọi thành viên được tạo chủ đề, phản hồi và đính kèm một tệp; GV/QLĐT kiểm soát bằng ẩn bài vi phạm, chuyển chỉ đọc hoặc tắt diễn đàn |

Các thông tin lịch sử (người và thời điểm gửi duyệt/duyệt, người ẩn bài, người chấp nhận câu trả lời, lý do hủy lớp, lý do rút học, thu hồi phân công) **không lưu thành cột** mà tra cứu qua AuditLogs, mở rộng nguyên tắc S-03.

---

## 4. Ghi danh dùng chung và công nhận khóa đào tạo giữa nhiều chương trình

### 4.1. Vấn đề

Một khóa đào tạo có thể nằm trong nhiều chương trình. Ví dụ: chương trình A (Onboarding triển khai) và chương trình B (Nâng cao kỹ thuật) cùng yêu cầu khóa *SQL cơ bản*. Nhân viên E đã có ghi danh SQL do chương trình A tạo ra. Khi E được giao thêm chương trình B:

- Nếu tạo thêm một Enrollment SQL thì vi phạm BR-06 (ghi danh trùng), E phải học lại một nội dung giống hệt, và KPI-01 đếm trùng.
- Nếu không tạo, mà tiến độ chương trình lại tính theo `Enrollment.TrainingAssignmentId`, thì chương trình B không bao giờ thấy khóa SQL hoàn thành.

### 4.2. Nguyên tắc thống nhất

| Mã | Nguyên tắc |
|---|---|
| P-01 | **Ghi danh thuộc về nhân viên và khóa đào tạo, không thuộc về chương trình.** Mỗi Enrollment là một lượt học thật. Nhiều chương trình có thể cùng dùng một Enrollment. |
| P-02 | `Enrollments.TrainingAssignmentId` chỉ ghi **nguồn tạo ra** lượt ghi danh (giao khóa, giao chương trình nào, hoặc NULL nếu tự đăng ký), phục vụ truy vết và báo cáo nguồn. Trường này **không** dùng để tính tiến độ chương trình. |
| P-03 | Lượt giao chương trình cho từng nhân viên là một dòng `TrainingAssignments` (S-09), nên vẫn biết E được giao chương trình B, dù B không tạo ra ghi danh mới nào. |
| P-04 | Tại mỗi thời điểm, một nhân viên có **tối đa một Enrollment đang hiệu lực** (Chưa bắt đầu/Đang học) cho cùng một khóa đào tạo, bất kể nguồn. |

### 4.3. Xử lý khi giao chương trình (hoặc giao khóa) cho một nhân viên

Với **mỗi khóa trong chương trình**, hệ thống xét các ghi danh hiện có của nhân viên cho **cùng `CourseId`** (mọi phiên bản):

| Tình huống của nhân viên | Xử lý | Chương trình mới |
|---|---|---|
| T1. Chưa có ghi danh nào | Tạo Enrollment mới, `TrainingAssignmentId` = lượt giao hiện tại; Blended thì chọn lớp | Tính theo ghi danh mới |
| T2. Có ghi danh **đang hiệu lực** (từ chương trình khác, giao lẻ hoặc tự đăng ký) | **Không tạo mới**, dùng chung ghi danh đó; giữ nguyên phiên bản, lớp và hạn | Công nhận khi ghi danh đó hoàn thành và đạt |
| T3. Đã **hoàn thành và Đạt** trước đó | Không tạo mới | Công nhận ngay nếu `LearningPathCourses.AcceptPriorResult` = Có (mặc định); nếu = Không, xử lý như T1 |
| T4. Đã kết thúc nhưng **Không đạt**, hoặc đã **hủy/rút** | Tạo Enrollment mới (học lại), theo quy tắc "học lại = lượt ghi danh mới" (S-11) | Tính theo ghi danh mới |

Màn hình xác nhận giao học hiển thị trước các nhân viên rơi vào T2, T3 để QLĐT biết sẽ không phát sinh ghi danh mới.

### 4.4. Quy tắc tính tiến độ chương trình

Một khóa bắt buộc của chương trình P được coi là **đạt trong P** đối với nhân viên E khi tồn tại một Enrollment của E thỏa mãn đồng thời:

1. Cùng `CourseId` với khóa trong `LearningPathCourses` (mọi phiên bản đã xuất bản đều được chấp nhận).
2. Kết quả **Đạt** và có `CompletedAt`.
3. Không ở trạng thái hủy/rút.
4. Nếu `AcceptPriorResult` = Không: `EnrolledAt` ≥ thời điểm giao chương trình P cho E.

Từ đó:

- **Tiến độ chương trình** = số khóa bắt buộc đạt trong P / tổng số khóa bắt buộc của P.
- **Hoàn thành chương trình** khi mọi khóa bắt buộc đều đạt trong P; ngày hoàn thành = `CompletedAt` muộn nhất trong các ghi danh được công nhận.
- Nếu có nhiều ghi danh thỏa mãn, lấy ghi danh hoàn thành **sớm nhất** sau mốc áp dụng, để kết quả ổn định.

### 4.5. Thời hạn khi dùng chung ghi danh

- Ghi danh **giữ nguyên `DueDate`** của nguồn tạo ra nó; giao chương trình sau không tự động đổi hạn.
- **Quá hạn khóa** (báo cáo khóa đào tạo, KPI-04) tính theo `Enrollments.DueDate`.
- **Quá hạn chương trình** (báo cáo chương trình) tính theo hạn của dòng `TrainingAssignments` giao chương trình đó, so với ngày hoàn thành được công nhận.
- Nếu hạn của chương trình mới sớm hơn hạn ghi danh đang dùng chung, hệ thống cảnh báo khi giao; QLĐT có thể chủ động rút ngắn `DueDate` của ghi danh.

### 4.6. Ảnh hưởng tới báo cáo

| Báo cáo/KPI | Cách đếm |
|---|---|
| KPI-01, KPI-02, KPI-03, KPI-04 | Theo Enrollment, nên một lượt học SQL **chỉ đếm một lần** dù phục vụ hai chương trình |
| KPI-06, báo cáo chương trình | Theo dòng giao chương trình; mỗi chương trình tính độc lập theo mục 4.4 |
| Hồ sơ cá nhân | Hiển thị mỗi ghi danh một lần, kèm danh sách chương trình đang công nhận ghi danh đó |
| Chi tiết chương trình | Khóa được công nhận từ nguồn khác có nhãn "Công nhận từ ghi danh khác" |

### 4.7. Phần vẫn cần doanh nghiệp xác nhận

Các giá trị mặc định dưới đây là đề xuất thiết kế, không phải chính sách đã được BRAVO xác nhận:

- Có giới hạn thời hiệu công nhận kết quả cũ hay không (ví dụ chỉ công nhận trong 12 tháng). Nếu cần, bổ sung cột `RecognitionValidMonths` vào `LearningPathCourses`.
- Có bắt buộc học lại khi khóa đã có phiên bản mới (ví dụ ERP thay đổi lớn) hay không. Nếu cần, bổ sung cột phiên bản tối thiểu vào `LearningPathCourses`.

Cả hai đều chỉ là thêm cột, vẫn giữ phạm vi 27 bảng.

---

## 5. Nghiệp vụ GIỮ NGUYÊN như đặc tả

- 4 tác nhân; một tài khoản nhiều vai trò; quyền GV giới hạn theo khóa/lớp phụ trách (BR-05, BR12).
- Course → CourseVersion → Module → LearningActivity; trạng thái Nháp → Chờ duyệt → Đã xuất bản → Ngừng công bố (AD01).
- Self-paced ghi danh thẳng vào phiên bản, **không tạo lớp giả**; Blended bắt buộc qua lớp đúng phiên bản (BR-02).
- Hai loại phân công GV: nội dung khóa và lớp/buổi học (BR-04).
- Lớp nhiều buổi; buổi thuộc khoảng thời gian lớp; buổi bù/nhiều buổi cho một hoạt động **vẫn lưu được** (nhờ giữ Attendances theo buổi).
- Điểm danh chỉ cho học viên thuộc lớp của buổi (BR-08).
- Lưu **mọi lần nộp bài** và **mọi lần làm quiz**; phân biệt chờ chấm / đã chấm (giữ AssignmentSubmissions, QuizAttempts).
- Phân quyền tài liệu theo toàn nội bộ, **nhiều phòng ban**, **vai trò** (giữ DocumentAccess); kiểm tra quyền kể cả qua URL trực tiếp.
- Chống ghi danh trùng, không vượt sức chứa khi đăng ký đồng thời (BR-06).
- Tách tiến độ hoạt động, trạng thái khóa và kết quả đạt/không đạt (BR-09).
- Bảo toàn lịch sử khi tạo phiên bản mới hoặc ngừng công bố (BR-10).
- Diễn đàn chung khóa và riêng lớp; chỉ đọc sau khi lớp kết thúc (BR-12).
- Toàn bộ KPI-01 → KPI-06 và báo cáo F06.

---

## 6. Ràng buộc dữ liệu bắt buộc phát sinh do gộp bảng

| Mã | Ràng buộc | Lý do |
|---|---|---|
| C-01 | `InstructorAssignments`: đúng một trong `CourseId`, `ClassId` khác NULL | Thay cho hai bảng riêng |
| C-02 | `LearningActivities.PrerequisiteActivityId` phải thuộc cùng phiên bản và không tạo vòng lặp (kiểm tra ở tầng ứng dụng) | Thay ActivityPrerequisites |
| C-03 | `LearningActivities`: các cột cấu hình quiz chỉ có giá trị khi loại = Quiz; cột bài tập chỉ khi loại = Bài tập; `DocumentVersionId` và tệp riêng không đồng thời có giá trị | Gộp nhiều bảng cấu hình |
| C-04 | `TrainingAssignments`: đúng một trong `CourseVersionId`, `LearningPathId`, `ClassId`; `TargetId` phù hợp `TargetType`; `Mode` = Giao học thì `TargetType` = Cá nhân. Không có hai dòng Giao học còn hiệu lực cho cùng nhân viên và cùng chương trình | Gộp đợt triển khai, đối tượng và lượt giao chương trình |
| C-08 | `Enrollments` có cột `CourseId` (đồng bộ với `CourseVersionId`, kiểm tra cùng khóa) và **unique index có lọc** trên (`UserId`, `CourseId`) với trạng thái Chưa bắt đầu/Đang học | Bảo đảm P-04, chống ghi danh trùng kể cả khi đăng ký đồng thời |
| C-09 | `Enrollments.TrainingAssignmentId` (nullable) chỉ là nguồn tạo; không dùng để tính tiến độ chương trình | P-02 |
| C-10 | `LearningPathCourses` có cột `AcceptPriorResult` (mặc định Có) | Quy tắc T3 và mục 4.4 |
| C-05 | `Enrollments`: các cột kết quả chỉ có giá trị khi đã xét/chốt kết quả | Gộp CourseResults |
| C-06 | `ForumPosts`: chủ đề có `ParentPostId` NULL và có tiêu đề; phản hồi phải cùng `CourseId`/`ClassId` với chủ đề; `AcceptedReplyId` phải là phản hồi thuộc chủ đề đó | Gộp 5 bảng diễn đàn |
| C-07 | `Categories`: danh mục cha phải cùng `CategoryType` | Gộp hai loại danh mục |

---

## 7. Các mục cần sửa trong tài liệu đặc tả

| Tài liệu | Mục | Sửa thành |
|---|---|---|
| Đặc tả yêu cầu | FR01-08 | "Gán/thu hồi các vai trò cố định cho tài khoản; kiểm tra phạm vi nghiệp vụ" |
| Đặc tả yêu cầu | FR01-09 | Ghi chú: thực hiện qua cấu hình triển khai, không có giao diện trong phạm vi hiện tại |
| Đặc tả yêu cầu | FR02-04 | Bổ sung: mỗi hoạt động tối đa một hoạt động tiên quyết |
| Đặc tả yêu cầu | FR02-05, FR02-16 | Bổ sung: mỗi hoạt động gắn một học liệu |
| Đặc tả yêu cầu | FR04-08 | Đổi "Ngân hàng câu hỏi" thành "Quản lý câu hỏi của bài kiểm tra" |
| Đặc tả yêu cầu | FR05-01, FR05-04 | Mỗi khóa/lớp một diễn đàn; thông báo theo quy tắc mặc định, không có theo dõi |
| Đặc tả yêu cầu | FR03-09 | Bổ sung: khi giao khóa/chương trình, dùng chung ghi danh đang hiệu lực hoặc đã đạt theo mục 4.3; không tạo ghi danh trùng |
| Đặc tả yêu cầu | FR04-20 | Bổ sung: tiến độ chương trình tính theo quy tắc công nhận mục 4.4 (theo nhân viên + khóa đào tạo), không theo nguồn tạo ghi danh |
| Đặc tả yêu cầu | FR06-01, FR06-03 | Bổ sung cách đếm ở mục 4.6: quá hạn khóa theo ghi danh, quá hạn chương trình theo lượt giao chương trình |
| Mô tả 5 quy trình | AD02 bước 9–10, AD02-A5 | Bổ sung: kiểm tra ghi danh hiện có của nhân viên cho cùng khóa (T1–T4) trước khi tạo ghi danh |
| Đặc tả yêu cầu | Mục 1.4 Ngoài phạm vi | Thêm X-01 → X-05, X-07, X-08 |
| Đặc tả yêu cầu | FR02-15 | Bỏ phần lưu yêu thích *(1.2)* |
| Đặc tả yêu cầu | FR04-09, FR04-10, FR05-02, FR05-03 | Thay tham số cấu hình bằng chính sách PL-01 → PL-07 *(1.2)* |
| Đặc tả yêu cầu | FR01-08, ma trận phân quyền | Vai trò là mã cố định, không có danh mục vai trò *(1.2)* |
| Mô tả 5 quy trình | AD02 mục 3.6, 3.7 | Bổ sung S-09, S-10; thay bảng gợi ý `CourseAssignments`, `PathAssignments` bằng `TrainingAssignments` |
| Mô tả 5 quy trình | AD04 5.7, AD05 6.8 | Thay `CourseResults` bằng cột kết quả trên `Enrollments`; bỏ `AttemptAnswers`, `Quizzes`, `Assignments` (cấu hình nằm trong `LearningActivities`) |
| Mô tả 5 quy trình | AD01 2.7 | Thay `CourseInstructors` bằng `InstructorAssignments`; lịch sử kiểm duyệt ghi `AuditLogs` |

---

## 8. Hướng mở rộng khi cần khôi phục

Các nghiệp vụ ở mục 2 và 3 có thể bổ sung sau mà không phá vỡ cấu trúc 27 bảng:

| Nhu cầu tương lai | Bảng bổ sung |
|---|---|
| Quyền chi tiết cấu hình được | Roles, Permissions, RolePermissions |
| Cấu hình hệ thống trên giao diện | SystemSettings |
| Ngân hàng câu hỏi dùng chung | QuizQuestions (Questions chuyển sang thuộc khóa đào tạo) |
| Nhiều tiên quyết / nhiều học liệu cho một hoạt động | ActivityPrerequisites, ActivityResources |
| Lưu trữ trạng thái chương trình chính thức | PathEnrollments |
| Theo dõi diễn đàn, nhiều tệp đính kèm | ForumSubscriptions, ForumAttachments |
| Lưu tài liệu yêu thích | DocumentBookmarks |
| Cấu hình riêng từng quiz/bài tập/diễn đàn | Thêm lại cột cấu hình vào LearningActivities, Questions, Courses |

---

**Kết luận:** Phương án 27 bảng giữ nguyên toàn bộ 5 quy trình AD01–AD05, các quy tắc BR trọng yếu và các KPI. Trường hợp một khóa thuộc nhiều chương trình được giải quyết bằng nguyên tắc ghi danh thuộc về nhân viên và khóa đào tạo, dùng chung giữa các chương trình, và tính tiến độ chương trình theo quy tắc công nhận (mục 4). Phần bị loại chỉ gồm cấu hình quyền chi tiết, màn hình cấu hình hệ thống, ngân hàng câu hỏi dùng chung, theo dõi diễn đàn, nhiều diễn đàn trong một khóa/lớp, lưu tài liệu yêu thích và cấu hình riêng từng quiz/bài tập/diễn đàn (thay bằng chính sách cố định). Các giới hạn này được ghi nhận là phạm vi triển khai hiện tại và có hướng mở rộng rõ ràng.
