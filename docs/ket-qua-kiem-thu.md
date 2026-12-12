# BRAVO LMS — Kết quả kiểm thử (Sprint 12 và E2E, 12/12/2026)

> Môi trường: Windows 11, SQL Server 2022 Express, .NET 8, API và máy phát tải cùng một máy. Các ngưỡng hiệu năng, RPO/RTO là **đề xuất** trong đặc tả, không phải cam kết đã được BRAVO xác nhận.

## 1. Tổng hợp

| Hạng mục | Kết quả |
|---|---|
| Test tự động backend (`dotnet test backend/BravoLms.sln`) | **235/235 đạt** (đơn vị + tích hợp trên SQL Server thật) |
| Kịch bản nghiệm thu AT-01 → AT-15 | **15/15 đạt** (mục 2): 14 bằng test tự động, AT-14 bằng thử khôi phục thủ công |
| Tự kiểm tra bảo mật | Đạt (mục 3); sửa 2 điểm, bổ sung 4 lớp bảo vệ |
| Thử sao lưu/khôi phục | Đạt (mục 4) |
| Tải 100 người đồng thời (NFR-P01) | Đạt, p95 366 ms (mục 5) |
| E2E tự động trên trình duyệt (Playwright) | **5/5 quy trình đạt**, chạy lặp 5 lần liên tiếp: 25/25 (mục 6) |

## 2. Kịch bản nghiệm thu

| Mã | Nội dung | Kết quả | Minh chứng (`backend/BravoLms.Tests`) |
|---|---|---|---|
| AT-01 | Tạo khóa Nháp, GV soạn, gửi duyệt | Đạt | `ReviewFlowTests.Full_review_flow`, `CourseAuthoringTests.Instructor_builds_course_structure` |
| AT-02 | Trả về, sửa, gửi lại, xuất bản | Đạt | `ReviewFlowTests.Full_review_flow` |
| AT-03 | Chặn khóa chưa xuất bản, Blended thiếu buổi học | Đạt | `TrainingSetupTests.Class_cannot_open_from_self_paced_or_unpublished_version`, `ContentRulesTests` |
| AT-04 | Giao khóa Self-paced, không gắn lớp, NV thấy nhiệm vụ | Đạt | `AssignmentTests.S6_demo_assign_path_to_department_recognizes_and_shares_sql`, `LearningTests.Tasks_withdrawn_enrollment_and_role_checks` |
| AT-05 | Buổi học ngoài thời gian lớp bị chặn | Đạt | `TrainingSetupTests.S5_demo_open_class_schedule_three_sessions_and_assign_instructors` |
| AT-06 | Nhiều NV đăng ký đồng thời | Đạt | `LearningTests.Fifty_employees_register_concurrently_for_class_with_five_seats`: 50 người, 5 chỗ → đúng 5 ghi danh |
| AT-07 | Tạm dừng rồi học tiếp | Đạt | `LearningTests.S7_demo_register_self_paced_then_learn_video_and_document` |
| AT-08 | Chưa đủ tiên quyết, chưa đạt quiz | Đạt | `AssessmentTests.S8_demo_quiz_fail_then_pass_completes_course`, `LearningRulesTests` |
| AT-09 | Vắng mặt hoặc bài chưa đạt trong Blended | Đạt | `BlendedTests.S9_demo_attendance_completes_blended_and_manager_finalizes_class`, `AssessmentTests.Assignment_submit_grade_by_scoped_instructor_and_resubmit` |
| AT-10 | GV ngoài phạm vi | Đạt | `BlendedTests` (điểm danh), `AssessmentTests` (bài nộp), `CourseAuthoringTests.Other_instructor_is_blocked` (học liệu) |
| AT-11 | Phiên bản mới không đổi lịch sử cũ | Đạt | `DocumentLibraryTests.Document_versions_keep_history`, `CourseAuthoringTests.Published_version_is_read_only` |
| AT-12 | Diễn đàn lớp khác, tài liệu ngoài quyền | Đạt | `ForumTests.S10_demo_class_forum_members_only_reply_accept_pin_hide`, `DocumentLibraryTests.Restricted_document_flow`, `SecurityTests.Changing_ids_does_not_expose_other_peoples_data` |
| AT-13 | Báo cáo khớp bộ dữ liệu kỳ vọng và tệp xuất | Đạt | `ReportTests.S11_reports_match_expected_dataset_and_export_same_numbers` |
| AT-14 | Khôi phục từ bản sao lưu | Đạt | Thử thủ công bằng `deploy/backup.ps1`, `restore.ps1`, `verify-restore.ps1` (mục 4) |
| AT-15 | Khóa dùng chung hai chương trình | Đạt | `BlendedTests.Path_progress_counts_shared_sql_enrollment_for_both_programs` |

## 3. Tự kiểm tra bảo mật

Minh chứng là `SecurityTests`, `FileSignatureTests` nếu không ghi khác.

| Yêu cầu | Cách thử | Kết quả |
|---|---|---|
| NFR-S03 | Quét **toàn bộ** endpoint `/api` khi chưa đăng nhập | Mọi endpoint trả 401, trừ 3 endpoint công khai có chủ ý (`auth/csrf`, `auth/login`, `health`) |
| NFR-S03 | NV gọi toàn bộ endpoint dành cho vai trò khác | Tất cả trả 403 |
| NFR-S04 | NV sửa ID trên URL: ghi danh, quiz, bài nộp, hồ sơ, lớp, diễn đàn, tài liệu, tệp, thông báo của người khác (14 yêu cầu) | Tất cả 403/404, không lộ tên hay nội dung; chính chủ vẫn mở được |
| NFR-S06 | Đăng bài diễn đàn có `<script>` và `<img onerror>` | Lưu nguyên văn, trả về JSON, giao diện hiện thành chữ |
| NFR-S06 | Trên trình duyệt, cố chèn script nội tuyến vào trang | CSP chặn cả hai cách; PDF, video và xem thử blob vẫn hoạt động |
| NFR-S06 | Tìm kiếm với `' OR 1=1 --`, `DROP TABLE`, `%`, `_`, `[a-z]` | Coi là chữ thường, không trả thừa dữ liệu |
| NFR-S07 | Tải `.exe` đổi đuôi thành từng loại tệp được phép | 400 `FILE_CONTENT_INVALID` |
| NFR-S07 | Tên tệp `../../../evil.pdf` | Lưu bằng tên ngẫu nhiên trong thư mục học liệu |
| NFR-S08 | Có cookie phiên nhưng thiếu token CSRF | 400 `ANTIFORGERY`, dữ liệu không đổi |
| NFR-S09 | Đăng nhập sai với tài khoản có và không tồn tại | Cùng một thông báo; sai 5 lần thì khóa 15 phút (`AccountRulesTests`) |
| NFR-S05 | Bản Production: gọi HTTP | Chuyển 307 sang HTTPS; Swagger không truy cập được |
| NFR-S11 | Tài khoản CSDL của ứng dụng thử sửa/xóa `AuditLogs`, tạo/xóa bảng, tự nâng quyền | SQL Server từ chối tất cả; đọc view và ghi nghiệp vụ bình thường |

**Đã sửa:** tệp đổi đuôi trước đây chỉ bị kiểm tra theo đuôi; đường dẫn `/api/...` không tồn tại trước đây trả trang giao diện (200), nay trả 404.
**Bổ sung:** CSP và các header bảo mật; ẩn tên máy chủ web; khóa phiên lưu cố định (mã hóa DPAPI); vai trò CSDL quyền tối thiểu.

**Giới hạn:** đây là tự kiểm tra, không phải kiểm thử xâm nhập độc lập. Kiểm tra tệp chỉ xét vài byte đầu, không quét mã độc; nếu dùng thật nên bật phần mềm diệt virus cho thư mục học liệu. Quyền CSDL tối thiểu đã thử bằng các câu lệnh đại diện, chưa chạy cả ứng dụng dưới tài khoản đó.

## 4. Thử sao lưu và khôi phục (AT-14, NFR-R02, NFR-R03)

| Bước | Kết quả |
|---|---|
| Sao lưu `BravoLms27_Dev` + học liệu | `.bak` 14,8 MB, `RESTORE VERIFYONLY` hợp lệ; 6 tệp (2,5 MB) |
| Khôi phục sang CSDL tạm | 0,5 giây |
| `DBCC CHECKDB` | Không có lỗi |
| Số dòng 28 bảng (27 bảng + lịch sử migration) | 224 dòng, khớp từng bảng với CSDL gốc |
| Tệp học liệu | 6/6 tệp có ở bản gốc đều được khôi phục |
| Khôi phục đè lên CSDL đã tồn tại | Bị từ chối như thiết kế |

CSDL dữ liệu mẫu nhắc tới 2 video (`seed/kho-nghiep-vu.mp4`, `seed/sql-truy-van.mp4`) **vốn không có tệp**, trước cả khi sao lưu. Trước khi demo cần thay bằng video thật.
Dữ liệu thử nhỏ nên thời gian trên không dùng để suy ra RTO thực tế.

Cài mới cũng đã thử: CSDL trống → `migrate` → `create-admin` → chỉ có đúng 1 tài khoản QTH, không có dữ liệu mẫu.

## 5. Hiệu năng

`tests/k6/tai-100-nguoi.mjs` — bản Production qua HTTPS, dữ liệu mẫu nhỏ, 100 phiên dùng chung 5 tài khoản mẫu, mỗi phiên nghỉ 0,5–2 giây giữa các yêu cầu, chạy 60 giây.

| Chỉ số | Kết quả | Ngưỡng đề xuất |
|---|---|---|
| Yêu cầu | 4.576 (76/giây), 0 lỗi | — |
| p50 / p95 / p99 | 18 / **366** / 834 ms | p95 ≤ 2.000 ms |
| Chậm nhất theo p95 | `reports/dashboard` 650 ms | ≤ 5.000 ms (NFR-P02) |
| 100 người đăng nhập cùng một lúc | p95 2.015 ms | Ngoài phạm vi NFR-P01 (băm mật khẩu cố ý tốn CPU) |

**Giới hạn:** dữ liệu nhỏ nên chưa chứng minh được hiệu năng với 10.000 lượt ghi danh (NFR-P02, NFR-P05). Ở Sprint 11, xuất chi tiết 10.000 dòng có lúc quá thời gian 30 giây khi chạy chung với test khác; **chưa xác định nguyên nhân gốc**.

## 6. E2E trên trình duyệt (Playwright)

`npm run e2e` trong `frontend` — Chrome thật, bản giao diện đã build do API phục vụ (có CSP), CSDL riêng `BravoLms27_E2E`, các kịch bản chạy lần lượt (máy 16 GB chạy song song thì thiếu bộ nhớ). Dữ liệu nền (tài khoản, khóa có sẵn) tạo qua API; các bước của quy trình thao tác trên giao diện.

| Quy trình | Kịch bản (`frontend/e2e`) | Kết quả |
|---|---|---|
| AD01 | `ad01-xay-dung-khoa-hoc`: tạo khóa, phân công GV, soạn nội dung, gửi duyệt, xuất bản | Đạt 5/5 lần |
| AD02 | `ad02-to-chuc-phan-cong`: mở lớp, phân công GV, lập lịch, giao học | Đạt 5/5 lần |
| AD03 | `ad03-dang-ky-khoa-hoc`: mở đăng ký, nhân viên tự đăng ký | Đạt 5/5 lần |
| AD04 | `ad04-hoc-self-paced`: video, xác nhận đọc, quiz chưa đạt rồi đạt, hoàn thành khóa | Đạt 5/5 lần |
| AD05 | `ad05-hoc-blended`: điểm danh, nộp và chấm bài, chốt kết quả lớp | Đạt 5/5 lần |
| Điều hướng | `dieu-huong`: chuyển vai trò, các màn của QLĐT | Đạt (bổ sung sau) |
| Báo cáo QLĐT | `qldt-bao-cao`: hàng việc, bộ lọc, xuất Excel và PDF, diễn đàn, hồ sơ | Đạt (bổ sung sau) |

**Lỗi sản phẩm E2E phát hiện, đã sửa:**

| Lỗi | Ảnh hưởng | Cách sửa |
|---|---|---|
| Trang học gửi nhiều yêu cầu ghi tiến độ cùng lúc thì có yêu cầu bị từ chối (409) | Người học gặp báo lỗi khi mở hoặc xác nhận đọc | Khóa dòng ghi danh, các lần ghi của một người học xếp hàng; có test tích hợp tái hiện |
| Hết video, trình duyệt gửi hai nhịp gần như đồng thời; nhịp tới sai thứ tự làm mất đoạn vừa xem | Xem hết video ngắn nhưng vẫn chưa hoàn thành | Giao diện gửi nhịp lần lượt, bỏ nhịp trùng |
| Danh sách giảng viên để phân công bị cắt ở 50 người | Công ty có trên 50 GV thì không chọn được người phía sau | Trả đủ danh sách; có test tích hợp |
| Câu nhiều lựa chọn: bấm ngay khi câu vừa hiện thì ô có dấu tích nhưng hệ thống không ghi nhận | Có thể mất câu trả lời | Ô chọn lấy trạng thái trực tiếp từ câu trả lời đang lưu |
| Ô "Danh mục" không gắn với nhãn | Trình đọc màn hình không đọc được tên ô | Gắn lại nhãn |

**Giới hạn:** phủ 5 luồng chính, điều hướng và báo cáo của QLĐT; chưa có E2E cho thao tác trong diễn đàn, quản trị, màn hình điện thoại và các trình duyệt khác. Job E2E trong CI chưa chạy thật: lần CI đầu tiên (12/12/2026) dừng ở test backend nên job này bị bỏ qua.

## 7. Chưa kiểm thử

| Nội dung | Lý do |
|---|---|
| E2E cho thao tác trong diễn đàn, quản trị | Mới tự động hóa 5 quy trình AD01–AD05, điều hướng và báo cáo của QLĐT; phần còn lại dựa vào test tích hợp và thử tay ở từng sprint |
| Cài đặt thật trên IIS, chạy tác vụ sao lưu theo lịch | Máy không có IIS; mới thử bằng Kestrel và chạy script bằng tay |
| Kịch bản k6 `dang-ky-lop.js` | Máy không có k6; test tự động AT-06 kiểm tra cùng quy tắc |
| Tìm kiếm full-text (`FREETEXT`) | SQL Server trên máy không cài Full-Text Search |
| Hiệu năng với 10.000 lượt ghi danh | Chỉ dùng mẫu nhỏ theo yêu cầu |
