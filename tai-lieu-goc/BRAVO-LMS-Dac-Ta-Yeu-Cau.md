# ĐẶC TẢ YÊU CẦU CHỨC NĂNG VÀ PHI CHỨC NĂNG
## Hệ thống quản lý học tập nội bộ BRAVO (BRAVO LMS)

**Phiên bản:** 1.5  
**Ngày:** 12/12/2026  
**Phạm vi:** Corporate LMS hỗ trợ Self-paced và Blended Learning.

> Tài liệu đặc tả yêu cầu hệ thống đề xuất, bám sát phạm vi 4 tác nhân, BFD 6 nhóm chức năng, Use Case tổng quan và 5 Activity Diagram AD01–AD05 đã thống nhất. Các chỉ tiêu hiệu năng, tải, lưu trữ, thời gian khôi phục và một số chính sách nghiệp vụ trong tài liệu là mức đề xuất để thiết kế/kiểm thử, chưa phải cam kết hoặc quy định thực tế được BRAVO xác nhận.
>
> **Cập nhật 1.1:** Điều chỉnh theo phương án CSDL rút gọn và quy tắc ghi danh dùng chung giữa nhiều chương trình. Các yêu cầu bị thay đổi được đánh dấu *(cập nhật 1.1)*.
>
> **Cập nhật 1.2:** Điều chỉnh theo phương án CSDL 27 bảng: bỏ chức năng lưu tài liệu yêu thích; thay các tham số cấu hình riêng của quiz/bài tập/diễn đàn bằng chính sách cố định PL-01 → PL-07. Chi tiết tại `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md`. Các yêu cầu bị thay đổi được đánh dấu *(cập nhật 1.2)*.
>
> **Cập nhật 1.3:** Hết lượt làm bài kiểm tra mà chưa đạt thì chốt điểm cao nhất, không để người học mắc kẹt; khóa tiên quyết trong chương trình được chặn thật; mở đăng ký có thông báo. Các yêu cầu bị thay đổi được đánh dấu *(cập nhật 1.3)*.
>
> **Cập nhật 1.4:** Hồ sơ nhân viên có ngày vào làm; khi giao học, QLĐT chọn học viên từ danh sách lọc kết hợp được, gồm lọc nhân viên mới. Các yêu cầu bị thay đổi được đánh dấu *(cập nhật 1.4)*.
>
> **Cập nhật 1.5:** Đổi cách gọi "khóa học" thành "khóa đào tạo" trong toàn bộ tài liệu và giao diện (không đánh dấu từng chỗ; tên bảng và mã giữ nguyên); điểm danh còn ba trạng thái, vắng có phép phải có lý do; QLĐT đăng ngay được khóa và tài liệu. Các yêu cầu đổi nội dung được đánh dấu *(cập nhật 1.5)*.

## 1. Mục đích và phạm vi

### 1.1. Mục tiêu của hệ thống

- Chuẩn hóa và số hóa nội dung đào tạo hội nhập, chuyên môn, nghiệp vụ, sản phẩm và quy trình.
- Hỗ trợ triển khai khóa đào tạo tự học trực tuyến và khóa đào tạo kết hợp với các buổi có giảng viên.
- Quản lý việc phân công, tự đăng ký, tiến độ, đánh giá và kết quả học tập theo từng nhân viên.
- Tạo môi trường trao đổi chuyên môn qua diễn đàn và tái sử dụng tri thức qua kho tài liệu.
- Cung cấp dữ liệu, báo cáo và hồ sơ đào tạo phục vụ việc giám sát, theo dõi học tập.

### 1.2. Tác nhân

| Mã | Tác nhân | Vai trò |
|---|---|---|
| NV | Nhân viên | Khám phá, đăng ký, tham gia học tập, thực hiện bài kiểm tra/bài tập, thảo luận, tra cứu tài liệu và hồ sơ học tập |
| GV | Giảng viên | Xây dựng nội dung theo phân công, giảng dạy, điểm danh, đánh giá, điều hành thảo luận và đề xuất tài liệu |
| QLĐT | Quản lý đào tạo | Quản lý nội dung, chương trình, phân công học, lập lớp, kiểm duyệt, xuất bản, giám sát và báo cáo |
| QTH | Quản trị hệ thống | Quản lý tài khoản, tổ chức, vai trò, phân quyền, cấu hình và nhật ký |

**Người dùng hệ thống (ND)** là tác nhân tổng quát có các chức năng chung. Bốn tác nhân nghiệp vụ kế thừa các chức năng chung. Một tài khoản có thể mang nhiều vai trò. Hệ thống LMS tham gia xử lý tự động, không phải tác nhân nghiệp vụ thứ năm.

### 1.3. Nhóm chức năng theo BFD

1. Quản trị hệ thống.
2. Quản lý khóa đào tạo và kho tài liệu.
3. Tổ chức đào tạo.
4. Quản lý học tập và đánh giá.
5. Quản lý diễn đàn khóa đào tạo.
6. Báo cáo và hồ sơ đào tạo.

### 1.4. Ngoài phạm vi hiện tại

- Quản lý nhu cầu và kế hoạch đào tạo năm, ngân sách, chi phí và đào tạo bên ngoài.
- Khung năng lực, đánh giá khoảng cách năng lực và quản trị lộ trình nghề nghiệp toàn diện.
- Thanh toán, bán khóa đào tạo, cấp dịch vụ đào tạo cho khách hàng bên ngoài.
- DMS hành chính, ký số, luân chuyển công văn.
- Mạng xã hội doanh nghiệp, tin nhắn riêng và họp trực tuyến tích hợp sâu.
- AI đề xuất khóa đào tạo, gamification nâng cao, tích hợp ERP/HRM sâu.
- Instructor-led thuần túy chưa phải hình thức triển khai trọng tâm hiện tại.
- *(cập nhật 1.1)* Tự định nghĩa vai trò mới và cấu hình quyền chi tiết trên giao diện; hệ thống dùng 4 vai trò cố định.
- *(cập nhật 1.1)* Màn hình cấu hình hệ thống; tham số vận hành được thiết lập qua cấu hình triển khai.
- *(cập nhật 1.1)* Ngân hàng câu hỏi dùng chung nhiều bài kiểm tra và rút câu hỏi ngẫu nhiên từ ngân hàng.
- *(cập nhật 1.1)* Theo dõi/hủy theo dõi diễn đàn; nhiều diễn đàn trong cùng một khóa hoặc một lớp.
- *(cập nhật 1.2)* Lưu tài liệu yêu thích.
- *(cập nhật 1.2)* Cấu hình riêng cho từng bài kiểm tra về cách tính điểm khi làm nhiều lần, thời điểm hiện đáp án, xáo trộn câu hỏi, thang điểm, trọng số từng câu; cấu hình loại tệp nộp riêng cho từng bài tập; cấu hình quyền đăng bài/đính kèm của học viên riêng cho từng diễn đàn. Các nội dung này áp dụng chính sách cố định ở mục 2.4a.

### 1.5. Quy ước đặc tả

- **FR** (Functional Requirement): yêu cầu chức năng.
- **NFR** (Non-functional Requirement): yêu cầu phi chức năng.
- **M (Must):** cần đáp ứng trong phạm vi thiết kế đề xuất.
- **S (Should):** nên đáp ứng; có thể triển khai sau nhóm cốt lõi nếu nguồn lực hạn chế.
- **Tiêu chí nghiệm thu:** điều kiện quan sát được dùng để xác nhận hệ thống đáp ứng yêu cầu.
- Các thông số phụ thuộc chính sách doanh nghiệp được cấu hình khi có thể, không gán một giá trị cứng cho mọi khóa đào tạo.

## 2. Đặc tả yêu cầu chức năng

### 2.1. F01 — Quản trị hệ thống

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR01-01 | Đăng nhập | Hệ thống xác thực tài khoản đang hoạt động và thiết lập phiên làm việc với các vai trò được cấp. | ND | M | Tài khoản hợp lệ truy cập đúng quyền; tài khoản sai hoặc bị khóa không truy cập được. |
| FR01-02 | Đăng xuất | Cho phép kết thúc phiên đăng nhập hiện tại. | ND | M | Sau đăng xuất, các tài nguyên cần xác thực không thể tiếp tục truy cập bằng phiên đã kết thúc. |
| FR01-03 | Hồ sơ cá nhân | Cho phép xem và chỉnh sửa các trường thông tin cá nhân được phép. | ND | M | Người dùng chỉ xem/sửa hồ sơ cá nhân theo quyền; không tự thay đổi mã nhân viên, vai trò hoặc thuộc tính tổ chức quản trị. |
| FR01-04 | Đổi mật khẩu | Cho phép người dùng thay đổi mật khẩu bằng quy trình xác minh phù hợp. | ND | M | Mật khẩu mới chỉ được chấp nhận khi đầu vào hợp lệ; người không được xác minh không thể đổi mật khẩu tài khoản. |
| FR01-05 | Thông báo | Hiển thị thông báo phân công, lịch học, hạn học, duyệt nội dung và phản hồi diễn đàn; cho phép đánh dấu đã đọc. | ND | M | Thông báo đến đúng người nhận; trạng thái đọc được lưu; nhấp thông báo dẫn đến tài nguyên tương ứng nếu còn quyền. |
| FR01-06 | Quản lý tài khoản | Cho phép tạo, cập nhật, kích hoạt, khóa tài khoản và gắn tài khoản với hồ sơ nhân viên, gồm ngày vào làm (không bắt buộc) *(cập nhật 1.4)*. | QTH | M | Tài khoản bị khóa không đăng nhập được; thông tin lịch sử học tập vẫn được bảo toàn. |
| FR01-07 | Cơ cấu tổ chức | Quản lý danh mục phòng ban, chức danh và quan hệ nhân viên với đơn vị. | QTH | M | Có thể phân loại dữ liệu theo phòng ban/chức danh; danh mục đang được tham chiếu không bị xóa tùy tiện. |
| FR01-08 | Vai trò và phân quyền | Gán hoặc thu hồi một hoặc nhiều vai trò cố định (NV, GV, QLĐT, QTH) cho một tài khoản; quyền của từng vai trò được định nghĩa sẵn; kiểm tra phạm vi nghiệp vụ. *(cập nhật 1.1)* | QTH | M | Một tài khoản có thể học và giảng dạy tại các phạm vi khác nhau; người không có quyền không thực hiện được thao tác qua giao diện hoặc yêu cầu trực tiếp. |
| FR01-09 | Cấu hình hệ thống | Cấu hình chính sách ứng dụng như loại tệp và giới hạn tải lên, mặc định thông báo và các tham số vận hành. Trong phạm vi hiện tại, thực hiện qua cấu hình triển khai, không có màn hình quản trị. *(cập nhật 1.1)* | QTH | S | Giá trị hợp lệ có hiệu lực theo quy định; cấu hình sai bị từ chối và không làm hỏng cấu hình hiện tại. |
| FR01-10 | Nhật ký hoạt động | Cho phép tra cứu các sự kiện quản trị và nghiệp vụ quan trọng theo quyền. | QTH | M | Nhật ký cho biết người thực hiện, thời điểm, thao tác và đối tượng; không chứa mật khẩu hoặc bí mật xác thực. |

**Quy tắc phân quyền nhóm F01**

- QTH không mặc nhiên có quyền xuất bản khóa, chấm bài hoặc kiểm duyệt nội dung nếu không được cấp vai trò nghiệp vụ tương ứng.
- Vai trò GV không được hiểu là quyền chỉnh sửa tất cả khóa đào tạo. Quyền phải được giới hạn theo phân công khóa/lớp.
- Khi khóa tài khoản nhân viên nghỉ việc, dữ liệu ghi danh và lịch sử đào tạo cần được giữ theo chính sách lưu trữ.

### 2.2. F02 — Quản lý khóa đào tạo và kho tài liệu

#### A. Quản lý khóa đào tạo

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR02-01 | Danh mục đào tạo | Tạo, chỉnh sửa, phân cấp và ngừng sử dụng danh mục khóa đào tạo/học liệu theo nhu cầu. | QLĐT | M | Khóa đào tạo có thể phân loại và lọc theo danh mục; danh mục có dữ liệu tham chiếu không bị mất liên kết. |
| FR02-02 | Tạo khóa đào tạo | Khởi tạo khóa với mã, tên, mô tả, mục tiêu, danh mục, hình thức đào tạo, thời lượng dự kiến và các cấu hình cơ bản. | QLĐT | M | Khóa mới lưu ở trạng thái Nháp; mã được kiểm tra tính duy nhất; chưa thể đem ghi danh khi chưa xuất bản. |
| FR02-03 | Phân công giảng viên | Gán một hoặc nhiều giảng viên phụ trách nội dung, xác định người phụ trách chính nếu có; điều chỉnh phân công và gửi thông báo. | QLĐT | M | GV được gán nhìn thấy đúng khóa và có quyền xây dựng nội dung; GV ngoài phạm vi không có quyền sửa. |
| FR02-04 | Cấu trúc khóa đào tạo | Tạo, sửa, sắp xếp chương học và hoạt động; cấu hình loại, thứ tự, thời lượng, bắt buộc/tùy chọn và điều kiện tiên quyết. Mỗi hoạt động có tối đa một hoạt động tiên quyết trong cùng phiên bản. *(cập nhật 1.1)* | GV, QLĐT | M | Có thể cấu hình nhiều hoạt động khác nhau; điều kiện tiên quyết phải tham chiếu hoạt động hợp lệ và không tạo vòng lặp. |
| FR02-05 | Quản lý học liệu khóa | Tải video/tài liệu hoặc chọn tài liệu từ kho; lưu thông tin học liệu và liên kết với hoạt động. Mỗi hoạt động video/tài liệu gắn một học liệu: tệp riêng hoặc một phiên bản tài liệu trong kho. *(cập nhật 1.1)* | GV, QLĐT | M | Học liệu hiển thị trong đúng khóa/phiên bản; tệp không hợp lệ bị từ chối; tài liệu đang được sử dụng được tham chiếu đúng phiên bản. |
| FR02-06 | Cấu hình hình thức và hoàn thành | Thiết lập Self-paced hoặc Blended, điều kiện hoàn thành hoạt động và khóa, yêu cầu quiz, bài tập và buổi học nếu có. | GV, QLĐT | M | Self-paced không có hoạt động buổi học đồng bộ; Blended có cả tự học và ít nhất một hoạt động đồng bộ; yêu cầu hoàn thành phù hợp hoạt động đã cấu hình. |
| FR02-07 | Lưu nháp và gửi duyệt | Cho phép lưu nháp, chỉnh sửa và gửi khóa/phiên bản để kiểm duyệt; kiểm tra cấu hình khi gửi. | GV, QLĐT | M | Dữ liệu chưa hợp lệ không chuyển Chờ duyệt; dữ liệu hợp lệ được gửi và ghi nhận trạng thái, người gửi, thời điểm. |
| FR02-08 | Kiểm duyệt và xuất bản | Cho phép QLĐT kiểm tra nội dung, yêu cầu chỉnh sửa hoặc xác nhận xuất bản. QLĐT được đăng ngay phiên bản Nháp, không phải tự gửi rồi tự duyệt; nội dung vẫn qua bộ kiểm tra cấu hình. *(cập nhật 1.5)* | QLĐT | M | Yêu cầu chỉnh sửa có phản hồi và chuyển về Nháp; duyệt xuất bản chuyển Đã xuất bản; gửi thông báo đến GV. |
| FR02-09 | Quản lý phiên bản | Cho phép tạo phiên bản mới khi cập nhật khóa đã xuất bản; bảo toàn nội dung và kết quả của người đang/đã học phiên bản cũ. | GV, QLĐT | M | Ghi danh tham chiếu phiên bản cụ thể; sửa phiên bản mới không làm thay đổi bài học hoặc kết quả lịch sử của ghi danh cũ. |
| FR02-10 | Ngừng công bố khóa đào tạo | Cho phép ngừng tiếp nhận triển khai/ghi danh mới đối với khóa không còn sử dụng, bảo toàn hồ sơ lịch sử. | QLĐT | M | Khóa ngừng công bố không xuất hiện trong luồng đăng ký mới; vẫn tra cứu được kết quả đã phát sinh theo quyền. |

#### B. Kho tài liệu dùng chung

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR02-11 | Tạo và cập nhật tài liệu | Đăng tải tài liệu với tiêu đề, mô tả, danh mục, từ khóa, tệp và phạm vi truy cập đề xuất; quản lý phiên bản tài liệu. | GV, QLĐT | M | Tài liệu mới được lưu nháp; phiên bản cũ đang được khóa đào tạo tham chiếu không bị thay thế ngoài ý muốn. |
| FR02-12 | Kiểm duyệt tài liệu | Cho phép gửi duyệt, yêu cầu chỉnh sửa, công bố hoặc ngừng công bố tài liệu. QLĐT được đăng ngay, không qua bước gửi duyệt. *(cập nhật 1.5)* | GV, QLĐT | M | GV có thể gửi tài liệu phụ trách; QLĐT thực hiện công bố; tài liệu chưa công bố không xuất hiện trong kho dùng chung cho NV. |
| FR02-13 | Phân quyền tài liệu | Xác định đối tượng được truy cập theo phạm vi phù hợp (toàn nội bộ, phòng ban, vai trò nếu được cấu hình). | QLĐT | M | Tài khoản không thuộc phạm vi không xem/tải được tài liệu, kể cả qua đường dẫn trực tiếp. |
| FR02-14 | Tra cứu tài liệu | Cho phép tìm kiếm theo tiêu đề/từ khóa, lọc danh mục và xem thông tin tài liệu được cấp quyền. | NV, GV, QLĐT | M | Kết quả tìm kiếm chỉ chứa tài liệu người dùng có quyền truy cập. |
| FR02-15 | Xem và tải tài liệu | Cho phép xem trước/tải định dạng được hỗ trợ trong phạm vi truy cập. *(cập nhật 1.2)* | NV, GV, QLĐT | M | Người dùng xem/tải được tài liệu trong phạm vi; quyền tải được kiểm tra ở mỗi yêu cầu phù hợp. |
| FR02-16 | Tái sử dụng học liệu | Chọn tài liệu đã công bố, được cấp quyền để liên kết vào hoạt động của khóa đào tạo. | GV, QLĐT | M | Một phiên bản tài liệu có thể được nhiều hoạt động tham chiếu; không cần sao chép tệp vật lý mỗi lần. |

**Trạng thái nội dung đề xuất**

- Khóa đào tạo/phiên bản: Nháp → Chờ duyệt → Đã xuất bản; yêu cầu chỉnh sửa trả về Nháp; có thể ngừng công bố/lưu trữ.
- Tài liệu: Nháp → Chờ duyệt → Đã công bố; có thể ngừng công bố.
- Ngừng công bố thư viện không mặc nhiên xóa học liệu của các phiên bản khóa đã sử dụng; quyền truy cập lịch sử cần tuân theo chính sách nội dung.

### 2.3. F03 — Tổ chức đào tạo

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR03-01 | Chương trình đào tạo | Tạo và cập nhật chương trình bao gồm nhiều khóa đào tạo, xác định khóa bắt buộc/tùy chọn, thứ tự và điều kiện tiên quyết. | QLĐT | M | Chương trình chứa danh sách khóa hợp lệ; có thể dùng lại một khóa trong nhiều chương trình. Khóa có tiên quyết chỉ mở học khi đã đạt khóa tiên quyết; ghi danh đã bắt đầu học thì không khóa lại. *(cập nhật 1.3)* |
| FR03-02 | Thiết lập phân công | Lựa chọn khóa hoặc chương trình, cá nhân/nhóm đối tượng và hạn hoàn thành tương ứng. Nhóm đối tượng được chốt thành danh sách nhân viên tại thời điểm giao; mỗi nhân viên có một bản ghi giao học. Nhân viên vào nhóm sau thời điểm giao không tự động được giao. *(cập nhật 1.1)* Danh sách nhân viên lọc được đồng thời theo phòng ban, chức danh, nhân viên mới vào làm và người chưa có nội dung; QLĐT thêm bớt từng người trước khi xác nhận. *(cập nhật 1.4)* | QLĐT | M | Hệ thống xác định đúng nhân viên được giao; khóa/chương trình chưa đủ điều kiện triển khai không được giao. |
| FR03-03 | Mở lớp Blended | Tạo lớp từ phiên bản khóa Blended đã xuất bản với mã, thời gian, sức chứa, thông tin tổ chức. | QLĐT | M | Không mở lớp từ khóa chưa xuất bản; lớp gắn đúng phiên bản và có khoảng thời gian hợp lệ. |
| FR03-04 | Lập lịch và phân công giảng viên lớp | Tạo lịch cho hoạt động đồng bộ, chỉ định giảng viên, địa điểm hoặc link họp; kiểm tra thời gian và tính khả thi cơ bản. | QLĐT | M | Buổi học thuộc đúng phiên bản/lớp và khoảng thời gian lớp; hoạt động đồng bộ bắt buộc được lập lịch trước khi triển khai. |
| FR03-05 | Công bố tự đăng ký | Cho phép cấu hình đối tượng, thời gian và khả năng tự đăng ký đối với khóa Self-paced hoặc từng lớp Blended. | QLĐT | M | Khóa/lớp mở đăng ký hiển thị đúng đối tượng; khóa/lớp chưa mở hoặc đã đóng không tiếp nhận đăng ký mới. Nhân viên thuộc đối tượng, chưa học và chưa đạt khóa đó, nhận thông báo khi mở. *(cập nhật 1.3)* |
| FR03-06 | Khám phá khóa đào tạo | Hiển thị các khóa đào tạo được công bố và thông tin cần thiết trước khi đăng ký, bao gồm hình thức, thời lượng và điều kiện. | NV | M | NV tìm và lọc được khóa theo danh mục/hình thức; chi tiết Blended hiển thị lớp mở đăng ký, lịch và thông tin cần thiết. |
| FR03-07 | Đăng ký đào tạo | Cho phép NV xác nhận đăng ký trực tiếp khóa Self-paced hoặc chọn lớp Blended trước khi đăng ký. | NV | M | Ghi danh thành công xuất hiện trong Khóa đào tạo của tôi; Self-paced không cần ClassId, Blended có ClassId. |
| FR03-08 | Kiểm tra điều kiện ghi danh | Kiểm tra quyền, trạng thái công bố/triển khai, trùng lặp, đối tượng và sức chứa (nếu lớp giới hạn) trước khi tạo ghi danh. | Hệ thống; NV/QLĐT kích hoạt | M | Lượt ghi danh không hợp lệ bị từ chối đúng lý do; không vượt sức chứa kể cả khi yêu cầu đồng thời. |
| FR03-09 | Ghi danh theo phân công | Tạo lượt ghi danh hợp lệ khi QLĐT giao khóa/chương trình; liên kết lớp, hạn học và nguồn ghi danh. Nếu nhân viên đã có ghi danh đang hiệu lực hoặc đã Đạt cho cùng khóa đào tạo (từ chương trình khác, giao lẻ hoặc tự đăng ký), hệ thống dùng chung ghi danh đó thay vì tạo mới (quy tắc BR-15, BR-16). Màn hình xác nhận hiển thị trước các trường hợp dùng chung. *(cập nhật 1.1)* | QLĐT | M | NV được giao nhìn thấy nhiệm vụ mà không phải tự đăng ký lại; không tạo ghi danh trùng ngoài chính sách tái học; một khóa thuộc nhiều chương trình chỉ có một ghi danh đang hiệu lực. |
| FR03-10 | Quản lý danh sách ghi danh | Cho phép quản lý danh sách học viên, trạng thái, nguồn đăng ký/phân công, ngày và hạn học trong phạm vi lớp/khóa. | QLĐT | M | Có thể theo dõi danh sách và điều chỉnh theo chính sách; cập nhật không làm mất lịch sử kết quả không liên quan. |
| FR03-11 | Kết thúc hoặc hủy lớp | Cho phép QLĐT cập nhật trạng thái lớp và xem kết quả liên quan; lưu lý do hủy nếu có. | QLĐT | M | Lớp hủy/đã kết thúc không tiếp nhận ghi danh mới; dữ liệu lịch sử được bảo toàn; không tự động đánh dấu mọi học viên hoàn thành. |
| FR03-12 | Nhiệm vụ và chương trình được giao | Hiển thị chương trình, khóa đào tạo đã ghi danh, hạn hoàn thành, trạng thái và lịch học phù hợp từng NV. | NV | M | NV xem đúng khóa được giao/tự đăng ký, thời gian học và tiến độ của mình; không thấy nhiệm vụ cá nhân của người khác. |

**Luồng liên quan:** AD02, AD03.

**Quy tắc cốt lõi**

- Không tạo lớp giả cho Self-paced.
- Chương trình có khóa Blended phải xác định lớp phù hợp khi triển khai thực tế khóa đó.
- Mở tự đăng ký không đồng nghĩa ghi danh tất cả nhân viên.
- Lượt ghi danh theo giao học và tự đăng ký dùng chung dữ liệu, phân biệt bằng nguồn ghi danh.
- *(cập nhật 1.1)* Ghi danh thuộc về nhân viên và khóa đào tạo, không thuộc về chương trình. Nguồn ghi danh chỉ dùng để truy vết; một ghi danh có thể được nhiều chương trình công nhận.
- Phương án hiện tại từ chối nếu lớp đầy. Danh sách chờ, phê duyệt đăng ký, chuyển lớp, rút học và gia hạn chi tiết chưa chốt.

### 2.4. F04 — Quản lý học tập và đánh giá

#### A. Học tập và tiến độ

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR04-01 | Không gian học tập | Hiển thị khóa đào tạo của tôi theo trạng thái, hình thức và tiến độ; cho phép tìm kiếm/lọc. | NV | M | NV phân biệt được khóa Self-paced, Blended, được giao, tự đăng ký và đã hoàn thành. |
| FR04-02 | Truy cập nội dung | Kiểm tra lượt ghi danh hợp lệ, quyền truy cập và phiên bản khóa đào tạo khi mở nội dung. | NV | M | NV ngoài phạm vi hoặc chưa ghi danh không truy cập được học liệu riêng; người hợp lệ thấy đúng phiên bản. |
| FR04-03 | Điều kiện tiên quyết | Kiểm tra điều kiện đã cấu hình trước khi cho phép thực hiện hoạt động. | NV, Hệ thống | M | Hoạt động bị khóa nếu chưa đủ điều kiện; khi đạt, hệ thống cho phép truy cập và giải thích yêu cầu chưa đạt. |
| FR04-04 | Học video và tài liệu | Cung cấp giao diện xem video/tài liệu và ghi nhận tiến độ theo tiêu chí tương ứng. | NV | M | Video ghi nhận phần thời lượng thực sự đã xem theo khả năng hệ thống; tài liệu có cơ chế xác nhận theo cấu hình; không coi việc mở trang là bằng chứng đã học xong. |
| FR04-05 | Tiếp tục học | Lưu tiến độ từng hoạt động theo lượt ghi danh; cho phép quay lại và tiếp tục phiên học. | NV, Hệ thống | M | Sau đăng xuất/đóng trình duyệt và đăng nhập lại, NV thấy tiến độ đã được ghi nhận; không mất kết quả hoàn thành đã lưu. |
| FR04-06 | Lịch học Blended | Hiển thị lịch buổi đồng bộ, giảng viên, địa điểm/link, yêu cầu chuẩn bị và thời hạn liên quan. | NV, GV | M | NV thấy lịch lớp mình ghi danh; GV chỉ thấy buổi phụ trách; lịch điều chỉnh được cập nhật. |
| FR04-07 | Theo dõi tiến độ cá nhân | Hiển thị tỷ lệ hoàn thành, hoạt động còn thiếu, điểm và trạng thái học tập theo quyền. | NV | M | Tiến độ và trạng thái tương ứng dữ liệu chi tiết; khóa chưa đủ điều kiện không hiển thị là hoàn thành. |

#### B. Kiểm tra, bài tập và điểm danh

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR04-08 | Quản lý câu hỏi bài kiểm tra | Quản lý câu hỏi, lựa chọn, đáp án của từng bài kiểm tra trắc nghiệm theo quyền nội dung. Câu hỏi thuộc một bài kiểm tra; tái sử dụng bằng cách sao chép. *(cập nhật 1.1)* | GV, QLĐT | M | Câu hỏi hợp lệ được đưa vào quiz; đáp án đúng không bị hiển thị trái phép cho học viên trước khi được phép xem. |
| FR04-09 | Cấu hình đánh giá | Thiết lập quiz/bài tập: điểm đạt (thang 0–100), thời gian, số lần làm, hạn nộp, cho phép nộp lại và điều kiện hoàn thành. Cách tính điểm, hiện đáp án, xáo câu, loại tệp theo chính sách cố định PL-01 → PL-06. *(cập nhật 1.2)* | GV, QLĐT | M | Bài kiểm tra/bài tập gắn đúng hoạt động của phiên bản; thông số được kiểm tra hợp lệ trước khi xuất bản. |
| FR04-10 | Thực hiện bài kiểm tra | Cho phép NV bắt đầu, làm, nộp bài theo thời gian và số lượt được phép. | NV | M | Hệ thống ghi nhận lần làm, đáp án và kết quả; không vượt số lượt/thời gian quy định theo chính sách. |
| FR04-11 | Chấm điểm tự động | Chấm bài trắc nghiệm theo đáp án; điểm = số câu đúng / tổng số câu × 100; nhiều lần làm lấy điểm cao nhất; công bố đáp án theo PL-02. *(cập nhật 1.2)* | Hệ thống | M | Với bộ đáp án kiểm thử, điểm tính đúng; lần nộp trùng không tạo thêm kết quả sai. Hết lượt mà chưa đạt: điểm cao nhất là kết quả cuối của bài, không công nhận đạt, người học đi tiếp phần sau; khóa Self-paced không còn gì để làm thì tự kết thúc "chưa đạt" và được học lại bằng ghi danh mới. *(cập nhật 1.3)* |
| FR04-12 | Nộp bài tập | Cho phép NV gửi bài thực hành theo định dạng, hạn và điều kiện đã cấu hình. | NV | M | Bài nộp gắn đúng NV, lượt ghi danh và hoạt động; thời điểm nộp và trạng thái được lưu. |
| FR04-13 | Chấm bài và nhận xét | GV xem bài nộp của phạm vi phụ trách, nhập điểm và nhận xét, cập nhật kết quả hợp lệ. | GV | M | GV ngoài phạm vi không thể chấm; điểm ngoài thang bị từ chối; NV xem kết quả sau khi công bố theo quy định. |
| FR04-14 | Thực hiện buổi đào tạo | Cho phép GV truy cập danh sách lớp, lịch và học liệu của buổi học được phân công. | GV | M | GV có thể xem thông tin tổ chức của đúng lớp/buổi học phụ trách. |
| FR04-15 | Điểm danh học viên | Cho phép GV ghi nhận Có mặt, Vắng hoặc Vắng có phép; Vắng có phép bắt buộc ghi lý do và không tính là tham dự. Người đến muộn ghi Có mặt kèm ghi chú. *(cập nhật 1.5)* | GV | M | Điểm danh chỉ áp dụng đúng buổi/lớp và lượt ghi danh; không điểm danh NV ngoài lớp; chỉ yêu cầu khi cấu hình buổi học quy định. |
| FR04-16 | Theo dõi học viên | Hiển thị theo từng học viên/hoạt động tiến độ, bài kiểm tra, bài nộp, tham dự và kết quả trong phạm vi được phụ trách. | GV, QLĐT | M | GV theo dõi được lớp/khóa phụ trách; QLĐT theo dõi theo phạm vi quản lý; dữ liệu khớp với hồ sơ từng NV. |

#### C. Xét kết quả đào tạo

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR04-17 | Tổng hợp kết quả | Tổng hợp trạng thái hoạt động bắt buộc, điểm quiz/bài tập và yêu cầu tham dự theo cấu hình phiên bản khóa. | Hệ thống | M | Bỏ qua hoạt động tùy chọn trong điều kiện bắt buộc; chưa có kết quả chấm cần thiết thì không công nhận đạt. |
| FR04-18 | Công nhận hoàn thành | Tự động ghi nhận hoàn thành khi đầy đủ điều kiện; cập nhật thời điểm, kết quả và hồ sơ học tập. | Hệ thống | M | Lượt ghi danh đủ điều kiện được công nhận đúng một lần; thiếu điều kiện thì vẫn phản ánh yêu cầu còn thiếu. |
| FR04-19 | Chốt kết quả đào tạo | Khi cần kết thúc lớp/đợt, cho phép QLĐT xem kết quả tổng hợp và chốt theo chính sách đã được xác định. | QLĐT | M | Kết thúc lớp không tự động làm mọi người đạt; kết quả phải dựa trên dữ liệu đã ghi nhận và điều kiện áp dụng. |
| FR04-20 | Tiến độ chương trình | Tổng hợp tiến độ chương trình từ các khóa bắt buộc đã hoàn thành của người được giao. Khóa bắt buộc được tính đạt khi nhân viên có một ghi danh cùng khóa đào tạo (mọi phiên bản), kết quả Đạt, không bị hủy/rút; nếu chương trình không chấp nhận kết quả cũ thì ghi danh phải bắt đầu sau ngày giao chương trình. Không tính theo nguồn tạo ghi danh. *(cập nhật 1.1)* | NV, QLĐT, Hệ thống | M | Chương trình cập nhật trạng thái đúng khi một khóa thành phần hoàn thành; không công nhận hoàn thành nếu còn khóa bắt buộc chưa đạt. |

**Luồng liên quan:** AD04, AD05.

**Quy tắc cốt lõi**

- Tiến độ hoạt động, trạng thái khóa và kết quả đạt/không đạt phải được phân biệt.
- Không phải mọi khóa có bài kiểm tra, bài tập hoặc điểm danh.
- Học viên Blended có thể học tự chủ trước/sau buổi học theo cấu hình, không áp dụng cứng một trình tự.
- Chính sách thi lại, nộp lại, quá hạn, học bù và xác nhận không đạt cuối kỳ cần đặc tả thêm.
- AD04 minh họa tự học với đánh giá tự động. Bài tập cần chấm thủ công của Self-paced nếu triển khai sẽ dùng cùng cơ chế bài tập/giảng viên nhưng cần làm rõ phạm vi phân công người chấm.

### 2.4a. Chính sách đánh giá và diễn đàn cố định *(cập nhật 1.2)*

| Mã | Chính sách |
|---|---|
| PL-01 | Có nhiều lần làm quiz thì lấy **điểm cao nhất**. Hết lượt mà chưa đạt thì điểm đó là kết quả cuối của bài. *(cập nhật 1.3)* |
| PL-02 | Sau khi nộp, học viên thấy điểm và câu đúng/sai của mình; **đáp án đúng** chỉ hiện khi đã Đạt hoặc đã dùng hết số lần làm. |
| PL-03 | Thứ tự câu hỏi luôn được xáo trộn ở mỗi lần làm. |
| PL-04 | Quiz và bài tập dùng chung thang điểm **0–100**; điểm đạt cấu hình theo thang này. |
| PL-05 | Mọi câu hỏi cùng trọng số; điểm = số câu đúng / tổng số câu × 100; câu nhiều đáp án chỉ tính đúng khi chọn đủ và đúng. |
| PL-06 | Loại tệp được nộp/đính kèm theo cấu hình hệ thống chung (cấu hình triển khai, NFR-P06). |
| PL-07 | Khi diễn đàn đang mở, mọi thành viên được tạo chủ đề, phản hồi và đính kèm một tệp; GV/QLĐT kiểm soát bằng ẩn bài, chuyển chỉ đọc hoặc tắt diễn đàn. |

### 2.5. F05 — Quản lý diễn đàn khóa đào tạo

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR05-01 | Cấu hình diễn đàn | Bật/tắt diễn đàn cho khóa đào tạo, lớp hoặc cả hai đối với Blended; thiết lập quyền đăng, đính kèm và trạng thái hoạt động. Mỗi khóa tối đa một diễn đàn chung, mỗi lớp tối đa một diễn đàn riêng. *(cập nhật 1.1)* | QLĐT | M | Self-paced có diễn đàn chung nếu bật; diễn đàn riêng lớp chỉ phục vụ lớp được chỉ định. |
| FR05-02 | Xem chủ đề | Hiển thị danh sách chủ đề, nội dung, trạng thái, người tạo và tìm kiếm/lọc trong phạm vi truy cập. | NV, GV, QLĐT | M | Người ngoài khóa/lớp không được truy cập diễn đàn riêng; nội dung đã ẩn không hiển thị cho người không có quyền. |
| FR05-03 | Tạo chủ đề | Cho phép thành viên tạo chủ đề trao đổi/hỏi đáp với tiêu đề, nội dung và tối đa một tệp đính kèm khi diễn đàn đang mở (PL-07). *(cập nhật 1.2)* | NV, GV, QLĐT | M | Bài viết được lưu đúng diễn đàn và người tạo; không tạo được chủ đề khi diễn đàn chỉ đọc. |
| FR05-04 | Phản hồi và chỉnh sửa | Cho phép phản hồi chủ đề, chỉnh sửa nội dung do mình tạo. Thông báo phản hồi gửi mặc định đến người tạo chủ đề, người đã phản hồi trong chủ đề và GV phụ trách; không có chức năng theo dõi diễn đàn. Mỗi bài viết tối đa một tệp đính kèm. *(cập nhật 1.1)* | NV, GV, QLĐT | M | Phản hồi gắn đúng chủ đề; người dùng không được sửa bài của người khác trái quyền. |
| FR05-05 | Đánh dấu giải đáp | Cho phép đánh dấu câu hỏi đã được giải quyết; GV có thể xác nhận chuyên môn theo phạm vi phụ trách. | NV (chủ đề của mình), GV, QLĐT | M | Câu trả lời được chọn phải thuộc đúng chủ đề; trạng thái giải đáp hiển thị đúng. |
| FR05-06 | Điều hành thảo luận | Cho phép ghim chủ đề, ẩn nội dung vi phạm và kiểm duyệt trong phạm vi được phân công. | GV, QLĐT | M | Quyền điều hành không mở rộng ra diễn đàn ngoài phạm vi của GV; thao tác kiểm duyệt được ghi nhận. |
| FR05-07 | Đóng/giới hạn diễn đàn | Cho phép chuyển diễn đàn sang chỉ đọc hoặc đóng theo cấu hình; bảo toàn tri thức và lịch sử. | QLĐT | M | Khi chỉ đọc, không đăng chủ đề/phản hồi mới; nội dung cũ vẫn truy cập theo quyền và chính sách. |

**Lưu ý:** Diễn đàn không phải mạng xã hội toàn doanh nghiệp. Việc hoàn thành khóa không mặc nhiên cần thảo luận; chỉ liên quan điểm hoàn thành nếu có yêu cầu riêng được xác định trong tương lai.

### 2.6. F06 — Báo cáo và hồ sơ đào tạo

| Mã | Chức năng | Yêu cầu chức năng | Tác nhân | Mức | Tiêu chí nghiệm thu |
|---|---|---|---|:---:|---|
| FR06-01 | Báo cáo triển khai | Thống kê khóa/lớp, lượt ghi danh, chưa bắt đầu, đang học, hoàn thành và quá hạn theo kỳ và đối tượng. Một ghi danh dùng chung cho nhiều chương trình chỉ được đếm một lần; quá hạn khóa tính theo hạn của ghi danh. *(cập nhật 1.1)* | QLĐT | M | Bộ lọc theo kỳ, khóa/lớp, phòng ban và hình thức trả đúng tập dữ liệu; số liệu không đếm trùng ngoài định nghĩa. |
| FR06-02 | Báo cáo kết quả học tập | Thống kê điểm và tỷ lệ đạt/không đạt, tỷ lệ hoàn thành; cho phép xem chi tiết phù hợp. | QLĐT | M | Các chỉ tiêu được tính theo định nghĩa thống nhất và đối chiếu được với dữ liệu ghi danh/kết quả. |
| FR06-03 | Báo cáo phòng ban và chương trình | Tổng hợp tiến độ/đào tạo theo phòng ban, chương trình và đối tượng được giao. Mỗi chương trình tính độc lập theo quy tắc FR04-20; quá hạn chương trình tính theo hạn của lượt giao chương trình; khóa được công nhận từ ghi danh khác có nhãn tương ứng. *(cập nhật 1.1)* | QLĐT | M | Kết quả phản ánh chính xác tập đối tượng theo bộ lọc; phân biệt hoàn thành khóa và hoàn thành chương trình. |
| FR06-04 | Báo cáo lớp phụ trách | Cho phép GV theo dõi danh sách, tiến độ, điểm danh và kết quả của lớp được phân công. | GV, QLĐT | M | GV chỉ thấy dữ liệu lớp phụ trách; số liệu khớp chi tiết từng học viên. |
| FR06-05 | Hồ sơ đào tạo cá nhân | Hiển thị lịch sử khóa/phiên bản, lớp nếu có, nguồn ghi danh, kết quả, ngày hoàn thành và trạng thái. | NV, QLĐT | M | NV xem hồ sơ của mình; QLĐT xem trong phạm vi quản lý; kết quả các phiên bản khác nhau không bị ghi đè. |
| FR06-06 | Xuất báo cáo | Cho phép xuất dữ liệu theo bộ lọc và phạm vi được cấp quyền dưới dạng XLSX hoặc CSV trong MVP. | QLĐT | S | File xuất mở được, có tiêu đề cột, định dạng dữ liệu nhất quán; số liệu và đối tượng khớp bộ lọc hiển thị. |

#### Chỉ tiêu báo cáo đề xuất

| Mã | Chỉ tiêu | Công thức/định nghĩa |
|---|---|---|
| KPI-01 | Số lượt ghi danh | Đếm lượt ghi danh hợp lệ trong kỳ/đối tượng được chọn. Nếu thống kê người duy nhất, sử dụng chỉ tiêu riêng. |
| KPI-02 | Tỷ lệ hoàn thành | Số lượt ghi danh đã hoàn thành / tổng lượt ghi danh hợp lệ trong tập thống kê × 100%. |
| KPI-03 | Tỷ lệ đạt | Số lượt có kết quả đạt / số lượt đã có kết quả đánh giá cuối cùng hợp lệ × 100%. |
| KPI-04 | Tỷ lệ quá hạn chưa hoàn thành | Số lượt có hạn đã qua và chưa hoàn thành / tổng lượt hợp lệ có hạn trong tập thống kê × 100%. |
| KPI-05 | Tỷ lệ tham dự | Số lượt tham dự đáp ứng quy định / số lượt học viên được yêu cầu tham dự × 100%. |
| KPI-06 | Tỷ lệ hoàn thành chương trình | Số lượt giao chương trình hoàn thành / tổng lượt giao chương trình hợp lệ × 100%. |

Phải xác định cùng kỳ thống kê, đơn vị đếm, trạng thái loại trừ (hủy/rút học) và phạm vi quyền truy cập. Khi mẫu số bằng 0, hiển thị "Không có dữ liệu" hoặc ký hiệu N/A thay vì tính sai thành 0%.

## 3. Ma trận tổng hợp quyền chức năng

| Nhóm chức năng | NV | GV | QLĐT | QTH |
|---|---|---|---|---|
| Đăng nhập, hồ sơ, thông báo | Có | Có | Có | Có |
| Tài khoản, tổ chức, quyền | — | — | — | Quản lý (gán vai trò cố định) |
| Khóa đào tạo, học liệu | Học nội dung được ghi danh | Xây dựng trong phạm vi phụ trách | Quản lý, phân công, duyệt và xuất bản | — |
| Kho tài liệu | Xem/tải theo quyền | Tra cứu, biên soạn và gửi duyệt | Quản lý, công bố, cấp quyền | Cấu hình lưu trữ |
| Chương trình, lớp, phân công | Xem nhiệm vụ, tự đăng ký | Xem lớp phụ trách | Tổ chức và quản lý | — |
| Học tập và đánh giá | Học, làm quiz, nộp bài | Điểm danh, chấm bài, theo dõi | Giám sát và chốt kết quả | — |
| Diễn đàn | Tham gia theo quyền | Tham gia, điều hành phạm vi phụ trách | Cấu hình, điều hành | — |
| Báo cáo và hồ sơ | Xem hồ sơ cá nhân | Xem lớp phụ trách | Tra cứu, thống kê và xuất báo cáo | Nhật ký kỹ thuật |

Dấu “—” nghĩa là không có quyền nghiệp vụ mặc định trong vai trò đó; một tài khoản có nhiều vai trò có thể thực hiện các quyền đã được gán, với phạm vi đối tượng phù hợp.

## 4. Yêu cầu phi chức năng

### 4.1. Giả định tải và phương pháp đo

Các ngưỡng sau chỉ là đề xuất làm cơ sở thiết kế/kiểm thử MVP, phải hiệu chỉnh sau khảo sát số lượng nhân viên, loại video, mạng nội bộ, hạ tầng và mức sử dụng thực tế.

| Thông số thử nghiệm | Mức đề xuất |
|---|---|
| Tài khoản nhân viên | Bộ dữ liệu thử nghiệm 1.000 tài khoản |
| Tải đồng thời cơ sở | 100 người dùng hoạt động đồng thời |
| Dữ liệu đào tạo thử | 200 khóa đào tạo, 10.000 lượt ghi danh và lịch sử đánh giá/phản hồi tương ứng |
| Mạng kiểm thử hiệu năng giao diện | Mạng ổn định, tối thiểu 20 Mbps cho máy khách thử nghiệm; ghi nhận cấu hình máy chủ và máy khách |
| Thiết bị mục tiêu | Máy tính để bàn/laptop và trình duyệt web trên thiết bị di động |
| Cách đo | Đo percentile 95 (p95) trên tải đã xác định; tách thao tác upload/download video, tác vụ báo cáo lớn khỏi yêu cầu phản hồi thao tác thông thường |

Không khẳng định các số liệu tải trên phản ánh quy mô thực tế BRAVO.

### 4.2. Tính hiệu năng và khả năng mở rộng

| Mã | Yêu cầu | Tiêu chí đo/kiểm thử đề xuất | Mức |
|---|---|---|:---:|
| NFR-P01 | Phản hồi thao tác thông thường | p95 ≤ 2 giây đối với danh sách, tìm kiếm, mở trang nội dung (không tính tải video/tệp lớn) và thao tác cập nhật thông thường ở tải cơ sở. | M |
| NFR-P02 | Hiệu năng báo cáo | Báo cáo thống kê phổ biến p95 ≤ 5 giây; xuất bộ dữ liệu thử nghiệm 10.000 dòng ≤ 15 giây hoặc hiển thị tiến độ xử lý, không khóa giao diện. | S |
| NFR-P03 | Xử lý ghi danh đồng thời | Kiểm thử nhiều yêu cầu đồng thời cho lớp còn ít chỗ. Không tạo ghi danh trùng hoặc vượt sức chứa; phản hồi xác định rõ kết quả. | M |
| NFR-P04 | Truyền tải học liệu | Hỗ trợ tải/phát video theo cơ chế phù hợp; mục tiêu bắt đầu phát ≤ 5 giây trong điều kiện mạng thử nghiệm với video đã được chuẩn bị phục vụ phát trực tuyến. | S |
| NFR-P05 | Mở rộng dữ liệu | Khi tăng dữ liệu đào tạo, có phân trang, lọc và chỉ mục phù hợp; kiểm thử với 10.000 lượt ghi danh không làm sai kết quả hoặc tải toàn bộ dữ liệu vào giao diện. | M |
| NFR-P06 | Dung lượng tệp | Giới hạn kích thước, loại tệp và dung lượng lưu trữ được cấu hình ở tầng hệ thống, phù hợp với chính sách tài nguyên. | M |

### 4.3. Bảo mật, quyền riêng tư và an toàn dữ liệu

Tham chiếu OWASP Application Security Verification Standard (ASVS 5.0.0) để xây dựng tiêu chí kiểm thử kiểm soát bảo mật ứng dụng web. Đây là tài liệu tham khảo, không phải tuyên bố hệ thống đã đạt chứng nhận ASVS.

| Mã | Yêu cầu | Tiêu chí đo/kiểm thử đề xuất | Mức |
|---|---|---|:---:|
| NFR-S01 | Xác thực an toàn | Mật khẩu không lưu dạng văn bản thuần; sử dụng cơ chế băm mật khẩu phù hợp qua thư viện tin cậy. Không ghi mật khẩu/token vào nhật ký. | M |
| NFR-S02 | Quản lý phiên | Phiên đăng nhập có cơ chế hết hạn, đăng xuất, thu hồi khi tài khoản bị khóa theo chính sách. | M |
| NFR-S03 | Phân quyền phía máy chủ | Mọi tài nguyên và thao tác nhạy cảm được kiểm tra vai trò, đối tượng và phạm vi tại máy chủ, không chỉ ẩn nút trên giao diện. | M |
| NFR-S04 | Kiểm soát khóa/lớp/tài liệu | Thử sửa ID trong đường dẫn hoặc API để truy cập lớp, hồ sơ, diễn đàn và tệp không được phép. Hệ thống từ chối, không rò rỉ nội dung. | M |
| NFR-S05 | Bảo vệ đường truyền | Môi trường triển khai sử dụng HTTPS; không truyền thông tin xác thực hoặc dữ liệu nội bộ qua kết nối công khai không mã hóa. | M |
| NFR-S06 | Đầu vào và truy vấn | Kiểm tra dữ liệu ở máy chủ; dùng truy vấn tham số hóa hoặc cơ chế ORM phù hợp, xử lý nội dung hiển thị để ngăn chèn mã và khai thác đầu vào. | M |
| NFR-S07 | Kiểm soát tệp tải lên | Kiểm tra loại, kích cỡ, tên/tính chất tệp phù hợp; lưu tệp ở vùng kiểm soát truy cập, không thực thi tệp người dùng tải lên. | M |
| NFR-S08 | Bảo vệ thao tác thay đổi dữ liệu | Các yêu cầu thay đổi trạng thái/phân quyền/chấm bài được bảo vệ trước yêu cầu giả mạo theo cơ chế xác thực của ứng dụng; không dùng thao tác chỉ đọc để sửa dữ liệu. | M |
| NFR-S09 | Kiểm soát cố gắng đăng nhập | Có giới hạn hoặc cơ chế giảm thiểu thử đăng nhập liên tiếp theo cấu hình; phản hồi không tiết lộ thông tin tài khoản không cần thiết. | M |
| NFR-S10 | Tối thiểu hóa dữ liệu | Chỉ thu thập các thuộc tính nhân viên cần cho nghiệp vụ; thông tin điểm, hồ sơ học tập và tài liệu nội bộ chỉ hiển thị theo quyền. | M |
| NFR-S11 | Nhật ký kiểm soát | Ghi nhận các sự kiện nhạy cảm (phân quyền, xuất bản, thay đổi kết quả, hủy lớp) với người thao tác, thời gian và đối tượng; giới hạn quyền xóa/sửa nhật ký. | M |

### 4.4. Tính toàn vẹn và nhất quán dữ liệu

| Mã | Yêu cầu | Tiêu chí đo/kiểm thử đề xuất | Mức |
|---|---|---|:---:|
| NFR-D01 | Toàn vẹn tham chiếu | Lớp, ghi danh, buổi, hoạt động, điểm danh và đánh giá phải tham chiếu đúng dữ liệu liên quan. Thử tạo dữ liệu sai khóa/lớp phải bị chặn. | M |
| NFR-D02 | Tính nguyên tử | Các thao tác quan trọng như ghi danh và chốt kết quả được thực hiện nhất quán; nếu lỗi giữa chừng không để lại trạng thái nghiệp vụ một phần ngoài dự kiến. | M |
| NFR-D03 | Chống ghi nhận trùng | Tải lại trang, gửi lại yêu cầu ghi danh/nộp quiz hoặc cập nhật kết quả không tạo bản ghi trùng ngoài chính sách. | M |
| NFR-D04 | Bảo toàn lịch sử | Cập nhật hoặc ngừng công bố khóa/tài liệu không làm mất kết quả và dữ liệu tham chiếu lịch sử; tách phiên bản khi thay đổi đáng kể nội dung đã sử dụng. | M |
| NFR-D05 | Tính chính xác kết quả | Tỷ lệ tiến độ, điểm và chỉ tiêu báo cáo khớp dữ liệu gốc theo quy tắc tính. Kiểm chứng bằng bộ dữ liệu có đáp án/giá trị kỳ vọng. | M |
| NFR-D06 | Thời gian thống nhất | Lưu thời điểm có định dạng nhất quán, hiển thị theo múi giờ áp dụng của doanh nghiệp (mặc định đề xuất Asia/Ho_Chi_Minh). | M |

### 4.5. Tính sẵn sàng, tin cậy và phục hồi

| Mã | Yêu cầu | Tiêu chí đo/kiểm thử đề xuất | Mức |
|---|---|---|:---:|
| NFR-R01 | Sẵn sàng của hệ thống | Mục tiêu đề xuất 99,0% trong khung giờ làm việc đã xác định, đo theo tháng và công bố rõ cách tính thời gian bảo trì. Không phải SLA hiện hành của BRAVO. | S |
| NFR-R02 | Sao lưu | Sao lưu định kỳ CSDL và các tệp học liệu cần thiết; bảo vệ bản sao lưu, có cơ chế kiểm tra việc sao lưu thành công. Mục tiêu MVP: ít nhất một bản/ngày. | M |
| NFR-R03 | Khôi phục | Mức đề xuất RPO ≤ 24 giờ, RTO ≤ 8 giờ tùy hạ tầng; thực hiện ít nhất một bài kiểm tra khôi phục CSDL và học liệu trên môi trường kiểm thử. | S |
| NFR-R04 | Bảo toàn tiến độ | Khi gián đoạn trình duyệt/kết nối, tiến độ đã được máy chủ xác nhận vẫn còn; thông báo rõ trạng thái chưa lưu hoặc yêu cầu thực hiện lại nếu cần. | M |
| NFR-R05 | Xử lý lỗi | Lỗi nghiệp vụ và lỗi kỹ thuật được thông báo rõ, không tiết lộ thông tin hệ thống nhạy cảm; có nhật ký để chẩn đoán. | M |

### 4.6. Tính dễ sử dụng, khả năng tiếp cận và tương thích

| Mã | Yêu cầu | Tiêu chí đo/kiểm thử đề xuất | Mức |
|---|---|---|:---:|
| NFR-U01 | Ngôn ngữ và thuật ngữ | Giao diện tiếng Việt nhất quán; nhãn Self-paced/Blended, trạng thái, lịch và hạn học dễ hiểu. | M |
| NFR-U02 | Điều hướng theo vai trò | Người dùng có menu phù hợp quyền; có thể tìm thấy nhiệm vụ học, lịch học, khóa của tôi và hồ sơ mà không phải qua màn hình quản trị không liên quan. | M |
| NFR-U03 | Phản hồi thao tác | Thao tác quan trọng có phản hồi thành công/thất bại; nút gửi không tạo yêu cầu trùng; xác nhận trước hành vi hủy/ngừng công bố. | M |
| NFR-U04 | Responsive | Giao diện học viên có thể sử dụng ở chiều rộng màn hình từ 360 px; kiểm thử trên màn hình desktop và mobile không che nút thao tác hoặc tràn nội dung trọng yếu. | M |
| NFR-U05 | Khả năng tiếp cận | Tham khảo WCAG 2.2: văn bản có tương phản phù hợp, nhãn biểu mẫu rõ, thao tác chính dùng được với bàn phím, trạng thái không chỉ thể hiện bằng màu; đánh giá các tiêu chí áp dụng. | S |
| NFR-U06 | Tương thích trình duyệt | Kiểm thử chức năng chính trên phiên bản ổn định hiện hành của Chrome và Edge, cùng một trình duyệt di động phổ biến. Không cam kết hỗ trợ trình duyệt đã lỗi thời. | M |
| NFR-U07 | Tìm kiếm và phân trang | Các danh sách lớn hỗ trợ tìm, lọc và phân trang; giữ bộ lọc hợp lý khi quay lại danh sách. | M |

### 4.7. Khả năng bảo trì, kiểm thử và triển khai

| Mã | Yêu cầu | Tiêu chí đo/kiểm thử đề xuất | Mức |
|---|---|---|:---:|
| NFR-M01 | Kiến trúc có phân tách trách nhiệm | Tách chức năng quản trị, khóa/lớp, ghi danh, học tập, đánh giá, tài liệu, diễn đàn và báo cáo ở mức module/service phù hợp quy mô MVP. | M |
| NFR-M02 | Cấu hình thay vì gán cứng | Điều kiện hoàn thành, hạn mặc định, điểm đạt, số lượt thi và sức chứa được quản lý theo cấu hình nghiệp vụ. | M |
| NFR-M03 | Kiểm thử hồi quy | Có bộ ca kiểm thử cho 5 AD, quyền truy cập, trạng thái, con đường chính và ngoại lệ; kiểm tra lại khi thay đổi logic quan trọng. | M |
| NFR-M04 | Môi trường triển khai | Tách dữ liệu thử nghiệm và dữ liệu thực; thông tin kết nối, khóa bí mật và cấu hình môi trường không được commit công khai. | M |
| NFR-M05 | Tài liệu kỹ thuật | Có hướng dẫn cài đặt, cấu hình, migration CSDL, sao lưu và mô tả cấu trúc dữ liệu/API chính phục vụ vận hành. | M |
| NFR-M06 | Khả năng quan sát | Có log lỗi và thông tin phục vụ theo dõi thao tác quan trọng; lọc được theo thời gian/sự kiện mà không ghi dữ liệu nhạy cảm không cần thiết. | S |

## 5. Quy tắc nghiệp vụ và ràng buộc dữ liệu trọng yếu

| Mã | Quy tắc | Yêu cầu liên quan |
|---|---|---|
| BR-01 | Chỉ khóa/phiên bản xuất bản được triển khai. | FR02-07, FR02-08, FR03-02–05 |
| BR-02 | Self-paced không cần ClassId, Blended phải có ClassId của lớp đúng phiên bản. | FR02-06, FR03-03, FR03-07–09 |
| BR-03 | Khóa đào tạo định nghĩa nội dung/thời lượng; lớp có ngày tổ chức; ghi danh có ngày học, hạn cá nhân và ngày hoàn thành. | FR02-02, FR03-03–04, FR03-09 |
| BR-04 | GV phụ trách nội dung và GV giảng dạy lớp/buổi học là hai loại phân công khác nhau. | FR02-03, FR03-04, FR04-13–16 |
| BR-05 | Một tài khoản có nhiều vai trò nhưng quyền thao tác phải giới hạn theo phạm vi. | FR01-08, NFR-S03–04 |
| BR-06 | Không ghi danh trùng trái chính sách; không vượt sức chứa lớp giới hạn. | FR03-08, FR03-09, NFR-P03, NFR-D03 |
| BR-07 | ActivityProgress, QuizAttempts và kết quả phải thuộc đúng lượt ghi danh/phiên bản hoạt động. | FR04-05, FR04-10–11, NFR-D01 |
| BR-08 | Điểm danh chỉ ghi cho học viên ghi danh vào lớp chứa buổi học. | FR04-15, NFR-D01 |
| BR-09 | Hoàn thành khóa khi đáp ứng tất cả điều kiện bắt buộc đã cấu hình; không đồng nhất 100% truy cập với đạt. | FR04-17–19 |
| BR-10 | Khóa hoặc tài liệu được cập nhật không làm thay đổi lịch sử chương trình đã ghi danh/chấm điểm trái quy tắc phiên bản. | FR02-09, FR02-11, NFR-D04 |
| BR-11 | Tài liệu trong khóa không mặc nhiên được công bố vào kho; quyền truy cập tệp phải được kiểm soát theo ngữ cảnh. | FR02-05, FR02-12–16, NFR-S04 |
| BR-12 | Diễn đàn chung thuộc khóa; diễn đàn lớp phải thuộc đúng lớp của khóa, quyền tham gia theo phạm vi. | FR05-01–07 |
| BR-13 | Kết thúc phiên học không đồng nghĩa rút học hoặc hoàn thành khóa. | FR04-05, FR04-17–18 |
| BR-14 | Báo cáo phải nhất quán về phạm vi, thời gian, đơn vị đếm và mẫu số. | FR06-01–06, NFR-D05 |
| BR-15 | *(cập nhật 1.1)* Mỗi nhân viên có tối đa một ghi danh đang hiệu lực (Chưa bắt đầu/Đang học) cho cùng một khóa đào tạo, bất kể nguồn. Giao khóa/chương trình khi đã có ghi danh đang hiệu lực hoặc đã Đạt thì dùng chung; đã Không đạt/hủy/rút thì tạo ghi danh mới. | FR03-08, FR03-09, NFR-D03 |
| BR-16 | *(cập nhật 1.1)* Ghi danh thuộc về nhân viên và khóa đào tạo; nhiều chương trình có thể cùng công nhận một ghi danh. Tiến độ chương trình tính theo nhân viên + khóa đào tạo, không theo nguồn tạo ghi danh. | FR04-20, FR06-03 |

## 6. Truy vết yêu cầu với các Activity Diagram

| Activity Diagram | Yêu cầu chức năng chủ yếu | Kết quả nghiệp vụ |
|---|---|---|
| AD01 – Xây dựng và xuất bản khóa đào tạo | FR02-02–10, FR01-05, FR04-08–09 | Phiên bản khóa Nháp/Chờ duyệt/Đã xuất bản, phân công GV và lịch sử duyệt |
| AD02 – Tổ chức và phân công đào tạo | FR03-01–05, FR03-08–12, FR01-05 | Lớp đã lập lịch, phân công và ghi danh hoặc khóa/lớp mở đăng ký |
| AD03 – Đăng ký khóa đào tạo | FR03-05–08, FR03-12, FR01-05 | Lượt ghi danh hợp lệ hoặc thông báo lý do từ chối |
| AD04 – Tham gia học tập Self-paced | FR04-01–05, FR04-07, FR04-10–11, FR04-17–18 | Tiến độ, kết quả quiz và kết quả hoàn thành |
| AD05 – Tham gia học tập Blended | FR04-01–18, FR04-20 | Tiến độ tự học, kết quả tham dự, bài tập, quiz và hoàn thành |

Nhóm diễn đàn, kho tài liệu và báo cáo được thể hiện trong Use Case và yêu cầu chức năng, không phát sinh Activity Diagram ngoài bộ 5 quy trình đã chốt.

## 7. Kịch bản nghiệm thu nghiệp vụ trọng yếu

| Mã | Kịch bản kiểm thử | Kết quả kỳ vọng | Yêu cầu chính |
|---|---|---|---|
| AT-01 | QLĐT tạo khóa Nháp và phân công GV; GV xây dựng nội dung, gửi duyệt hợp lệ. | Trạng thái Chờ duyệt; thông báo đến QLĐT; khóa chưa được đăng ký. | FR02-02–08 |
| AT-02 | QLĐT yêu cầu chỉnh sửa; GV cập nhật và gửi lại; QLĐT xuất bản. | Lưu phản hồi, chuyển Nháp → Chờ duyệt → Đã xuất bản đúng trình tự. | FR02-07–08 |
| AT-03 | Thử triển khai khóa chưa xuất bản hoặc Blended thiếu hoạt động đồng bộ. | Hệ thống từ chối, chỉ rõ điều kiện chưa hợp lệ. | FR02-06, FR03-03 |
| AT-04 | Giao khóa Self-paced tới NV. | Tạo ghi danh không gắn lớp; NV nhìn thấy nhiệm vụ và hạn học. | FR03-02, FR03-09, FR03-12 |
| AT-05 | Mở lớp Blended, lập lịch và gán GV; thử nhập buổi ngoài thời gian lớp. | Lịch không hợp lệ bị từ chối; lịch hợp lệ được lưu trong đúng lớp. | FR03-03–04 |
| AT-06 | Nhiều NV đồng thời đăng ký lớp chỉ còn một chỗ. | Chỉ số lượng hợp lệ tương ứng sức chứa được ghi danh; không trùng/không vượt ngưỡng. | FR03-07–08, NFR-P03 |
| AT-07 | NV tự học, tạm dừng rồi đăng nhập lại. | Tiến độ đã lưu được bảo toàn; NV tiếp tục học từ dữ liệu hiện có. | FR04-04–05 |
| AT-08 | NV chưa đủ điều kiện tiên quyết và chưa đạt điểm quiz bắt buộc. | Không truy cập hoạt động khóa nếu chưa đủ; không công nhận hoàn thành trước khi đạt yêu cầu. | FR04-03, FR04-10–11, FR04-17–18 |
| AT-09 | GV ghi nhận vắng mặt hoặc chấm bài chưa đạt trong lớp Blended. | Hệ thống lưu kết quả thực tế; xét hoàn thành đúng cấu hình, không đánh dấu đạt khi còn thiếu điều kiện bắt buộc. | FR04-13, FR04-15, FR04-17–18 |
| AT-10 | GV ngoài phạm vi truy cập bài nộp, điểm danh hoặc học liệu khóa khác. | Từ chối từ phía máy chủ, không sửa hoặc tiết lộ dữ liệu trái quyền. | FR01-08, NFR-S03–04 |
| AT-11 | Cập nhật phiên bản tài liệu hoặc phiên bản khóa đã có người học. | Lịch sử ghi danh và kết quả cũ không thay đổi ngoài ý muốn. | FR02-09, FR02-11, NFR-D04 |
| AT-12 | NV tham gia diễn đàn lớp khác hoặc tải tài liệu ngoài quyền. | Từ chối truy cập; tài nguyên không bị rò rỉ qua URL trực tiếp. | FR02-13, FR05-02, NFR-S04 |
| AT-13 | Báo cáo theo kỳ/phòng ban, so với bộ dữ liệu kỳ vọng. | Số liệu, mẫu số KPI và file xuất đúng bộ lọc và phạm vi. | FR06-01–06, NFR-D05 |
| AT-14 | Kiểm thử khôi phục từ bản sao lưu. | CSDL và học liệu cần thiết được khôi phục nhất quán trên môi trường thử nghiệm. | NFR-R02–03 |
| AT-15 | *(cập nhật 1.1)* NV đang học khóa SQL từ chương trình A; QLĐT giao chương trình B cũng chứa khóa SQL. NV hoàn thành và Đạt khóa SQL. | Không phát sinh ghi danh SQL thứ hai; cả A và B ghi nhận khóa SQL đạt; KPI-01 đếm một lượt; tiến độ hai chương trình cập nhật đúng. | FR03-09, FR04-20, BR-15, BR-16 |

## 8. Nội dung cần xác nhận trước khi chốt đặc tả kỹ thuật

- Quy mô tài khoản, tải đồng thời, hạ tầng lưu trữ video/tài liệu và khả năng mạng.
- Chính sách thời hạn khóa, quá hạn, gia hạn, học bù, thi lại, nộp lại và tái ghi danh.
- Chính sách xử lý khi lớp đầy, đăng ký cần phê duyệt, rút học và chuyển lớp.
- Cách phân công nhiều khóa Blended trong một chương trình.
- *(cập nhật 1.1)* Kết quả đã học trước đó mặc định được công nhận (BR-16); cần xác nhận có giới hạn thời hiệu công nhận và có bắt buộc học lại khi khóa có phiên bản mới hay không.
- Chi tiết tiêu chí chấm điểm, xếp loại hoặc chứng nhận nếu doanh nghiệp yêu cầu.
- Phạm vi quyền truy cập diễn đàn khi NV đã hoàn thành hoặc rời lớp; lưu giữ tài liệu và thông tin cá nhân.
- Quy trình duyệt phiên bản nội dung, quyền xem/tải học liệu hạn chế.
- Mức độ đáp ứng hiệu năng, sẵn sàng, phục hồi và tiếp cận sau khi xác định môi trường triển khai thực tế.

## 9. Tài liệu căn cứ

### Nội bộ của bộ thiết kế

- `BRAVO-LMS-Scope.md` — phạm vi và mô hình nghiệp vụ ban đầu.
- `BRAVO-LMS-BFD-UseCase-PhanRa.drawio` — BFD rút gọn 6 nhóm và các Use Case đã cập nhật.
- `BRAVO-LMS-5-Activity-Diagram.drawio` — bộ 5 sơ đồ hoạt động.
- `BRAVO-LMS-Mo-Ta-5-Quy-Trinh.md` — đặc tả mô tả các quy trình.
- `BRAVO-LMS-Thong-Nhat-Nghiep-Vu-27-Bang.md` — thống nhất nghiệp vụ theo phương án CSDL 27 bảng (bổ sung ở phiên bản 1.1, cập nhật 1.2).
- `BRAVO-LMS-Dac-Ta-CSDL-27-Bang.md` — đặc tả chi tiết cơ sở dữ liệu 27 bảng.

Khi tên nhóm chức năng khác nhau giữa bản scope ban đầu và bản sơ đồ cập nhật, dùng BFD 6 nhóm hiện tại làm cấu trúc chính.

### Tài liệu tham khảo cho yêu cầu phi chức năng

- [OWASP Application Security Verification Standard (ASVS), phiên bản 5.0.0](https://asvs.owasp.org/) — tham khảo kiểm soát và kiểm thử bảo mật ứng dụng web.
- [W3C Web Content Accessibility Guidelines (WCAG) 2.2](https://www.w3.org/TR/WCAG22/) — tham khảo các tiêu chí tiếp cận nội dung và giao diện web.

Không tuyên bố hệ thống đã đáp ứng toàn bộ hoặc được chứng nhận theo các tiêu chuẩn tham khảo; cần thực hiện kiểm thử và đánh giá thực tế.

---

**Kết luận:** Tài liệu đặc tả yêu cầu chức năng theo 6 nhóm nghiệp vụ, kết hợp yêu cầu phi chức năng có tiêu chí đo lường và các kịch bản nghiệm thu. Đây là cơ sở để tiếp tục xây dựng đặc tả Use Case chi tiết, mô hình CSDL, kiến trúc ứng dụng và kế hoạch kiểm thử BRAVO LMS.
