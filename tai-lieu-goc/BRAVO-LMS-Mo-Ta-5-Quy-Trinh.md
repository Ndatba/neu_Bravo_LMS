# Mô tả 5 quy trình nghiệp vụ hệ thống BRAVO LMS

**Phiên bản:** 1.5  
**Ngày tổng hợp:** 12/12/2026  
**Căn cứ:** Sơ đồ BFD 6 nhóm chức năng, Use Case đã thống nhất, file `BRAVO-LMS-5-Activity-Diagram.drawio` và `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md`.

> **Cập nhật 1.1, 1.2:** Tên bảng gợi ý được thống nhất theo phương án CSDL 27 bảng; bổ sung quy tắc ghi danh dùng chung khi một khóa thuộc nhiều chương trình (AD02). Các nội dung thay đổi được đánh dấu *(cập nhật 1.1)* hoặc *(cập nhật 1.2)*. **Cập nhật 1.3:** bổ sung nhánh hết lượt làm bài, chặn khóa tiên quyết trong chương trình và thông báo khi mở đăng ký, đánh dấu *(cập nhật 1.3)*. **Cập nhật 1.4:** giao bổ sung cho nhân viên mới bằng bộ lọc, đánh dấu *(cập nhật 1.4)*. **Cập nhật 1.5:** đổi "khóa học" thành "khóa đào tạo" (không đánh dấu từng chỗ); thêm nhánh QLĐT đăng ngay và quy tắc lý do vắng có phép, đánh dấu *(cập nhật 1.5)*.

> Tài liệu mô tả phương án nghiệp vụ đề xuất cho LMS nội bộ BRAVO, tương ứng từng Activity Diagram AD01–AD05. Những quy tắc chi tiết chưa được xác nhận với doanh nghiệp được ghi chú riêng, không được coi là quy định hiện hành của BRAVO.

---

## 1. Tổng quan các quy trình

| Mã | Tên quy trình | Swimlane | Nhóm chức năng BFD tương ứng |
|---|---|---|---|
| AD01 | Xây dựng và xuất bản khóa đào tạo | Quản lý đào tạo, Hệ thống LMS, Giảng viên | Quản lý khóa đào tạo và kho tài liệu |
| AD02 | Tổ chức và phân công đào tạo | Quản lý đào tạo, Hệ thống LMS | Tổ chức đào tạo |
| AD03 | Đăng ký khóa đào tạo | Nhân viên, Hệ thống LMS | Tổ chức đào tạo |
| AD04 | Tham gia học tập Self-paced | Nhân viên, Hệ thống LMS | Quản lý học tập và đánh giá |
| AD05 | Tham gia học tập Blended | Nhân viên, Hệ thống LMS, Giảng viên | Quản lý học tập và đánh giá |

### 1.1. Mối liên hệ giữa các quy trình

```mermaid
flowchart TD
    AD01["AD01. Xây dựng và xuất bản khóa đào tạo"]
    AD01 --> AD02["AD02. Tổ chức và phân công đào tạo"]
    AD01 --> AD03["AD03. Đăng ký khóa đào tạo"]
    AD02 -->|"Giao học hoặc công bố lớp"| AD03
    AD02 -->|"Ghi danh theo phân công"| T{Hình thức đào tạo}
    AD03 -->|"Ghi danh tự nguyện"| T
    T -->|"Self-paced"| AD04["AD04. Tham gia học tập Self-paced"]
    T -->|"Blended"| AD05["AD05. Tham gia học tập Blended"]
    AD04 --> R["Tiến độ, kết quả và hồ sơ đào tạo"]
    AD05 --> R
```

- AD01 là nguồn cung cấp nội dung khóa đào tạo đã được xuất bản.
- AD02 triển khai khóa đào tạo hoặc chương trình; đối với Blended cần tổ chức lớp trước khi ghi danh.
- AD03 cho phép nhân viên chủ động đăng ký khóa đào tạo hoặc lớp được mở đăng ký.
- AD04 và AD05 là hai luồng học tập khác nhau, sử dụng chung cơ chế ghi nhận tiến độ và xét kết quả.
- AD02 có thể tạo lượt ghi danh trực tiếp theo phân công; nhân viên không phải đăng ký lại qua AD03.
- Khóa Self-paced đã xuất bản và cho phép tự đăng ký có thể được đăng ký trực tiếp, không bắt buộc phải mở lớp.

### 1.2. Các khái niệm dùng chung

| Khái niệm | Ý nghĩa |
|---|---|
| Khóa đào tạo (Course) | Nội dung đào tạo có thể tái sử dụng |
| Phiên bản khóa đào tạo (CourseVersion) | Nội dung và điều kiện học tập cụ thể đã được kiểm duyệt, xuất bản |
| Hoạt động học tập (LearningActivity) | Video, tài liệu, bài kiểm tra, bài tập hoặc buổi học có giảng viên |
| Chương trình đào tạo (LearningPath) | Tập hợp khóa đào tạo hướng tới một mục tiêu đào tạo |
| Lớp (Class) | Lần triển khai cụ thể của khóa Blended, có thời gian và học viên |
| Buổi học (ClassSession) | Hoạt động đồng bộ được lập lịch trong lớp |
| Ghi danh (Enrollment) | Quan hệ tham gia học tập của từng nhân viên vào một phiên bản khóa đào tạo; có lớp nếu Blended |
| Giảng viên phụ trách khóa | Người chịu trách nhiệm xây dựng, duy trì nội dung và hỗ trợ chuyên môn |
| Giảng viên phụ trách lớp/buổi học | Người thực hiện đào tạo theo lịch và đánh giá trong phạm vi được phân công |

Hệ thống LMS là swimlane thực hiện các xử lý tự động, không phải tác nhân nghiệp vụ mới. Quản trị hệ thống vẫn thuộc phạm vi 4 tác nhân đã thống nhất, nhưng không trực tiếp thực hiện 5 quy trình đào tạo cốt lõi này.

---

## 2. AD01 — Xây dựng và xuất bản khóa đào tạo

### 2.1. Mục đích

Chuẩn hóa việc xây dựng nội dung đào tạo trước khi khóa đào tạo được đưa vào sử dụng. Quy trình bảo đảm có người chịu trách nhiệm chuyên môn, nội dung đầy đủ và được quản lý đào tạo kiểm duyệt.

### 2.2. Thành phần tham gia

| Thành phần | Trách nhiệm |
|---|---|
| Quản lý đào tạo | Khởi tạo khóa đào tạo, chọn giảng viên phụ trách, kiểm duyệt và xuất bản |
| Giảng viên | Xây dựng chương, hoạt động, học liệu, cấu hình đánh giá; gửi duyệt và chỉnh sửa |
| Hệ thống LMS | Lưu dữ liệu, kiểm tra cấu hình, quản lý trạng thái và thông báo |

### 2.3. Đầu vào, đầu ra và điều kiện

- **Đầu vào:** Mã/tên khóa đào tạo, mô tả, danh mục, mục tiêu, hình thức Self-paced hoặc Blended, thời lượng dự kiến, giảng viên phụ trách, nội dung và điều kiện hoàn thành.
- **Tiền điều kiện:** Quản lý đào tạo có quyền tạo khóa đào tạo; danh mục và danh sách giảng viên đã có trên hệ thống.
- **Kích hoạt:** Quản lý đào tạo có nhu cầu xây dựng một khóa đào tạo mới hoặc phiên bản nội dung mới.
- **Đầu ra:** Khóa đào tạo/phiên bản được xuất bản để triển khai; hoặc nội dung được lưu nháp để tiếp tục hoàn thiện.
- **Hậu điều kiện:** Hệ thống ghi nhận trạng thái, phiên bản, người phụ trách, lịch sử kiểm duyệt và thông báo liên quan.

### 2.4. Luồng chính

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Quản lý đào tạo | Tạo khóa đào tạo mới. |
| 2 | Quản lý đào tạo | Khai báo thông tin khóa đào tạo và chọn giảng viên phụ trách nội dung. |
| 3 | Hệ thống | Lưu khóa đào tạo ở trạng thái **Nháp**, ghi nhận phân công. |
| 4 | Hệ thống | Gửi thông báo phân công cho giảng viên. |
| 5 | Giảng viên | Mở khóa đào tạo được phân công. |
| 6 | Giảng viên | Xây dựng các chương, hoạt động học tập; tải hoặc chọn học liệu từ kho tài liệu. |
| 7 | Giảng viên | Cấu hình bài kiểm tra, bài tập (nếu có), thứ tự học, điều kiện tiên quyết và điều kiện hoàn thành. |
| 8 | Giảng viên | Chọn gửi yêu cầu kiểm duyệt. |
| 9 | Hệ thống | Kiểm tra tính đầy đủ và hợp lệ của nội dung. |
| 10 | Hệ thống | Nếu hợp lệ, chuyển trạng thái **Chờ duyệt** và thông báo quản lý đào tạo. |
| 11 | Quản lý đào tạo | Kiểm duyệt nội dung khóa đào tạo. |
| 12 | Quản lý đào tạo | Nếu nội dung đạt yêu cầu, xác nhận xuất bản khóa đào tạo. |
| 13 | Hệ thống | Cập nhật trạng thái **Đã xuất bản**. |
| 14 | Hệ thống | Thông báo kết quả xuất bản cho giảng viên. Quy trình kết thúc. |

### 2.5. Luồng thay thế và ngoại lệ

| Mã | Tình huống | Xử lý |
|---|---|---|
| AD01-A1 | Giảng viên chưa hoàn thành nội dung và chọn Lưu nháp | Hệ thống lưu nội dung ở trạng thái Nháp; kết thúc phiên thao tác. Giảng viên có thể mở lại khóa nháp để tiếp tục. |
| AD01-A2 | Nội dung gửi duyệt không đầy đủ hoặc không hợp lệ | Hệ thống hiển thị lỗi cấu hình; giảng viên chỉnh sửa và gửi duyệt lại. Chưa chuyển sang Chờ duyệt. |
| AD01-A3 | Quản lý đào tạo yêu cầu chỉnh sửa | Quản lý nhập yêu cầu; hệ thống lưu phản hồi, chuyển về Nháp, thông báo giảng viên. Giảng viên chỉnh sửa và thực hiện lại bước gửi duyệt. |
| AD01-A4 | *(cập nhật 1.5)* Quản lý đào tạo tự soạn hoặc chọn đăng ngay phiên bản Nháp | Hệ thống kiểm tra nội dung như khi gửi duyệt; hợp lệ thì chuyển thẳng sang Đã xuất bản, bỏ qua Chờ duyệt, ghi nhật ký là đăng ngay và thông báo giảng viên phụ trách. Giảng viên không có quyền này. |

### 2.6. Quy tắc nghiệp vụ

- Khóa đào tạo nháp có thể được tạo trước khi hoàn thiện toàn bộ nội dung; cần có người chịu trách nhiệm chuyên môn trước khi xuất bản.
- Giảng viên được phân công có quyền chỉnh sửa nội dung trong phạm vi khóa phụ trách; giảng viên lớp không mặc nhiên được sửa nội dung gốc.
- Self-paced không chứa hoạt động đồng bộ bắt buộc. Blended phải có cả hoạt động tự học và ít nhất một hoạt động đồng bộ.
- Điều kiện hoàn thành phải xác định rõ đối với các hoạt động bắt buộc và hình thức đánh giá tương ứng.
- Khóa đào tạo không có ngày bắt đầu/kết thúc của từng lớp; khóa đào tạo lưu thời lượng dự kiến và có thể có thời hạn hoàn thành mặc định.
- Chỉ quản lý đào tạo có quyền kiểm duyệt, xuất bản theo phương án đã thống nhất.
- Khóa chưa xuất bản không được đem triển khai đào tạo hoặc mở đăng ký.
- Khi thay đổi nội dung đã có người học, ưu tiên tạo phiên bản mới để bảo toàn lịch sử.
- Tài liệu tham chiếu tới phiên bản cụ thể của học liệu; học liệu riêng không tự động công bố vào kho dùng chung.
- *(cập nhật 1.1)* Mỗi hoạt động có tối đa một hoạt động tiên quyết và gắn một học liệu; câu hỏi quiz thuộc từng bài kiểm tra.
- *(cập nhật 1.1)* Phiên bản khóa đào tạo lưu trạng thái và phản hồi duyệt gần nhất; toàn bộ lịch sử gửi duyệt, yêu cầu chỉnh sửa, xuất bản ghi vào nhật ký hoạt động.

### 2.7. Trạng thái và dữ liệu

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Nhap
    Nhap --> ChoDuyet: Gửi duyệt hợp lệ
    ChoDuyet --> Nhap: Yêu cầu chỉnh sửa
    ChoDuyet --> DaXuatBan: Xác nhận xuất bản
```

| Dữ liệu liên quan | Bảng gợi ý |
|---|---|
| Thông tin khóa đào tạo, phiên bản, trạng thái duyệt | Courses, CourseVersions |
| Phân công giảng viên nội dung | InstructorAssignments (gắn CourseId) |
| Cấu trúc, hoạt động và học liệu | Modules, LearningActivities (kèm tiên quyết, học liệu), DocumentVersions |
| Cấu hình đánh giá | LearningActivities (cấu hình quiz/bài tập), Questions |
| Lịch sử kiểm duyệt và thông báo | AuditLogs, Notifications |

---

## 3. AD02 — Tổ chức và phân công đào tạo

### 3.1. Mục đích

Đưa khóa đào tạo hoặc chương trình đã được chuẩn bị vào triển khai thực tế. Với Self-paced, quản lý đào tạo có thể phân công trực tiếp; với Blended, cần tổ chức hoặc lựa chọn lớp phù hợp trước khi phân công học viên.

### 3.2. Thành phần tham gia

| Thành phần | Trách nhiệm |
|---|---|
| Quản lý đào tạo | Chọn khóa/chương trình, tổ chức lớp, xác định phương thức triển khai và đối tượng học |
| Hệ thống LMS | Kiểm tra dữ liệu lớp, điều kiện ghi danh, sức chứa; tạo lượt ghi danh và thông báo |

### 3.3. Đầu vào, đầu ra và điều kiện

- **Đầu vào:** Khóa đào tạo/phiên bản đã xuất bản hoặc chương trình đào tạo hợp lệ; đối tượng; hạn học; thông tin lớp nếu có.
- **Tiền điều kiện:** Người thực hiện có quyền quản lý đào tạo. Khóa cần triển khai đã xuất bản; chương trình đã được cấu hình.
- **Kích hoạt:** Quản lý đào tạo có nhu cầu giao học cho nhân viên hoặc mở cơ hội tự đăng ký.
- **Đầu ra:** Lớp Blended được lập lịch (nếu cần), lượt ghi danh theo phân công hoặc khóa/lớp được mở đăng ký.
- **Hậu điều kiện:** Nhân viên được giao có thể thấy nhiệm vụ học; khóa/lớp được mở đăng ký có thể hiển thị trong danh mục phù hợp.

### 3.4. Luồng chính

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Quản lý đào tạo | Chọn khóa đào tạo hoặc chương trình cần triển khai. |
| 2 | Hệ thống | Xác định các khóa thuộc đối tượng đã chọn và hình thức đào tạo tương ứng. |
| 3 | Quản lý đào tạo | Nếu có khóa Blended, lựa chọn lớp đã lập lịch phù hợp hoặc mở lớp mới. |
| 4 | Quản lý đào tạo | Nếu mở lớp mới: khai báo thời gian lớp, sức chứa nếu giới hạn, lịch buổi đồng bộ, giảng viên và địa điểm hoặc liên kết trực tuyến. |
| 5 | Hệ thống | Kiểm tra lịch, sức chứa và các hoạt động đồng bộ cần tổ chức. |
| 6 | Hệ thống | Nếu hợp lệ, lưu lớp ở trạng thái **Đã lập lịch**. Nếu đã chọn lớp sẵn, bỏ qua bước tạo lớp mới. |
| 7 | Quản lý đào tạo | Chọn phương thức triển khai: phân công học hoặc mở tự đăng ký. |
| 8 | Quản lý đào tạo | Nếu phân công, chọn cá nhân/nhóm đối tượng, xác định lớp tương ứng với khóa Blended và hạn hoàn thành. Hệ thống chốt danh sách nhân viên tại thời điểm giao, mỗi nhân viên một bản ghi giao học. *(cập nhật 1.1)* |
| 9 | Hệ thống | Kiểm tra điều kiện ghi danh, sức chứa đối với lớp có giới hạn và ghi danh hiện có của từng nhân viên cho cùng khóa đào tạo (đang hiệu lực, đã Đạt, Không đạt/hủy/rút). *(cập nhật 1.1)* |
| 10 | Hệ thống | Nếu hợp lệ, tạo lượt ghi danh cho các khóa nhân viên chưa có ghi danh phù hợp; dùng chung ghi danh đang hiệu lực hoặc đã Đạt (AD02-A6). Ghi nhận nguồn ghi danh là lượt giao hiện tại đối với ghi danh mới tạo. *(cập nhật 1.1)* |
| 11 | Hệ thống | Gửi thông báo phân công đến nhân viên. Quy trình kết thúc. |

### 3.5. Luồng thay thế và ngoại lệ

| Mã | Tình huống | Xử lý |
|---|---|---|
| AD02-A1 | Chỉ triển khai Self-paced | Bỏ qua bước lựa chọn/tạo lớp. Chuyển trực tiếp đến xác định phương thức triển khai. |
| AD02-A2 | Đã có lớp Blended phù hợp | Chọn lớp đã lập lịch thay vì tạo lớp mới. |
| AD02-A3 | Dữ liệu lớp không hợp lệ | Quản lý đào tạo điều chỉnh lịch, sức chứa, giảng viên hoặc thông tin lớp; hệ thống kiểm tra lại. |
| AD02-A4 | Mở tự đăng ký thay vì giao học | Hệ thống cấu hình quyền và công bố khóa/lớp cho đối tượng được phép đăng ký. Chưa tạo lượt ghi danh cá nhân; ghi danh thực hiện tại AD03. Nhân viên thuộc đối tượng nhận thông báo dẫn tới trang đăng ký. *(cập nhật 1.3)* |
| AD02-A5 | Điều kiện phân công không hợp lệ | Hệ thống không tạo lượt ghi danh không hợp lệ; quản lý đào tạo điều chỉnh đối tượng, lớp hoặc thông tin phân công rồi kiểm tra lại. |
| AD02-A6 | *(cập nhật 1.1)* Nhân viên đã có ghi danh cùng khóa đào tạo (từ chương trình khác, giao lẻ hoặc tự đăng ký) | Đang hiệu lực hoặc đã Đạt: không tạo ghi danh mới, chương trình mới dùng chung ghi danh đó; hệ thống hiển thị danh sách các trường hợp này trên màn hình xác nhận và cảnh báo nếu hạn chương trình sớm hơn hạn ghi danh. Không đạt/hủy/rút: tạo ghi danh mới (học lại). |

### 3.6. Quy tắc nghiệp vụ

- Khóa Self-paced ghi danh trực tiếp vào phiên bản khóa đào tạo, không cần tạo lớp giả.
- Khóa Blended phải ghi danh qua lớp cụ thể; lớp tham chiếu phiên bản khóa đào tạo đã xuất bản.
- Một khóa Blended có thể mở nhiều lớp. Mỗi lớp có lịch và danh sách học viên độc lập.
- Lịch buổi học phải thuộc khoảng thời gian lớp; hoạt động đồng bộ bắt buộc cần được lập lịch.
- Giảng viên phụ trách buổi học có thể khác giảng viên phụ trách nội dung khóa đào tạo.
- Phân công có thể theo cá nhân, phòng ban hoặc chức danh thuộc phạm vi được phép.
- Với chương trình gồm nhiều khóa, việc ánh xạ lớp được thực hiện cho từng khóa Blended. Sơ đồ AD02 thể hiện một chu kỳ lựa chọn/lập lớp; lặp lại nếu chương trình có nhiều khóa Blended.
- Chương trình đào tạo hiện tập trung vào hình thức phân công; phương thức tự đăng ký áp dụng cho khóa hoặc lớp được công bố.
- Lượt ghi danh phải đáp ứng chính sách chống trùng lặp và không vượt sức chứa khi lớp có giới hạn.
- Hạn hoàn thành của người học được xác định từ cấu hình phân công, mặc định khóa đào tạo hoặc thời gian lớp theo quy định áp dụng.
- Việc mở tự đăng ký không đồng nghĩa với việc tạo lượt ghi danh cho tất cả nhân viên.
- *(cập nhật 1.1)* Ghi danh thuộc về nhân viên và khóa đào tạo, không thuộc về chương trình. Mỗi nhân viên có tối đa một ghi danh đang hiệu lực cho cùng một khóa; nhiều chương trình có thể cùng công nhận một ghi danh.
- *(cập nhật 1.1)* Ghi danh dùng chung giữ nguyên phiên bản, lớp và hạn của nguồn tạo ra nó. Quá hạn khóa tính theo hạn ghi danh; quá hạn chương trình tính theo hạn của lượt giao chương trình.
- *(cập nhật 1.1)* Nhân viên vào phòng ban/chức danh sau thời điểm giao không tự động được giao; quản lý đào tạo giao bổ sung, dùng bộ lọc nhân viên mới vào làm và người chưa có nội dung để tìm người còn thiếu. *(cập nhật 1.4)*

### 3.7. Dữ liệu kết quả

| Dữ liệu liên quan | Bảng gợi ý |
|---|---|
| Khóa đào tạo/phiên bản được triển khai | Courses, CourseVersions |
| Chương trình và khóa thuộc chương trình | LearningPaths, LearningPathCourses |
| Lớp, giảng viên lớp và lịch buổi học | Classes, InstructorAssignments (gắn ClassId), ClassSessions |
| Lượt giao học/mở đăng ký và danh sách ghi danh | TrainingAssignments, Enrollments |
| Thông báo | Notifications |

---

## 4. AD03 — Đăng ký khóa đào tạo

### 4.1. Mục đích

Cho phép nhân viên chủ động tìm kiếm và đăng ký các khóa đào tạo được công bố, đồng thời kiểm soát quyền ghi danh và khả năng tiếp nhận học viên.

### 4.2. Thành phần tham gia

| Thành phần | Trách nhiệm |
|---|---|
| Nhân viên | Khám phá khóa đào tạo, lựa chọn khóa hoặc lớp phù hợp, xác nhận đăng ký |
| Hệ thống LMS | Hiển thị danh mục, kiểm tra điều kiện, tạo lượt ghi danh và thông báo kết quả |

### 4.3. Đầu vào, đầu ra và điều kiện

- **Đầu vào:** Thông tin nhân viên, khóa đào tạo được công bố, phiên bản khóa đào tạo, lớp được mở đăng ký đối với Blended.
- **Tiền điều kiện:** Nhân viên đã đăng nhập; khóa đào tạo đã xuất bản và nhân viên thuộc đối tượng được phép đăng ký.
- **Kích hoạt:** Nhân viên có nhu cầu tham gia khóa đào tạo chưa được phân công.
- **Đầu ra:** Lượt ghi danh hợp lệ hoặc thông báo lý do không thể đăng ký.
- **Hậu điều kiện:** Nếu thành công, khóa đào tạo xuất hiện trong danh sách Khóa đào tạo của tôi; nếu không thành công, không phát sinh lượt ghi danh mới.

### 4.4. Luồng chính

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Nhân viên | Truy cập chức năng Khám phá khóa đào tạo. |
| 2 | Hệ thống | Hiển thị các khóa đã xuất bản và được phép đăng ký đối với nhân viên. |
| 3 | Nhân viên | Chọn khóa đào tạo cần đăng ký. |
| 4 | Hệ thống | Xác định hình thức đào tạo của khóa đào tạo. |
| 5 | Hệ thống | Với Blended, hiển thị danh sách lớp đang được mở đăng ký. Với Self-paced, bỏ qua bước chọn lớp. |
| 6 | Nhân viên | Nếu Blended, chọn lớp phù hợp về lịch và các yêu cầu tham gia. |
| 7 | Nhân viên | Xác nhận đăng ký khóa đào tạo hoặc lớp đã chọn. |
| 8 | Hệ thống | Kiểm tra lại quyền/điều kiện đăng ký, ghi danh trùng và sức chứa nếu lớp có giới hạn. |
| 9 | Hệ thống | Tạo lượt ghi danh, gắn đúng phiên bản khóa đào tạo và xác định hạn học áp dụng. |
| 10 | Hệ thống | Thông báo đăng ký thành công. Quy trình kết thúc. |

### 4.5. Luồng thay thế và ngoại lệ

| Mã | Tình huống | Xử lý |
|---|---|---|
| AD03-A1 | Khóa Self-paced | Không cần chọn lớp; chuyển trực tiếp đến xác nhận đăng ký. |
| AD03-A2 | Khóa Blended chưa có lớp mở đăng ký | Hệ thống thông báo chưa có lớp được mở đăng ký; kết thúc lượt đăng ký. |
| AD03-A3 | Không đủ điều kiện hoặc đã ghi danh | Hệ thống hiển thị lý do; không tạo lượt ghi danh trùng/không hợp lệ. |
| AD03-A4 | Lớp đã đủ sức chứa tại thời điểm xác nhận | Hệ thống từ chối ghi danh, thông báo lớp đầy. Nhân viên có thể quay lại khám phá để chọn lớp khác. |

### 4.6. Quy tắc nghiệp vụ

- Chỉ hiển thị khóa/lớp mà nhân viên có quyền khám phá và tự đăng ký theo cấu hình.
- Một lớp đã có lịch chưa chắc đã được công bố để tự đăng ký.
- Với khóa Blended, phải chọn lớp thuộc đúng khóa/phiên bản được đăng ký.
- Kiểm tra sức chứa tại thời điểm xác nhận, không chỉ tại thời điểm hiển thị danh sách lớp; tránh vượt sức chứa khi nhiều người đăng ký đồng thời.
- Không tạo thêm lượt ghi danh nếu nhân viên đã có ghi danh đang hiệu lực cho cùng khóa đào tạo, bất kể nguồn (giao học, chương trình hay tự đăng ký). *(cập nhật 1.1)*
- Với Self-paced, hạn học mặc định có thể tính theo ngày ghi danh nếu khóa quy định thời hạn tương đối.
- Với Blended, thời gian lớp và lịch buổi học là thông tin chung của lớp; hạn cá nhân có thể được xác định theo quy định của khóa/lớp.
- Phương án hiện tại từ chối khi lớp đầy; chưa triển khai danh sách chờ hoặc phê duyệt đăng ký nhiều cấp.

### 4.7. Dữ liệu kết quả

| Dữ liệu liên quan | Bảng gợi ý |
|---|---|
| Nhân viên, khóa và phiên bản | Users, Courses, CourseVersions |
| Cấu hình mở đăng ký và đối tượng | TrainingAssignments |
| Lớp và sức chứa | Classes |
| Lượt ghi danh và hạn học | Enrollments |
| Thông báo kết quả | Notifications |

---

## 5. AD04 — Tham gia học tập Self-paced

### 5.1. Mục đích

Cho phép nhân viên tự học theo thời gian phù hợp, ghi nhận tiến độ từng hoạt động, thực hiện đánh giá nếu có và được công nhận hoàn thành khi đáp ứng điều kiện của khóa đào tạo.

### 5.2. Thành phần tham gia

| Thành phần | Trách nhiệm |
|---|---|
| Nhân viên | Truy cập khóa đào tạo, thực hiện hoạt động, làm bài kiểm tra, xem kết quả, tiếp tục hoặc tạm dừng |
| Hệ thống LMS | Kiểm tra quyền truy cập, điều kiện tiên quyết, ghi nhận tiến độ, chấm tự động quiz và xét hoàn thành |

### 5.3. Đầu vào, đầu ra và điều kiện

- **Đầu vào:** Lượt ghi danh Self-paced hợp lệ; phiên bản khóa đào tạo; danh sách chương/hoạt động; tiến độ đã lưu; điều kiện hoàn thành.
- **Tiền điều kiện:** Nhân viên đã đăng nhập, có lượt ghi danh hợp lệ và quyền truy cập nội dung.
- **Kích hoạt:** Nhân viên mở khóa Self-paced từ không gian học tập cá nhân.
- **Đầu ra:** Tiến độ và kết quả của hoạt động; kết quả hoàn thành khóa đào tạo khi đáp ứng yêu cầu.
- **Hậu điều kiện:** Nhân viên có thể tiếp tục từ tiến độ đã ghi nhận ở phiên tiếp theo; hồ sơ đào tạo được cập nhật nếu hoàn thành.

### 5.4. Luồng chính

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Nhân viên | Mở khóa đào tạo Self-paced đã ghi danh. |
| 2 | Hệ thống | Kiểm tra quyền truy cập và trạng thái ghi danh. |
| 3 | Hệ thống | Nếu hợp lệ, hiển thị nội dung và tiến độ đã lưu. |
| 4 | Nhân viên | Chọn hoạt động học tập cần thực hiện. |
| 5 | Hệ thống | Kiểm tra điều kiện tiên quyết của hoạt động. |
| 6 | Nhân viên | Nếu đủ điều kiện, thực hiện hoạt động học tập: xem video, đọc tài liệu, làm bài kiểm tra nếu được cấu hình. |
| 7 | Hệ thống | Lưu tiến độ, kết quả hoạt động; tự động chấm điểm quiz trắc nghiệm nếu có. |
| 8 | Hệ thống | Cập nhật tiến độ và xét các điều kiện hoàn thành của khóa đào tạo. |
| 9 | Hệ thống | Nếu đáp ứng toàn bộ điều kiện bắt buộc, công nhận hoàn thành khóa đào tạo và cập nhật hồ sơ đào tạo. Quy trình kết thúc. |
| 10 | Nhân viên | Nếu chưa đáp ứng, xem tiến độ và các yêu cầu còn thiếu; lựa chọn tiếp tục hoặc tạm dừng. |
| 11 | Hệ thống | Nếu tiếp tục, quay lại bước chọn hoạt động. Nếu tạm dừng, tiến độ đã ghi nhận được giữ nguyên cho lần học tiếp theo. |

### 5.5. Luồng thay thế và ngoại lệ

| Mã | Tình huống | Xử lý |
|---|---|---|
| AD04-A1 | Không có quyền học hoặc lượt ghi danh không hợp lệ | Hiển thị thông báo không được truy cập; kết thúc phiên thao tác. |
| AD04-A2 | Chưa đáp ứng điều kiện tiên quyết | Hiển thị yêu cầu còn thiếu; quay lại lựa chọn hoạt động phù hợp. Khóa có khóa tiên quyết trong chương trình được giao thì cả khóa bị chặn tới khi đạt khóa đó; đã bắt đầu học thì không khóa lại. *(cập nhật 1.3)* |
| AD04-A3 | Hoạt động chưa đạt tiêu chí hoặc quiz chưa đạt | Ghi nhận trạng thái/kết quả thực tế, chưa công nhận hoàn thành; học viên chỉ được thực hiện lại nếu cấu hình cho phép. Hết lượt làm bài kiểm tra mà chưa đạt: ghi nhận điểm cao nhất, mở phần tiếp theo; khi không còn phần bắt buộc nào để làm, khóa tự kết thúc "chưa đạt" và nhân viên có thể được giao hoặc đăng ký học lại. *(cập nhật 1.3)* |
| AD04-A4 | Chưa đủ toàn bộ điều kiện hoàn thành khóa | Tiếp tục học các hoạt động phù hợp hoặc tạm dừng. |
| AD04-A5 | Nhân viên tạm dừng trước khi hoàn thành | Giữ tiến độ, kết quả đã lưu; kết thúc phiên học, không đồng nghĩa kết thúc khóa đào tạo. |

### 5.6. Quy tắc nghiệp vụ

- Self-paced không yêu cầu lớp học hoặc điểm danh buổi đồng bộ.
- Học viên chỉ truy cập nội dung trong phạm vi phiên bản đã ghi danh.
- Điều kiện tiên quyết chỉ áp dụng khi có cấu hình; không mặc định mọi hoạt động phải được học tuần tự.
- Tiến độ được lưu theo từng hoạt động của lượt ghi danh, không chỉ lưu một tỷ lệ chung.
- Video, tài liệu và quiz có thể có tiêu chí hoàn thành khác nhau. Ví dụ: tỷ lệ xem, xác nhận đọc, điểm kiểm tra đạt.
- Cấu hình số lượt thi, thời gian thi, điểm đạt và chính sách thi lại quyết định khả năng làm lại bài kiểm tra.
- *(cập nhật 1.2)* Chấm quiz theo chính sách cố định: mọi câu cùng trọng số, thang 0–100, câu hỏi xáo trộn mỗi lần làm; nhiều lần làm lấy điểm cao nhất; đáp án đúng chỉ hiện khi đã Đạt hoặc đã hết lượt làm.
- Không tự động kết luận hoàn thành khóa chỉ vì học viên đã truy cập hết bài học.
- Quá hạn, chưa đạt và chưa hoàn thành cần được phân biệt; chính sách xử lý quá hạn hoặc xác nhận không đạt cuối kỳ cần được làm rõ khi đặc tả chi tiết.
- Sơ đồ AD04 tập trung vào trường hợp tự học và đánh giá tự động. Nếu mở rộng Self-paced có bài tập cần giảng viên chấm thủ công, kết quả đó phải được ghi nhận trước khi xét hoàn thành; luồng chấm thủ công thể hiện ở AD05.

### 5.7. Dữ liệu kết quả

| Dữ liệu liên quan | Bảng gợi ý |
|---|---|
| Lượt ghi danh, trạng thái và hạn học | Enrollments |
| Hoạt động và quy tắc khóa đào tạo | CourseVersions, Modules, LearningActivities |
| Tiến độ học tập | ActivityProgress |
| Bài kiểm tra và các lần làm | LearningActivities (cấu hình quiz), Questions, QuizAttempts (kèm câu trả lời) |
| Kết quả khóa đào tạo | Enrollments (cột kết quả) |

---

## 6. AD05 — Tham gia học tập Blended

### 6.1. Mục đích

Quản lý quá trình đào tạo kết hợp giữa học tập tự chủ và các buổi học có giảng viên. Hệ thống tổng hợp tiến độ tự học, kết quả đánh giá, điểm danh và bài tập thực hành để xác định kết quả của học viên.

### 6.2. Thành phần tham gia

| Thành phần | Trách nhiệm |
|---|---|
| Nhân viên | Truy cập lớp, thực hiện nội dung tự học, tham dự buổi học, nộp bài tập nếu có |
| Hệ thống LMS | Hiển thị nội dung/lịch, kiểm tra điều kiện, ghi nhận kết quả và xét hoàn thành |
| Giảng viên | Tổ chức buổi học theo lịch, ghi nhận tham dự, chấm bài và nhận xét trong phạm vi lớp phụ trách |

### 6.3. Đầu vào, đầu ra và điều kiện

- **Đầu vào:** Lượt ghi danh vào lớp Blended; phiên bản khóa đào tạo; lịch buổi học; hoạt động tự học; bài kiểm tra, bài tập và yêu cầu hoàn thành nếu được cấu hình.
- **Tiền điều kiện:** Nhân viên có lượt ghi danh hợp lệ vào lớp; lớp đã được tổ chức, có lịch hoạt động đồng bộ; giảng viên đã được phân công đối với buổi học hoặc phần đánh giá phụ trách.
- **Kích hoạt:** Nhân viên mở lớp đã ghi danh, tiếp tục học hoặc thực hiện hoạt động theo lịch.
- **Đầu ra:** Tiến độ từng hoạt động, kết quả quiz, điểm danh, kết quả bài tập thực hành và kết quả hoàn thành khóa đào tạo.
- **Hậu điều kiện:** Dữ liệu học tập được lưu theo từng học viên; kết quả đánh giá được tổng hợp theo điều kiện của phiên bản khóa đào tạo.

### 6.4. Luồng chính chung

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Nhân viên | Mở lớp Blended đã ghi danh. |
| 2 | Hệ thống | Kiểm tra quyền truy cập và trạng thái ghi danh. |
| 3 | Hệ thống | Nếu hợp lệ, hiển thị cấu trúc khóa đào tạo, lịch buổi học và tiến độ đã lưu. |
| 4 | Nhân viên | Chọn hoạt động cần thực hiện. |
| 5 | Hệ thống | Kiểm tra điều kiện tiên quyết và xác định loại hoạt động. |
| 6 | Các thành phần liên quan | Thực hiện một trong ba nhánh: tự học/quiz, buổi học đồng bộ hoặc bài tập cần chấm. |
| 7 | Hệ thống | Ghi nhận kết quả từ nhánh tương ứng, cập nhật tiến độ và xét điều kiện hoàn thành. |
| 8 | Hệ thống | Nếu đủ điều kiện, công nhận hoàn thành khóa đào tạo và cập nhật hồ sơ đào tạo. |
| 9 | Nhân viên | Nếu chưa đủ, xem tiến độ và yêu cầu còn thiếu; tiếp tục hoạt động khác hoặc tạm dừng. |

### 6.5. Chi tiết ba nhánh hoạt động

#### Nhánh 1 — Học trực tuyến và quiz

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Nhân viên | Thực hiện nội dung tự học như video, tài liệu hoặc quiz nếu có. |
| 2 | Hệ thống | Ghi nhận tiến độ tự học và kết quả quiz. |
| 3 | Hệ thống | Chuyển đến bước tổng hợp tiến độ, xét điều kiện hoàn thành chung. |

#### Nhánh 2 — Buổi học đồng bộ

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Hệ thống | Hiển thị lịch, địa điểm/liên kết họp trực tuyến và yêu cầu tham dự. |
| 2 | Giảng viên | Tổ chức buổi học theo lịch được phân công. |
| 3 | Nhân viên | Tham dự buổi học nếu có mặt; trường hợp vắng mặt vẫn được ghi nhận theo quy định. |
| 4 | Giảng viên | Ghi nhận tình trạng có mặt/vắng mặt và kết quả tham dự theo yêu cầu buổi học. |
| 5 | Hệ thống | Lưu kết quả tham dự theo người học và buổi học cụ thể. |
| 6 | Hệ thống | Chuyển đến bước tổng hợp tiến độ, xét điều kiện hoàn thành chung. |

#### Nhánh 3 — Nộp và chấm bài tập thực hành

| Bước | Thành phần | Hoạt động |
|---:|---|---|
| 1 | Nhân viên | Thực hiện yêu cầu và nộp bài tập thực hành. |
| 2 | Giảng viên | Tiếp nhận bài nộp, chấm điểm và nhập nhận xét. |
| 3 | Hệ thống | Lưu kết quả bài tập. |
| 4 | Hệ thống | Chuyển đến bước tổng hợp tiến độ, xét điều kiện hoàn thành chung. |

Ba nhánh được hợp nhất sau khi hệ thống ghi nhận kết quả. Chúng không bắt buộc phải thực hiện theo thứ tự cố định; trình tự phụ thuộc cấu hình khóa đào tạo. Chỉ những hoạt động bắt buộc mới tác động trực tiếp đến điều kiện hoàn thành.

### 6.6. Luồng thay thế và ngoại lệ

| Mã | Tình huống | Xử lý |
|---|---|---|
| AD05-A1 | Không được truy cập lớp | Hiển thị thông báo không thể truy cập; kết thúc phiên thao tác. |
| AD05-A2 | Chưa đáp ứng điều kiện tiên quyết | Nhân viên xem yêu cầu còn thiếu và quay lại lựa chọn hoạt động phù hợp. |
| AD05-A3 | Nhân viên vắng buổi học | Giảng viên ghi nhận vắng mặt nếu buổi học yêu cầu điểm danh; hệ thống xét điều kiện hoàn thành theo quy định khóa. |
| AD05-A4 | Bài tập chưa được chấm | Ghi nhận trạng thái còn chờ kết quả; không coi hoạt động cần điểm là đạt trước khi có kết quả chấm. |
| AD05-A5 | Quiz hoặc bài tập chưa đạt | Lưu điểm/kết quả; cho phép thực hiện lại chỉ khi cấu hình và quy định cho phép. Hết lượt làm bài kiểm tra: ghi nhận điểm cao nhất, học tiếp phần còn lại; kết quả cuối do QLĐT chốt theo lớp. *(cập nhật 1.3)* |
| AD05-A6 | Chưa đủ điều kiện hoàn thành | Học viên xem yêu cầu còn thiếu, tiếp tục hoặc tạm dừng; tiến độ được bảo toàn. |

### 6.7. Quy tắc nghiệp vụ

- Lớp Blended phải tham chiếu phiên bản khóa đào tạo cụ thể và có lịch cho các hoạt động đồng bộ bắt buộc.
- Hoạt động tự học vẫn được theo dõi theo từng lần ghi danh như Self-paced.
- Học viên có thể học trực tuyến trước hoặc sau các buổi đồng bộ theo cấu hình khóa đào tạo, không mặc định toàn bộ Self-paced phải hoàn thành trước buổi đầu.
- Khóa yêu cầu học lý thuyết trước thực hành có thể cấu hình điều kiện tiên quyết giữa các hoạt động.
- Giảng viên chỉ được ghi nhận điểm danh, điểm và nhận xét trong lớp/buổi học được phân công.
- Điểm danh chỉ bắt buộc nếu buổi học được cấu hình yêu cầu; không dùng điểm danh để đại diện cho mức độ tiếp thu kiến thức.
- Việc vắng buổi học hoặc bài thực hành chưa đạt không mặc nhiên có nghĩa toàn khóa thất bại; áp dụng đúng điều kiện hoàn thành đã cấu hình.
- Bài tập cần chấm thủ công chỉ được công nhận đáp ứng tiêu chí khi có kết quả chấm hợp lệ.
- Tạm dừng học là kết thúc phiên thao tác, không phải rút khỏi lớp.
- Khi đạt toàn bộ điều kiện bắt buộc, hệ thống ghi nhận hoàn thành và cập nhật hồ sơ. Chính sách học bù, gia hạn và chốt không đạt khi hết thời hạn cần được khảo sát thêm.

### 6.8. Dữ liệu kết quả

| Dữ liệu liên quan | Bảng gợi ý |
|---|---|
| Lớp, buổi học và giảng viên | Classes, ClassSessions, InstructorAssignments |
| Lượt ghi danh và tiến độ | Enrollments, ActivityProgress |
| Kết quả tham dự | Attendances |
| Bài kiểm tra và kết quả | LearningActivities (cấu hình quiz), Questions, QuizAttempts |
| Bài tập, bài nộp và kết quả | LearningActivities (cấu hình bài tập), AssignmentSubmissions |
| Kết quả khóa đào tạo | Enrollments (cột kết quả) |

---

## 7. Quy tắc liên thông giữa 5 quy trình

| Mã | Quy tắc chung |
|---|---|
| BR01 | Chỉ khóa đào tạo/phiên bản đã xuất bản được triển khai, phân công hoặc công bố đăng ký. |
| BR02 | Khóa đào tạo, lớp và lượt ghi danh là các đối tượng khác nhau. Self-paced không bắt buộc lớp; Blended phải có lớp. |
| BR03 | Lượt ghi danh theo phân công và tự đăng ký được quản lý thống nhất trong Enrollments; nguồn ghi danh cần được nhận diện. |
| BR04 | Không tạo lớp vượt khả năng tổ chức hoặc ghi danh vượt sức chứa khi đã cấu hình giới hạn. |
| BR05 | Nội dung, hoạt động, tiến độ và đánh giá phải tương ứng với phiên bản khóa đào tạo đã ghi danh. |
| BR06 | Điểm danh chỉ ghi nhận học viên thuộc đúng lớp của buổi học. |
| BR07 | Phân công giảng viên phụ trách khóa và phân công giảng viên lớp/buổi học là hai nghiệp vụ khác nhau. |
| BR08 | Hoàn thành hoạt động, tiến độ khóa đào tạo và kết quả đạt/không đạt là các thông tin phân biệt. |
| BR09 | Hệ thống chỉ công nhận hoàn thành khi đầy đủ các điều kiện bắt buộc của khóa; không bắt buộc mọi khóa có quiz, bài tập hoặc điểm danh. |
| BR10 | Trạng thái, tiến độ và kết quả học tập phải được bảo toàn khi tạm dừng; lịch sử đào tạo không bị ghi đè khi cập nhật phiên bản nội dung. |
| BR11 | Thông báo phát sinh ở các mốc phân công, gửi duyệt, phản hồi chỉnh sửa, xuất bản và ghi danh. |
| BR12 | Quyền thao tác luôn phụ thuộc vai trò và phạm vi được phân công. Hệ thống không cấp toàn bộ quyền của giảng viên cho mọi nhân viên. |
| BR13 | *(cập nhật 1.1)* Ghi danh thuộc về nhân viên và khóa đào tạo. Mỗi nhân viên có tối đa một ghi danh đang hiệu lực cho cùng khóa; nhiều chương trình cùng công nhận một ghi danh. Tiến độ chương trình tính theo nhân viên + khóa đào tạo (kết quả Đạt, không hủy/rút), không theo nguồn tạo ghi danh. |

## 8. Điểm cần đặc tả thêm

Các nội dung sau chưa được chốt chi tiết trong 5 Activity Diagram và không nên tự suy diễn thành chính sách doanh nghiệp:

- Danh sách chờ khi lớp đầy, duyệt yêu cầu đăng ký, chuyển lớp và rút học.
- Chính sách xử lý khi khóa quá hạn, làm lại/nộp lại bài, học bù, kết quả không đạt và tái ghi danh.
- Thời hiệu công nhận kết quả của khóa đã học trước đó và yêu cầu học lại khi khóa có phiên bản mới. Mặc định hiện tại: công nhận mọi kết quả Đạt của cùng khóa (BR13). *(cập nhật 1.1)*
- Chính sách ghi danh và chọn lớp của các khóa trong chương trình triển khai theo nhiều giai đoạn.
- Xử lý đồng thời khi nhiều nhân viên đăng ký hoặc khi một đợt phân công chỉ có một phần đối tượng hợp lệ.
- Quy trình chấm thủ công cho khóa Self-paced nếu đưa vào phạm vi triển khai.
- Chi tiết kiểm duyệt phiên bản khóa đào tạo, tài liệu dùng chung và quyền diễn đàn theo các Use Case tương ứng.

Tài liệu này chỉ mô tả 5 quy trình cốt lõi đã thống nhất. Các chức năng quản trị hệ thống, diễn đàn, kho tài liệu và báo cáo vẫn thuộc phạm vi sản phẩm, được mô tả bằng BFD/Use Case và đặc tả riêng; không phát sinh thêm Activity Diagram trong bộ năm sơ đồ.

---

**Kết luận:** Năm quy trình bao quát vòng đời đào tạo từ xây dựng và xuất bản nội dung, triển khai và ghi danh đến học tập, đánh giá và cập nhật hồ sơ. Việc tách AD04 và AD05 giúp thể hiện rõ khác biệt giữa Self-paced và Blended nhưng vẫn sử dụng mô hình khóa đào tạo, ghi danh và tiêu chí hoàn thành thống nhất.
