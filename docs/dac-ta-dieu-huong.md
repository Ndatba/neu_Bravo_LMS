# BRAVO LMS — ĐẶC TẢ ĐIỀU HƯỚNG VÀ CẤU TRÚC MÀN HÌNH

**Phiên bản đề xuất:** 1.0  
**Ngày:** 12/12/2026  
**Phạm vi:** 4 vai trò, mô hình CSDL 27 bảng, Self-paced và Blended.  
**Mục đích:** Làm đầu vào cho thiết kế Figma, triển khai các trang giao diện và kiểm thử điều hướng. Tài liệu mô tả cấu trúc thông tin; không bổ sung nghiệp vụ hay bảng dữ liệu ngoài phạm vi đã thống nhất.

**Căn cứ:** Đặc tả yêu cầu BRAVO LMS (F01–F06), đặc tả chi tiết CSDL 27 bảng, các quy tắc BR và trao đổi về sidebar, báo cáo trong cuộc hội thoại này. Khi có khác biệt với đặc tả cũ, ưu tiên phương án CSDL 27 bảng. Các cách nhóm menu, tuyến đường và bố cục dưới đây là đề xuất giao diện.

---

## 1. Nguyên tắc tổ chức giao diện

- **Sidebar (thanh điều hướng dọc):** chứa mục nghiệp vụ cấp cao, chia theo nhóm nhiệm vụ. Nhãn nhóm chỉ để phân cách, không dẫn đến trang riêng. Mỗi mục có icon nét đơn giản và trạng thái đang chọn.
- **Topbar (thanh điều hướng ngang):** dùng chung cho bốn vai trò; hiển thị breadcrumb, thông báo, vai trò đang sử dụng và tài khoản.
- **Tab trong màn hình:** chứa các nội dung thuộc một đối tượng cụ thể, như Học viên, Buổi học, Điểm danh trong một lớp. Không đẩy mọi thao tác lên sidebar.
- **Dashboard:** là trang tổng quan và lối tắt đến công việc cần thực hiện, không thay thế các màn hình nghiệp vụ.
- **Các trung tâm tổng hợp:** Chấm bài, Lịch và Diễn đàn có thể dẫn sâu đến chức năng tương ứng của khóa/lớp; không tạo dữ liệu hoặc quy trình riêng trùng với màn hình chi tiết.
- **Quyền:** một tài khoản có thể có nhiều vai trò; hiển thị menu theo vai trò đã chọn. Mọi thao tác vẫn phải được kiểm tra quyền và phạm vi ở máy chủ.
- **Ưu tiên ngôn ngữ:** tên menu bằng tiếng Việt, ngắn gọn; dùng nhất quán “khóa đào tạo”, “phiên bản”, “lớp đào tạo”, “buổi học”, “ghi danh”, “chương trình đào tạo”.
- **Giao diện:** sidebar cố định hoặc thu gọn; breadcrumb rõ ràng; một nút hành động chính mỗi trang; tìm kiếm, lọc và phân trang phù hợp. Các nhóm/các mục vẫn đọc được khi thu nhỏ cửa sổ.

### 1.1. Topbar và các màn hình dùng chung

| Thành phần | Nội dung, thao tác | Quy tắc |
|---|---|---|
| Logo BRAVO LMS | Về Tổng quan của vai trò hiện tại; nút thu gọn sidebar | Giữ nguyên vai trò hiện tại |
| Breadcrumb | Ví dụ: Khóa đào tạo / ERP cơ bản / Phiên bản 2 / Nội dung | Có thể quay lại trang cha hợp lệ |
| Chuyển vai trò | Danh sách vai trò được gán: Nhân viên, Giảng viên, Quản lý đào tạo, Quản trị hệ thống | Chỉ hiển thị các vai trò thực sự được cấp; đổi không cần đăng nhập lại; kiểm tra quyền mỗi yêu cầu |
| Thông báo | Số chưa đọc; danh sách thông báo, loại, thời gian; tab Tất cả/Chưa đọc; đánh dấu đã đọc, mở tài nguyên liên quan | Không hiển thị dữ liệu ngoài quyền; nếu tài nguyên không còn truy cập được, thông báo rõ lý do |
| Tài khoản | Họ tên, mã nhân viên, phòng ban, chức danh, email, vai trò; vào hồ sơ, đổi mật khẩu, đăng xuất | Chỉ chỉnh sửa các thông tin cá nhân được phép; phòng ban, mã, vai trò do QTH quản lý; không mặc định có ảnh đại diện hoặc số điện thoại |
| Đăng nhập | Tên đăng nhập, mật khẩu, nút Đăng nhập; thông báo lỗi xác thực | Khóa tài khoản không được đăng nhập. Không thêm tự đăng ký tài khoản |

### 1.2. Quy ước trạng thái chung

| Đối tượng | Trạng thái hiển thị |
|---|---|
| Phiên bản khóa | Nháp, Chờ duyệt, Đã xuất bản, Ngừng công bố |
| Khóa | Đang sử dụng, Ngừng sử dụng/công bố (tách khỏi trạng thái phiên bản) |
| Tài liệu | Nháp, Chờ duyệt, Đã công bố, Ngừng công bố; phiên bản có trạng thái duyệt riêng |
| Chương trình | Nháp, Đang hoạt động, Ngừng sử dụng |
| Lớp | Nháp, Đã lập lịch, Đang diễn ra, Đã kết thúc, Đã hủy |
| Buổi học | Đã lập lịch, Đã thực hiện, Đã hủy |
| Ghi danh | Chưa bắt đầu, Đang học, Hoàn thành, Đã chốt chưa đạt, Đã rút học, Đã hủy |
| Kết quả ghi danh | Chưa có kết quả, Đạt, Không đạt |
| Hoạt động | Chưa bắt đầu, Đang thực hiện, Hoàn thành; khóa do tiên quyết là trạng thái hiển thị suy ra |
| Quiz | Đang làm, Đã nộp, Hết giờ |
| Bài nộp | Đã nộp/chờ chấm, Đã chấm |
| Điểm danh | Có mặt, Vắng, Vắng có phép (kèm lý do) |
| Quá hạn | Nhãn cảnh báo tính từ DueDate và trạng thái ghi danh đang hiệu lực; không phải một trạng thái lưu riêng |
| Mở đăng ký | Chưa mở/Đang mở/Đã đóng (tính từ lượt mở đăng ký, thời gian, quyền và trạng thái đối tượng); không phải trạng thái lớp |

---

## 2. Nhân viên (EMP)

### 2.1. Cấu trúc sidebar

```text
TỔNG QUAN
  Tổng quan
HỌC TẬP
  Khám phá khóa đào tạo
  Khóa đào tạo của tôi
  Chương trình đào tạo
  Lịch học
TRI THỨC
  Kho tài liệu
  Diễn đàn
KẾT QUẢ
  Hồ sơ đào tạo
```

| ID | Mục | Route đề xuất |
|---|---|---|
| NV-01 | Tổng quan | /employee/dashboard |
| NV-02 | Khám phá khóa đào tạo | /employee/catalog |
| NV-03 | Khóa đào tạo của tôi | /employee/my-courses |
| NV-04 | Chương trình đào tạo | /employee/learning-paths |
| NV-05 | Lịch học | /employee/calendar |
| NV-06 | Kho tài liệu | /employee/documents |
| NV-07 | Diễn đàn | /employee/forums |
| NV-08 | Hồ sơ đào tạo | /employee/transcript |

### NV-01. Tổng quan

**Mục đích:** Trả lời ngay: hôm nay tôi cần học gì, có việc nào sắp đến hạn, tiến độ của tôi ra sao?

- Header: lời chào, họ tên, phòng ban; nút “Tiếp tục học”.
- Chỉ số cá nhân: khóa đang học, khóa chưa bắt đầu, khóa hoàn thành, khóa quá hạn (đếm theo lượt ghi danh; nếu đếm theo khóa phải ghi nhãn rõ).
- Khu vực **Tiếp tục học:** 3–4 khóa đang học gần đây; tên, hình thức, % tiến độ, hạn nếu có, hoạt động tiếp theo, nút Tiếp tục.
- Khu vực **Việc cần làm:** quiz/bài tập/buổi học sắp đến hoặc hoạt động bắt buộc còn thiếu; sắp xếp theo hạn, dẫn vào đúng hoạt động. Không tạo bảng nhiệm vụ riêng.
- Khu vực **Lịch sắp tới:** thời điểm, lớp, buổi, địa điểm hoặc link và giảng viên; mở chi tiết lịch.
- Khu vực **Chương trình được giao:** tiến độ theo khóa bắt buộc; nhấp mở chương trình.
- Trạng thái chưa có nhiệm vụ: gợi ý khám phá khóa đào tạo; không hiển thị số liệu giả.

### NV-02. Khám phá khóa đào tạo

**Danh sách:** chỉ hiển thị nội dung được công bố trong phạm vi khám phá; nút đăng ký chỉ có hiệu lực với lượt mở đăng ký phù hợp.

- Bố cục thẻ khóa đào tạo hoặc danh sách; tìm theo tên/mã; lọc danh mục, hình thức Self-paced/Blended, đang mở đăng ký.
- Thẻ: tên, ảnh đại diện nếu có, mô tả ngắn, danh mục, hình thức, thời lượng dự kiến, giảng viên nội dung nếu được phân công, tình trạng đăng ký; nút Xem chi tiết.
- **Chi tiết khóa trước ghi danh:**
  - Tổng quan: mã/tên, mô tả, mục tiêu, đối tượng hướng đến, hình thức, thời lượng và hạn mặc định nếu có.
  - Nội dung: các chương, tên/loại hoạt động, tiêu chí hoàn thành; chỉ xem đề cương, không mở video, bài kiểm tra hoặc tệp riêng trước ghi danh.
  - Giảng viên: danh sách phụ trách nội dung.
  - Với Blended: danh sách lớp được mở đăng ký, mã lớp, thời gian, số chỗ còn nếu giới hạn, giảng viên, lịch dự kiến, địa điểm/link theo quyền. Chọn lớp trước khi đăng ký.
- **Đăng ký:** Self-paced xác nhận khóa/phiên bản đang công bố; Blended xác nhận lớp. Thành công chuyển vào Khóa đào tạo của tôi.
- Trường hợp đã có ghi danh hiệu lực: nút “Vào học”, không tạo ghi danh trùng. Nếu đầy lớp, hết thời gian mở, không đủ quyền hoặc ngừng công bố: giải thích lý do, không tự tạo danh sách chờ hoặc yêu cầu phê duyệt.

### NV-03. Khóa đào tạo của tôi

**Danh sách:**

- Tab: Tất cả / Đang học / Chưa bắt đầu / Hoàn thành / Lịch sử (đã chốt chưa đạt, đã rút, đã hủy).
- Bộ lọc: tên/mã khóa, hình thức, nguồn giao học/tự đăng ký, nhãn quá hạn, danh mục.
- Thẻ hoặc bảng: khóa và phiên bản, lớp nếu có, nguồn ghi danh, ngày ghi danh, hạn, % tiến độ, trạng thái, kết quả; hành động Vào học / Tiếp tục / Xem kết quả.
- Khóa chưa bắt đầu không có tiến độ giả; mỗi ghi danh lịch sử được phân biệt. Không nhân bản một khóa đang học chỉ vì khóa đó thuộc nhiều chương trình.

**Trang chi tiết không gian học tập** (dùng EnrollmentId làm ngữ cảnh):

| Tab | Nội dung |
|---|---|
| Tổng quan | Mục tiêu, phiên bản đang học, tiến độ, hạn, điều kiện hoàn thành và yêu cầu còn thiếu |
| Nội dung học | Cây chương/hoạt động, loại, bắt buộc/tùy chọn, hoàn thành/chưa hoàn thành, khóa bởi tiên quyết |
| Lịch học | Chỉ với Blended: lịch buổi, giảng viên, địa điểm/link, chuẩn bị, điểm danh cá nhân |
| Đánh giá | Danh sách quiz và bài tập; điểm, lần làm/nộp, hạn, trạng thái chờ chấm; mở chi tiết từng hoạt động |
| Diễn đàn | Diễn đàn chung khóa, diễn đàn riêng lớp nếu bật; dẫn tới NV-07 với đúng ngữ cảnh |
| Kết quả | Tiến độ và trạng thái, điều kiện đạt, điểm tổng nếu có, ngày hoàn thành, kết quả đã chốt |

**Màn hình thực hiện từng loại hoạt động:**

| Loại | Nội dung và thao tác |
|---|---|
| VIDEO | Trình phát, tên/mô tả, thời lượng, tỷ lệ đã xem hợp lệ, tiếp tục từ vị trí trước; điều kiện hoàn thành theo tỷ lệ xem cấu hình |
| DOCUMENT | Xem trước hoặc tải học liệu đúng quyền; nếu yêu cầu thì nút Xác nhận đã đọc |
| QUIZ | Màn hình trước khi làm: số câu, điểm đạt, thời gian, lượt còn lại. Khi làm: câu hỏi, lựa chọn, bộ đếm thời gian (nếu giới hạn), nộp bài. Sau nộp: điểm, đúng/sai của mình; đáp án đúng chỉ hiện theo PL-02. Lịch sử từng lần và điểm tốt nhất |
| ASSIGNMENT | Đề bài, hạn tính theo quy tắc, điểm đạt, cho phép nộp lại hay không; chọn tệp hợp lệ, nộp bài, trạng thái, lịch sử lần nộp, điểm và nhận xét |
| SESSION | Thông tin hoạt động đồng bộ, các buổi tương ứng, lịch chi tiết, địa điểm/link, yêu cầu chuẩn bị, kết quả điểm danh; học viên không tự điểm danh |

**Quy tắc hiển thị:**

- Self-paced không có tab lịch buổi đồng bộ hoặc lớp giả. Blended có cả tự học và lịch lớp, không ép mọi hoạt động theo cùng thứ tự nếu không cấu hình tiên quyết.
- Hiển thị lý do chưa mở (ví dụ “Hoàn thành Hoạt động 2 trước”), không chỉ làm mờ nút.
- Quiz xáo trộn câu hỏi; các câu cùng trọng số, thang 0–100, lấy điểm cao nhất qua các lần. Các chính sách cố định không phải màn hình cài đặt của học viên.
- Nộp muộn và quá hạn là thông tin tính toán, không tự tạo trạng thái mới. Cho phép truy cập/làm lại sau hạn theo quy tắc thực tế; không tự đặt quyền gia hạn.
- Khóa đã xuất bản phiên bản mới: người học tiếp tục đúng phiên bản ghi danh. Lịch sử không bị thay bằng phiên bản mới.
- Chỉ hệ thống công nhận hoàn thành hoặc QLĐT chốt kết quả; nhân viên không có nút tự xác nhận toàn khóa hoàn thành.

### NV-04. Chương trình đào tạo

- Danh sách các chương trình đã giao cho cá nhân; tìm kiếm theo tên/mã, lọc tiến độ và hạn.
- Thẻ chương trình: tên, mô tả, ngày giao, hạn, số khóa bắt buộc đã đạt/tổng số khóa bắt buộc, % hoàn thành, nhãn quá hạn nếu có.
- Chi tiết: mục tiêu, hạn, danh sách khóa theo thứ tự, nhãn bắt buộc/tùy chọn, khóa tiên quyết, trạng thái và kết quả được công nhận.
- Nút Vào học dẫn đến ghi danh hợp lệ đang dùng; nếu bị khóa bởi tiên quyết, nêu rõ khóa cần hoàn thành.
- Có thể thấy kết quả đạt từ lần học trước nếu được công nhận theo AcceptPriorResult; không tạo ghi danh giả chỉ để tính tiến độ.
- Tiến độ tính bằng khóa bắt buộc được công nhận, không lấy trung bình phần trăm học của các khóa. Một ghi danh hợp lệ có thể phục vụ nhiều chương trình (BR-15/BR-16).
- Chương trình chỉ được giao; không tự đăng ký chương trình như một khóa đào tạo. Không có lớp chương trình riêng.

### NV-05. Lịch học

- Chế độ tháng/tuần hoặc danh sách sắp tới, lọc theo khóa/lớp và loại sự kiện.
- Sự kiện: buổi học Blended của các lớp mà NV ghi danh; hạn học và hạn nộp bài nếu có, hiển thị khác màu so với buổi học.
- Chi tiết buổi: tên lớp, hoạt động, thời gian, giảng viên, địa điểm hoặc link, yêu cầu chuẩn bị, trạng thái buổi và điểm danh cá nhân.
- Thao tác: mở chi tiết khóa/buổi; mở link học trực tuyến nếu có quyền. Lớp/buổi đã hủy hiển thị phù hợp và không nhận học mới.
- Không cho NV sửa lịch, xác nhận điểm danh, đặt lịch phòng hoặc tự tạo cuộc họp. Hạn là dữ liệu suy ra/từ ghi danh, không lập lịch riêng.

### NV-06. Kho tài liệu

- Danh sách tài liệu đã công bố mà nhân viên có quyền: tiêu đề, danh mục, mô tả/từ khóa, loại tệp, phiên bản hiện hành nếu cần, thời điểm cập nhật.
- Tìm theo tiêu đề, từ khóa; lọc theo danh mục và loại tệp nếu suy được từ thông tin tệp.
- Chi tiết: thông tin tài liệu và tệp được cấp quyền; nút Xem trước (nếu hỗ trợ) / Tải xuống.
- Không có Tài liệu yêu thích, Lưu tài liệu, thao tác tải lên/ký duyệt hoặc tùy chỉnh quyền đối với NV.
- Quyền truy cập phải kiểm tra lại khi mở URL tải trực tiếp; tài liệu ngừng công bố không còn trong danh sách kho dùng chung, nhưng học liệu phiên bản cũ phục vụ người đang học theo quy định.

### NV-07. Diễn đàn

- Trang trung tâm liệt kê các diễn đàn chung của khóa hoặc riêng lớp mà NV được phép tham gia; hiển thị tên khóa/lớp, loại, chế độ mở/chỉ đọc, chủ đề gần nhất.
- Bộ lọc khóa/lớp, tìm kiếm tiêu đề/nội dung, đã/chưa giải đáp, chủ đề của tôi (truy vấn từ CreatedBy).
- Chi tiết diễn đàn: chủ đề được ghim, tiêu đề, người đăng, ngày đăng, số phản hồi và thời điểm hoạt động gần nhất tính từ phản hồi.
- Chi tiết chủ đề: nội dung, tệp, các phản hồi; câu trả lời được chấp nhận; nút tạo chủ đề, trả lời, sửa bài của mình, đánh dấu câu giải đáp cho chủ đề của mình.
- Diễn đàn mở: mỗi bài tối đa một tệp; chỉ đọc: xem, không tạo/trả lời/sửa theo chính sách; nội dung bị ẩn không hiển thị cho người không có quyền.
- Không có diễn đàn tự tạo toàn công ty, theo dõi/hủy theo dõi, chat riêng, reaction, xếp hạng. Thành viên không tự bật diễn đàn; QLĐT bật trong khóa/lớp.

### NV-08. Hồ sơ đào tạo

- Chỉ số tổng hợp cá nhân: số khóa hoàn thành, số lượt đạt/không đạt, tiến độ chương trình đã giao. Nếu trình bày thời lượng, ghi rõ “dự kiến”, không đồng nhất với giờ thực học.
- Bộ lọc: kỳ ngày ghi danh/ngày hoàn thành (ghi rõ trường ngày), danh mục, hình thức, kết quả.
- Bảng: mã/tên khóa, phiên bản, lớp nếu có, nguồn ghi danh, ngày ghi danh, hạn, ngày hoàn thành, tiến độ, kết quả và điểm nếu có.
- Chi tiết lịch sử: hoạt động/điểm/điểm danh thuộc ghi danh tương ứng, chỉ đọc theo quyền.
- Đầu ra HS-DT01: xem và có thể xuất PDF hồ sơ cá nhân theo mẫu đã đề xuất (tính năng xuất cho NV là đề xuất UI bổ sung, không đồng nghĩa NV có quyền xuất báo cáo toàn công ty).

---

## 3. Giảng viên (INS)

### 3.1. Cấu trúc sidebar

```text
TỔNG QUAN
  Tổng quan
NỘI DUNG ĐÀO TẠO
  Khóa đào tạo phụ trách
  Kho tài liệu
GIẢNG DẠY
  Lớp đào tạo phụ trách
  Lịch giảng dạy
  Chấm bài
TRAO ĐỔI VÀ THEO DÕI
  Diễn đàn
  Báo cáo
```

| ID | Mục | Route đề xuất |
|---|---|---|
| GV-01 | Tổng quan | /instructor/dashboard |
| GV-02 | Khóa đào tạo phụ trách | /instructor/courses |
| GV-03 | Kho tài liệu | /instructor/documents |
| GV-04 | Lớp đào tạo phụ trách | /instructor/classes |
| GV-05 | Lịch giảng dạy | /instructor/calendar |
| GV-06 | Chấm bài | /instructor/grading |
| GV-07 | Diễn đàn | /instructor/forums |
| GV-08 | Báo cáo | /instructor/reports |

**Ranh giới:** phân công nội dung khóa và phân công giảng viên lớp/buổi là các quyền khác nhau. GV khóa có quyền xây dựng nội dung và chấm bài Self-paced của khóa được giao; GV lớp/buổi có quyền theo dõi, điểm danh và đánh giá trong phạm vi hợp lệ. Không mặc nhiên có cả hai quyền. Muốn tham gia học cá nhân, chuyển vai trò Nhân viên nếu được cấp.

### GV-01. Tổng quan

- Chỉ số: khóa phụ trách nội dung, phiên bản nháp/chờ duyệt/yêu cầu sửa, lớp phụ trách, bài nộp chờ chấm, buổi sắp tới.
- Công việc ưu tiên: phiên bản cần chỉnh sửa (hiển thị ReviewNote nếu có); bài tập chờ chấm; tài liệu chờ hoàn thiện; hoạt động giảng dạy chưa đến.
- Lịch giảng dạy: tên lớp, buổi, thời gian, địa điểm/link, mở trang buổi.
- Danh sách khóa/lớp gần đây; lối tắt Tiếp tục biên soạn, Vào lớp, Chấm bài; mọi số đếm giới hạn theo phân công.
- Thông báo kiểm duyệt, thay đổi lịch và phản hồi diễn đàn mở từ topbar.

### GV-02. Khóa đào tạo phụ trách

- Danh sách khóa được phân công nội dung: mã/tên, danh mục, hình thức, phiên bản mới nhất/đang công bố, trạng thái phiên bản, thời điểm cập nhật; tìm kiếm, lọc và phân trang.
- Hành động: xem chi tiết, mở nháp, tạo phiên bản mới theo quyền, gửi duyệt. Không tạo khóa gốc, phân công GV khác, duyệt/xuất bản hoặc ngừng công bố nếu chỉ có vai trò GV.

**Trang chi tiết khóa/phiên bản:**

| Tab | Nội dung/thao tác |
|---|---|
| Thông tin chung | Mục tiêu, mô tả, danh mục, hình thức (theo khóa), giảng viên nội dung, thời lượng dự kiến và hạn mặc định của phiên bản; sửa trường phiên bản được phân quyền |
| Nội dung | Cây chương và hoạt động, thêm/sửa/sắp xếp chương/hoạt động khi Nháp; đặt bắt buộc/tùy chọn, thời lượng, tối đa một tiên quyết cùng phiên bản |
| Đánh giá | Danh sách hoạt động quiz/bài tập; mở editor câu hỏi/đề bài; không có ngân hàng dùng chung |
| Phiên bản và kiểm duyệt | Danh sách phiên bản, trạng thái, ghi chú thay đổi, thời điểm xuất bản, phản hồi duyệt gần nhất và lịch sử từ nhật ký phù hợp; tạo phiên bản mới, lưu nháp, gửi duyệt |
| Học viên Self-paced | Danh sách ghi danh đúng khóa Self-paced thuộc phạm vi; tiến độ, điểm, bài nộp; mở sang Chấm bài hoặc chi tiết học viên. Không suy rộng ra lớp Blended không được phân công |
| Diễn đàn | Diễn đàn chung của khóa được phụ trách nếu bật; vào GV-07 |

**Biên soạn hoạt động:**

- VIDEO/DOCUMENT: tệp riêng hoặc chọn đúng một phiên bản tài liệu kho; thiết lập thời lượng, tỷ lệ xem tối thiểu hoặc yêu cầu xác nhận đọc tùy loại.
- QUIZ: tạo câu hỏi thuộc quiz (một lựa chọn, nhiều lựa chọn, đúng/sai), phương án và đáp án, thứ tự soạn; thiết lập điểm đạt, giới hạn thời gian, số lượt làm. Thang 100, cùng trọng số, xáo trộn, lấy điểm cao nhất theo chính sách cố định.
- ASSIGNMENT: đề bài, hạn tương đối, cho phép nộp lại, điểm đạt; loại tệp theo cấu hình chung.
- SESSION: mô tả hoạt động đồng bộ, yêu cầu tham dự. Chỉ có ở Blended; lịch buổi thật do QLĐT tạo trong lớp.
- Kiểm tra khi gửi duyệt: đúng hình thức, học liệu, tiên quyết không vòng lặp, quiz có câu hỏi và các hoạt động hợp lệ. Thông báo lỗi tại trường/chương liên quan.
- Phiên bản PENDING ở chế độ xem chờ duyệt; PUBLISHED/ARCHIVED không sửa nội dung. Khi cần cập nhật, tạo phiên bản mới; giữ lịch sử ghi danh cũ.

### GV-03. Kho tài liệu

- Tab **Tra cứu tài liệu:** danh mục và tìm kiếm kho đã công bố được cấp quyền; xem/tải; chọn tài liệu khi biên soạn.
- Tab **Tài liệu của tôi:** tài liệu do GV tải lên; tiêu đề, danh mục, phiên bản, trạng thái, phản hồi kiểm duyệt, ngày cập nhật; lọc nháp/chờ duyệt/đã công bố/ngừng công bố.
- Màn tạo/sửa: tiêu đề, mô tả, danh mục, từ khóa, chọn tệp, phạm vi đề xuất; xác nhận tải lên; tạo phiên bản thay vì ghi đè tệp cũ.
- Chi tiết: xem phiên bản, ghi chú thay đổi, phản hồi kiểm duyệt; Lưu nháp, Gửi duyệt, Tạo phiên bản mới theo quyền.
- GV chỉ đề xuất tài liệu/phạm vi; QLĐT duyệt, công bố và quyết định phạm vi truy cập. Không có yêu thích. Không tự chỉnh sửa phiên bản đã được duyệt.

### GV-04. Lớp đào tạo phụ trách

- Danh sách lớp/buổi được giao; mã/tên lớp, khóa/phiên bản, ngày bắt đầu–kết thúc, số học viên, trạng thái, vai trò phụ trách; lọc theo thời gian/trạng thái/khóa.
- Khi chỉ được giao một buổi, chỉ hiển thị thông tin và chức năng cần thiết của phạm vi buổi; không cấp quyền chấm/đổi tất cả dữ liệu lớp chỉ vì nhìn thấy lớp.
- Nút Xem lớp hoặc Xem buổi.

**Chi tiết lớp:**

| Tab | Nội dung/thao tác |
|---|---|
| Tổng quan | Khóa, phiên bản, lịch, giảng viên, sĩ số và các chỉ số học tập trong phạm vi |
| Học viên | Danh sách mã/họ tên, trạng thái, tiến độ, bài đánh giá, kết quả; xem chi tiết từng ghi danh hợp lệ |
| Buổi học | Lịch từng buổi, hoạt động SESSION, giảng viên, địa điểm/link, chuẩn bị, trạng thái; mở chi tiết buổi phụ trách |
| Điểm danh | Chọn buổi hợp lệ, danh sách học viên của lớp; chọn Có mặt/Vắng/Vắng có phép (bắt buộc lý do), ghi chú, lưu; xem lịch sử |
| Đánh giá | Hoạt động quiz/bài tập, điểm và trạng thái theo học viên; chuyển tới chấm bài tập trong phạm vi |
| Kết quả | Tổng hợp tiến độ, điều kiện còn thiếu, trạng thái và kết quả từng học viên; xem báo cáo lớp |
| Diễn đàn | Diễn đàn riêng lớp nếu bật; mở GV-07 |

- Không tự mở lớp, giao học viên, thay phiên bản, kết thúc/hủy lớp hoặc chốt kết quả khóa. Điều chỉnh lịch do QLĐT thực hiện. GV ghi nhận điểm danh, điểm và nhận xét; hệ thống xét hoàn thành, QLĐT chốt kết quả khi cần.

### GV-05. Lịch giảng dạy

- Lịch tháng/tuần hoặc danh sách: chỉ các ClassSessions được phân công phụ trách hoặc thuộc phạm vi lớp được giao phù hợp với quyền.
- Bộ lọc ngày, khóa/lớp, trạng thái buổi.
- Mỗi sự kiện: tên lớp và buổi, bắt đầu/kết thúc, phòng học hoặc link, giảng viên, trạng thái.
- Chi tiết: yêu cầu chuẩn bị, học liệu liên quan, số học viên, danh sách buổi theo quyền; nút mở lớp, mở link, vào điểm danh.
- Không tự tạo buổi độc lập hoặc đổi lịch ngoài quyền; lịch thay đổi do QLĐT và được thông báo.

### GV-06. Chấm bài

- **Hàng đợi tổng hợp** từ AssignmentSubmissions, không tạo bài nộp riêng.
- Tab: Chờ chấm / Đã chấm; lọc khóa, lớp nếu có, hoạt động bài tập, học viên, ngày nộp, nộp muộn.
- Bảng: tên học viên, khóa/phiên bản/lớp, bài tập, lần nộp, thời điểm, tình trạng, điểm nếu có, nút Chấm/Xem.
- Chi tiết: đề bài, điểm đạt, thông tin học viên và lượt ghi danh, tệp bài nộp, lịch sử lần nộp; xem/tải tệp; nhập điểm 0–100, nhận xét và lưu kết quả.
- Chỉ chấm trong phạm vi phân công: Self-paced theo GV nội dung; Blended theo quyền GV lớp. Không sửa đáp án hoặc điểm quiz tự động qua màn này.
- Mọi lần nộp và chấm phải được giữ; nếu chấm lại hợp lệ ghi nhật ký. Không tự tạo trạng thái “đã nộp muộn”; tính từ hạn. Khi lưu điểm, hệ thống tính lại tiến độ/kết quả theo cấu hình.

### GV-07. Diễn đàn

- Danh sách diễn đàn chung khóa / riêng lớp thuộc phạm vi phụ trách, nhãn mở/chỉ đọc. Lọc tên khóa/lớp, chủ đề chưa giải đáp, mới cập nhật.
- Chi tiết chủ đề giống NV-07; GV trả lời, xác nhận câu giải đáp, ghim chủ đề, ẩn bài vi phạm trong phạm vi và ghi nhật ký.
- Khi ẩn/chấp nhận câu trả lời, hiển thị xác nhận; không sửa nội dung bài của người khác. Lý do/lịch sử thao tác truy vết qua AuditLogs nếu cần.
- GV không có nút tạo diễn đàn độc lập, bật/tắt hoặc đổi sang chỉ đọc; QLĐT cấu hình tại khóa/lớp.

### GV-08. Báo cáo

- Màn tổng hợp theo khóa/lớp được phụ trách; bộ lọc kỳ, khóa/lớp, trạng thái học tập.
- Thẻ chỉ tiêu: số lượt ghi danh hợp lệ, chưa bắt đầu, đang học, hoàn thành, chưa có kết quả, đạt/không đạt; tỷ lệ hoàn thành và tham dự đúng mẫu số.
- Báo cáo lớp: chọn lớp, bảng học viên, tiến độ, số buổi yêu cầu/tham dự, điểm và kết quả; xem chi tiết.
- Với Self-paced: xem tiến độ/kết quả của khóa được giao nội dung trong phạm vi, không có điểm danh.
- GV chỉ xem dữ liệu thuộc phân công; chức năng xuất báo cáo tổng hợp Excel/PDF là của QLĐT theo phạm vi đã chốt, không mặc nhiên mở quyền xuất toàn bộ cho GV.

---

## 4. Quản lý đào tạo (TM)

### 4.1. Cấu trúc sidebar

```text
TỔNG QUAN
  Tổng quan đào tạo
QUẢN LÝ NỘI DUNG
  Khóa đào tạo
  Kiểm duyệt nội dung
  Kho tài liệu
TỔ CHỨC ĐÀO TẠO
  Chương trình đào tạo
  Phân công đào tạo
  Lớp đào tạo
  Quản lý ghi danh
THEO DÕI VÀ ĐÁNH GIÁ
  Diễn đàn
  Hồ sơ đào tạo
  Báo cáo thống kê
```

| ID | Mục | Route đề xuất |
|---|---|---|
| QL-01 | Tổng quan đào tạo | /training/dashboard |
| QL-02 | Khóa đào tạo | /training/courses |
| QL-03 | Kiểm duyệt nội dung | /training/reviews |
| QL-04 | Kho tài liệu | /training/documents |
| QL-05 | Chương trình đào tạo | /training/learning-paths |
| QL-06 | Phân công đào tạo | /training/assignments |
| QL-07 | Lớp đào tạo | /training/classes |
| QL-08 | Quản lý ghi danh | /training/enrollments |
| QL-09 | Diễn đàn | /training/forums |
| QL-10 | Hồ sơ đào tạo | /training/transcripts |
| QL-11 | Báo cáo thống kê | /training/reports |

### QL-01. Tổng quan đào tạo

- Bộ lọc kỳ, phòng ban, hình thức; chỉ số lượt ghi danh, số khóa/lớp triển khai, tỷ lệ hoàn thành, tỷ lệ đạt, quá hạn, tỷ lệ chương trình hoàn thành.
- Biểu đồ xu hướng ghi danh/hoàn thành theo kỳ; phân bố theo trạng thái và hình thức; bảng nhóm khóa/lớp có nhiều nhiệm vụ quá hạn.
- Việc cần xử lý: phiên bản khóa chờ duyệt, tài liệu chờ duyệt, lớp nháp/chưa đủ lịch bắt buộc, lớp sắp kết thúc, ghi danh cần chốt.
- Bố cục: lịch đào tạo bên trái, việc cần xử lý bên phải (danh sách mở/gập, đánh dấu hoàn thành trong ngày), rồi chỉ số trong kỳ, biểu đồ và tình hình học tập.
- Lối tắt Tạo khóa, Mở lớp, Giao học, Xem báo cáo; mỗi hành động dẫn vào đúng màn nghiệp vụ.
- Không hiển thị kế hoạch năm, ngân sách, chi phí, điểm khảo sát hoặc KPI không có trong dữ liệu.

### QL-02. Khóa đào tạo

- Tab **Danh sách khóa:** mã, tên, danh mục, hình thức, phiên bản đang xuất bản, GV nội dung, trạng thái khóa, thời lượng dự kiến; tìm kiếm/lọc danh mục, hình thức, trạng thái.
- Tab **Danh mục khóa đào tạo:** cây cha–con loại COURSE, tạo/sửa/ngừng sử dụng; không xóa cứng danh mục đang tham chiếu.
- Nút Tạo khóa: mã duy nhất, tên, mô tả, mục tiêu, danh mục, hình thức, đối tượng hướng đến, ảnh đại diện nếu có; tạo phiên bản nháp và thông tin thời lượng/hạn mặc định.
- Chi tiết khóa: Thông tin chung / Giảng viên nội dung / Nội dung và đánh giá / Phiên bản / Triển khai / Diễn đàn.
- Phân công: chọn GV có vai trò INS, người phụ trách chính nếu có; thu hồi phân công kèm nhật ký.
- Nội dung và đánh giá: editor dùng chung với GV-02 (chỉ phiên bản Nháp); kiểm duyệt/xuất bản theo QL-03.
- Triển khai: Self-paced liên kết lượt giao/mở đăng ký và danh sách ghi danh; Blended liên kết danh sách lớp theo phiên bản tương ứng. Nút Giao học hoặc Tạo lớp dẫn đến QL-06/07.
- Diễn đàn: bật/tắt một diễn đàn chung; thiết lập chỉ đọc; không tạo nhiều diễn đàn chung trong một khóa.
- Ngừng công bố: xác nhận, chặn triển khai/ghi danh mới nhưng không xóa lịch sử.

### QL-03. Kiểm duyệt nội dung

- Hai tab **Phiên bản khóa đào tạo** và **Phiên bản tài liệu**. Hàng đợi lọc trạng thái, người gửi/đơn vị nếu có, thời điểm, tên đối tượng; dữ liệu người gửi/thời điểm từ AuditLogs.
- Bảng phiên bản khóa: mã/tên, số phiên bản, hình thức, GV, trạng thái, thời điểm gửi, phản hồi gần nhất.
- Chi tiết phiên bản khóa: xem nội dung, điều kiện hoàn thành, học liệu, quiz/bài tập, kiểm tra tiên quyết; Yêu cầu chỉnh sửa (nội dung phản hồi), Duyệt và xuất bản. Phản hồi trả về Nháp; phiên bản cũ được lưu và không sửa.
- Bảng tài liệu: tiêu đề, danh mục, phiên bản, người tải, trạng thái, thời điểm gửi.
- Chi tiết tài liệu: xem tệp, mô tả, thay đổi, phạm vi truy cập; yêu cầu sửa hoặc duyệt/công bố theo chính sách. Khi duyệt phiên bản mới, cập nhật phiên bản hiện hành theo đặc tả, không đổi tham chiếu học liệu cũ.
- Màn lịch sử: sự kiện gửi/duyệt/trả lại/xuất bản, người thực hiện, thời gian và ghi chú từ AuditLogs; không có bảng kiểm duyệt riêng.
- GV nhận thông báo; không tạo thêm cấp phê duyệt của lãnh đạo.

### QL-04. Kho tài liệu

- Danh sách tất cả tài liệu: tên, danh mục, phạm vi, phiên bản hiện hành, trạng thái, người tạo, ngày cập nhật; tìm kiếm/lọc.
- Tab Danh mục tài liệu: cây loại DOCUMENT; không dùng chéo loại COURSE.
- Tạo/sửa tài liệu: tiêu đề, mô tả, từ khóa, danh mục, tệp, phiên bản; gửi duyệt hoặc thực hiện công bố theo vai trò/quy trình.
- Chi tiết: Thông tin / Phiên bản / Phạm vi truy cập / Lịch sử.
- Phạm vi: toàn nội bộ hoặc giới hạn; chọn nhiều phòng ban và/hoặc vai trò theo cơ chế OR, không mặc nhiên gồm phòng ban con.
- Xem/tải tệp, tạo phiên bản mới, ngừng công bố; tài liệu đã tham chiếu không bị xóa/ghi đè. Không có bookmark hoặc kho quản lý tệp dùng chung ngoài tài liệu.

### QL-05. Chương trình đào tạo

- Danh sách: mã, tên, số khóa bắt buộc/tổng khóa, hạn mặc định tính theo ngày, trạng thái, số lượt giao hợp lệ; tìm/lọc.
- Tạo/sửa: mã, tên, mô tả và mục tiêu, hạn mặc định, trạng thái.
- Chi tiết: Thông tin / Danh sách khóa / Lượt giao / Tiến độ.
- Danh sách khóa: thêm khóa vào chương trình, sắp xếp, chọn bắt buộc/tùy chọn, tiên quyết trong cùng chương trình, cho phép công nhận kết quả đạt trước ngày giao (AcceptPriorResult); tham chiếu khóa không cố định phiên bản.
- Lượt giao/tiến độ: danh sách nhân viên được giao, hạn, số khóa được công nhận, % hoàn thành, trạng thái/nhãn quá hạn suy ra; nút Giao chương trình sang QL-06.
- Chọn lớp cho các khóa Blended khi giao; không mở tự đăng ký chương trình; không tạo thêm PathEnrollment. Cập nhật không ghi đè kết quả học đã phát sinh; áp dụng chính sách thay đổi chương trình đã giao theo nghiệp vụ được xác nhận.

### QL-06. Phân công đào tạo

- Hai tab **Giao học** và **Mở đăng ký**. Danh sách theo BatchId/lượt thao tác: loại nguồn, khóa/phiên bản hoặc lớp hoặc chương trình, đối tượng gốc, thời điểm, hạn hoặc cửa sổ đăng ký, trạng thái và số lượt/chi tiết phù hợp.
- **Giao học:** wizard chọn (1) khóa Self-paced đã xuất bản, lớp Blended đủ điều kiện hoặc chương trình đang hoạt động; (2) học viên: bảng nhân viên lọc kết hợp phòng ban **và** chức danh, lọc người chưa có nội dung, thêm bớt từng người; (3) hạn hoàn thành và chọn lớp tương ứng với khóa Blended trong chương trình; (4) xem trước số người, kiểm tra trùng và sức chứa; (5) xác nhận.
- Khi xác nhận, danh sách đối tượng được chốt thành các dòng USER tại thời điểm giao; tạo/dùng lại ghi danh hợp lệ theo BR-15/16, gửi thông báo. Người được giao không tự đăng ký lại.
- **Mở đăng ký:** chọn khóa Self-paced hoặc lớp Blended, đối tượng và khoảng thời gian; kiểm tra hợp lệ; xác nhận mở. Không tạo ghi danh hàng loạt trước khi người dùng đăng ký.
- Chi tiết lượt/batch: thông tin, đối tượng, số người/ghi danh liên quan, kết quả ghi danh truy xuất được và lý do xung đột trong lần xử lý nếu có; hủy lượt theo quy tắc nghiệp vụ. Không tự xóa ghi danh lịch sử khi hủy nguồn.
- Từ chối giao/đăng ký khi phiên bản không hợp lệ, lớp đầy, đối tượng không đủ điều kiện; thông báo lý do; không có hàng đợi/phê duyệt đăng ký.

### QL-07. Lớp đào tạo

- Danh sách chỉ dành cho Blended: mã/tên lớp, khóa, phiên bản, ngày bắt đầu/kết thúc, giảng viên, sĩ số hiện tại/sức chứa, trạng thái; lọc khóa, thời gian, trạng thái, tình trạng đăng ký.
- Nút Tạo lớp: chọn phiên bản Blended đã xuất bản, mã/tên, ngày bắt đầu–kết thúc và sức chứa (nếu có), cấu hình diễn đàn riêng.
- Chi tiết, chia tab:
  - **Tổng quan:** thông tin lớp, trạng thái, sĩ số, lịch gần nhất, hành động lập lịch/kết thúc/hủy theo điều kiện.
  - **Giảng viên:** phân công GV lớp, chính/phụ hoặc quyền theo nghiệp vụ; không đồng nhất với GV nội dung.
  - **Buổi học:** chọn hoạt động SESSION cùng phiên bản, GV buổi, giờ bắt đầu/kết thúc trong khoảng lớp, địa điểm/link, yêu cầu chuẩn bị; thêm/sửa/hủy theo quy định. Nhiều buổi có thể thuộc một hoạt động, gồm buổi bù nếu cần, không có cột IsMakeup.
  - **Học viên:** danh sách ghi danh; mở màn giao học/mở đăng ký; lọc trạng thái và nguồn; kiểm tra sức chứa.
  - **Điểm danh:** xem kết quả theo buổi/học viên để rà soát; GV phụ trách ghi nhận.
  - **Kết quả:** tiến độ, điểm, yêu cầu chưa đạt, tình trạng chờ chấm; xem từng học viên và chốt kết quả theo điều kiện.
  - **Diễn đàn:** bật một diễn đàn riêng, chỉ đọc/đóng phù hợp; khi lớp kết thúc chuyển chỉ đọc.
- Lớp Nháp chỉ chuyển Đã lập lịch khi đủ buổi cho hoạt động SESSION bắt buộc. Hủy ghi lý do trong AuditLogs; không xóa lịch sử. Kết thúc lớp không tự làm tất cả học viên đạt.

### QL-08. Quản lý ghi danh

- Bảng liên ngành của cả Self-paced và Blended: mã/họ tên nhân viên, phòng ban, chức danh, khóa/phiên bản, lớp nếu có, nguồn, ngày ghi danh, hạn, tiến độ, trạng thái, kết quả/điểm.
- Bộ lọc: khóa, lớp, phiên bản, phòng ban/chức danh, nguồn, trạng thái, kết quả, kỳ, quá hạn.
- Chi tiết: thông tin và nguồn tạo ghi danh, tiến độ từng hoạt động, quiz/bài nộp/điểm danh liên quan, hạn, kết quả và thời điểm/người chốt, nhật ký.
- Hành động: giao bổ sung qua QL-06; rút/hủy ghi danh theo quyền/chính sách, ghi lý do; xem điều kiện và chốt kết quả nếu đủ điều kiện nghiệp vụ. Khi tái học tạo lượt ghi danh mới.
- Nếu ghi danh đang phục vụ nhiều chương trình, hiển thị thông tin liên quan tính động; không xóa/nhân bản chỉ vì xuất hiện nhiều chương trình. Không đặt thêm quy trình chuyển lớp hoặc phê duyệt đăng ký ngoài phạm vi.

### QL-09. Diễn đàn

- Danh sách tổng hợp các diễn đàn chung khóa và riêng lớp (từ thiết lập Courses/Classes), tên đối tượng, chế độ, số chủ đề, hoạt động gần nhất.
- Tìm kiếm/lọc khóa/lớp, trạng thái mở/chỉ đọc, chủ đề chưa giải đáp, nội dung đã ẩn.
- Chi tiết diễn đàn/chủ đề: xem, trả lời, ghim, đánh dấu giải đáp, ẩn nội dung vi phạm; ghi nhật ký.
- Nút cấu hình dẫn về chi tiết khóa/lớp, hoặc thực hiện cùng thao tác thiết lập ở chính trang chi tiết diễn đàn; không tạo đối tượng Forums độc lập. QLĐT bật/tắt/chỉ đọc; mỗi khóa/lớp tối đa một diễn đàn tương ứng.

### QL-10. Hồ sơ đào tạo

- Danh sách nhân viên trong phạm vi quản lý: mã, họ tên, phòng ban, chức danh, số lượt học, số hoàn thành, kết quả và quá hạn.
- Tìm kiếm theo tên/mã, lọc phòng ban, chức danh, kỳ, kết quả; chọn nhân viên mở hồ sơ.
- Chi tiết cá nhân gồm lịch sử khóa/phiên bản, lớp nếu có, nguồn ghi danh, ngày ghi danh/hoàn thành, tiến độ, điểm và kết quả. Danh sách chương trình được giao theo dữ liệu tính động.
- Xem chi tiết lượt học; xuất HS-DT01 PDF/Excel theo phạm vi và bộ lọc nếu áp dụng biểu mẫu đầu ra đã đề xuất.
- Không sửa dữ liệu nhân sự hoặc sửa trực tiếp kết quả từ hồ sơ; thay đổi nghiệp vụ thông qua màn ghi danh/chốt kết quả.

### QL-11. Báo cáo thống kê

Trang có năm thẻ/tab báo cáo theo đề xuất giao diện đã thống nhất về hướng trình bày; tách báo cáo phòng ban và chương trình để dễ sử dụng:

| Mã | Tên báo cáo | Bộ lọc và nội dung chính |
|---|---|---|
| BC-DT01 | Tổng quan hoạt động đào tạo | Kỳ, phòng ban, hình thức; số khóa/lớp triển khai, ghi danh, trạng thái, hoàn thành, đạt, quá hạn; bảng theo hình thức |
| BC-DT02 | Kết quả học tập theo khóa đào tạo | Kỳ, khóa, phiên bản, hình thức, lớp; ghi danh hợp lệ, hoàn thành, đạt/chưa đạt, điểm khi có, tỷ lệ; drill-down học viên và đánh giá |
| BC-DT03 | Đào tạo theo phòng ban | Kỳ, phòng ban, chức danh, hình thức; số người duy nhất, số lượt ghi danh, hoàn thành, quá hạn, tỷ lệ hoàn thành |
| BC-DT04 | Tiến độ chương trình đào tạo | Chương trình, kỳ giao, phòng ban; số lượt giao hợp lệ, hoàn thành, chưa hoàn thành, quá hạn, tỷ lệ; chi tiết khóa bắt buộc và ghi danh được công nhận |
| BC-DT05 | Tình hình lớp đào tạo | Lớp Blended, khóa, kỳ/buổi; mã/họ tên, phòng ban, số buổi yêu cầu/tham dự, tiến độ, điểm, kết quả |

- Mỗi báo cáo: thông tin kỳ và tập dữ liệu, bộ lọc, thẻ KPI, bảng, biểu đồ nếu hữu ích, ghi chú cách tính, nút Xem chi tiết và **Xuất Excel / Xuất PDF** theo mẫu đầu ra.
- Excel có sheet Tổng hợp và Chi tiết (nếu phù hợp); PDF A4 dọc/ngang có logo, tên công ty, mã biểu mẫu, tên báo cáo, kỳ, người lập, thời điểm trích xuất, bảng, nguồn/cách tính và vùng ký xác nhận.
- Hai file xuất dùng cùng tập dữ liệu, cùng quyền và bộ lọc. Không hiển thị kết quả không có trong dữ liệu hoặc 0% nếu mẫu số bằng 0.
- Đơn vị đếm phải phân biệt số người với số lượt ghi danh; tỷ lệ đạt dùng tập đã có kết quả cuối hợp lệ; tỷ lệ quá hạn dùng tập có hạn; loại trừ ghi danh đã rút/hủy.
- Không bổ sung bảng Reports, không báo cáo kế hoạch năm/chi phí/khảo sát chất lượng giảng viên trong phương án này.

---

## 5. Quản trị hệ thống (ADM)

### 5.1. Cấu trúc sidebar

```text
TỔNG QUAN
  Tổng quan
QUẢN TRỊ TỔ CHỨC
  Tài khoản
  Phòng ban
  Chức danh
GIÁM SÁT HỆ THỐNG
  Nhật ký hoạt động
```

| ID | Mục | Route đề xuất |
|---|---|---|
| QT-01 | Tổng quan | /admin/dashboard |
| QT-02 | Tài khoản | /admin/users |
| QT-03 | Phòng ban | /admin/departments |
| QT-04 | Chức danh | /admin/positions |
| QT-05 | Nhật ký hoạt động | /admin/audit-logs |

### QT-01. Tổng quan

- Thống kê số tài khoản, hoạt động/bị khóa, số phòng ban, số chức danh, số tài khoản theo vai trò (một tài khoản có thể xuất hiện ở nhiều vai trò).
- Danh sách tài khoản khóa hoặc sự kiện quản trị gần đây; nút Tạo tài khoản, Xem nhật ký.
- Không hiển thị điểm, hồ sơ học tập, báo cáo đào tạo chi tiết nếu chỉ có vai trò ADM.

### QT-02. Tài khoản

- Bảng: mã nhân viên, tên đăng nhập, họ tên, email, phòng ban, chức danh, danh sách vai trò, trạng thái, lần đăng nhập cuối nếu có; tìm kiếm/lọc.
- Tạo/sửa: mã nhân viên, tên đăng nhập, họ tên, email, phòng ban và chức danh theo quy tắc, thông tin mật khẩu khởi tạo theo cơ chế bảo mật; chọn gán vai trò.
- Chi tiết: Thông tin tài khoản / Vai trò / Nhật ký thao tác phù hợp. Gán/thu hồi các mã EMP, INS, TM, ADM có sẵn.
- Khóa/kích hoạt lại, quản lý hồ sơ tổ chức. Không xóa cứng nhân viên nghỉ việc; giữ lịch sử.
- Không tạo role tùy ý, không ma trận permission tùy chỉnh, không xem mật khẩu gốc. Không coi vai trò ADM là quyền sửa nội dung khóa đào tạo.

### QT-03. Phòng ban

- Dạng cây hoặc bảng: mã, tên, phòng ban cha, trạng thái hoạt động, số tài khoản tham chiếu (tính động); tìm/lọc.
- Tạo, chỉnh sửa, chọn cha hợp lệ, kích hoạt/ngừng sử dụng. Kiểm tra mã duy nhất, không tạo vòng lặp cây; không xóa cứng dữ liệu đang được tham chiếu.
- Không phát sinh quyền quản lý đào tạo cho trưởng phòng: không có actor hoặc role riêng trong scope.

### QT-04. Chức danh

- Bảng danh mục: mã, tên, trạng thái, số người đang tham chiếu (tính động); tìm kiếm/lọc.
- Tạo, sửa, ngừng sử dụng, kích hoạt theo chính sách; kiểm tra mã duy nhất.
- Người dùng được gán chức danh tại trang tài khoản. Không tạo khung năng lực hoặc lộ trình chức danh nâng cao.

### QT-05. Nhật ký hoạt động

- Bộ lọc thời gian, người thực hiện, loại thao tác, loại đối tượng, mã đối tượng.
- Bảng: thời điểm, tài khoản hoặc hệ thống, hành động, loại/mã đối tượng, ghi chú, địa chỉ IP nếu có.
- Chi tiết: thông tin sự kiện, lý do, nội dung dữ liệu thay đổi được ghi nếu có (DataJson); lọc dữ liệu nhạy cảm.
- Chỉ đọc, không sửa/xóa log qua UI. Nhật ký có sự kiện quản trị và nghiệp vụ theo chính sách, nhưng không cấp quyền mở tài nguyên nghiệp vụ gốc cho ADM.

---

## 6. Màn hình chi tiết dùng lại giữa các vai trò

Một trang có thể dùng chung thành phần nhưng thay đổi quyền và hành động. Không tạo bốn bản sao logic nghiệp vụ.

| Đối tượng | Tab chuẩn | Khác biệt quyền |
|---|---|---|
| Khóa đào tạo (trước ghi danh) | Tổng quan, Đề cương, Giảng viên, lớp mở nếu Blended | NV xem và đăng ký hợp lệ; QLĐT/GV xem dưới ngữ cảnh quản trị theo phân công |
| Phiên bản khóa | Thông tin, Nội dung, Đánh giá, Phiên bản | GV/QLĐT biên soạn Nháp; QLĐT duyệt và xuất bản; NV chỉ xem nội dung của ghi danh |
| Không gian học | Tổng quan, Nội dung, Lịch (Blended), Đánh giá, Diễn đàn, Kết quả | NV theo lượt ghi danh của mình; không lấy phiên bản mới nhất thay cho phiên bản đã ghi danh |
| Lớp | Tổng quan, Giảng viên, Buổi học, Học viên, Điểm danh, Kết quả, Diễn đàn | QLĐT tổ chức; GV chỉ thao tác điểm danh/chấm trong phạm vi; NV chỉ xem thông tin cá nhân |
| Tài liệu | Thông tin, Phiên bản, Phạm vi, Lịch sử | NV tra cứu/xem/tải; GV đề xuất/biên soạn; QLĐT duyệt/cấp quyền |
| Diễn đàn | Danh sách chủ đề, chi tiết chủ đề | Thành viên đăng/trả lời; GV điều hành theo phân công; QLĐT quản lý cấu hình |
| Ghi danh | Thông tin, Tiến độ, Đánh giá, Điểm danh, Kết quả | NV xem của mình; GV theo dõi/chấm đúng phạm vi; QLĐT quản lý và chốt |

### 6.1. Điều hướng tác vụ chính

| Tác vụ | Tuyến điều hướng đề xuất |
|---|---|
| Tạo và xuất bản khóa (AD01) | QL-02 Tạo khóa → phân công GV → GV-02 biên soạn → gửi duyệt → QL-03 kiểm duyệt/xuất bản |
| Tổ chức và giao học (AD02) | QL-05 chương trình hoặc QL-02 khóa → QL-07 nếu Blended → QL-06 giao/mở đăng ký → QL-08 theo dõi |
| Đăng ký (AD03) | NV-02 khám phá → chi tiết khóa → chọn lớp nếu Blended → xác nhận → NV-03 |
| Học Self-paced (AD04) | NV-03 → chi tiết đúng ghi danh/phiên bản → hoạt động/quiz/bài tập → kết quả → NV-08 |
| Học Blended (AD05) | NV-03/NV-05 → hoạt động tự học/buổi đồng bộ; GV-04 điểm danh, GV-06 chấm → QL-08 hoặc QL-07 chốt khi cần |

---

## 7. Ma trận quyền thao tác tóm tắt

| Thao tác | NV | GV | QLĐT | QTH |
|---|---|---|---|---|
| Hồ sơ cá nhân/thông báo | Có | Có | Có | Có |
| Tạo khóa, phân công GV nội dung | — | — | Có | — |
| Sửa nội dung Nháp, gửi duyệt | — | Khóa được giao | Có | — |
| Duyệt/xuất bản | — | — | Có | — |
| Xem kho/tải tài liệu | Theo quyền | Theo quyền | Có | — |
| Biên soạn tài liệu | — | Tài liệu phụ trách | Có | — |
| Duyệt/công bố/cấp quyền tài liệu | — | — | Có | — |
| Tạo chương trình, giao học/mở đăng ký | — | — | Có | — |
| Tạo lớp, lập lịch, phân công GV lớp | — | — | Có | — |
| Tự đăng ký và học | Cá nhân | Chuyển vai trò NV nếu được cấp | Chuyển vai trò NV nếu được cấp | Chuyển vai trò NV nếu được cấp |
| Làm quiz, nộp bài | Cá nhân | — | — | — |
| Chấm bài, điểm danh | — | Theo phân công | Xem/giám sát và chốt theo nghiệp vụ | — |
| Chốt kết quả | — | — | Có | — |
| Đăng/trả lời diễn đàn | Theo ghi danh/quyền | Theo phân công | Có | — |
| Điều hành diễn đàn | Chủ đề của mình: đánh dấu giải đáp | Theo phân công | Có | — |
| Cấu hình diễn đàn | — | — | Có | — |
| Hồ sơ đào tạo | Của mình | Tiến độ trong phạm vi phụ trách | Theo phạm vi | — |
| Báo cáo và xuất | HS cá nhân nếu có | Xem phạm vi phụ trách | Xem/xuất theo phạm vi | — |
| Quản lý tài khoản, vai trò, tổ chức | — | — | — | Có |
| Nhật ký hoạt động hệ thống | — | — | Lịch sử nghiệp vụ phù hợp | Có |

---

## 8. Truy vết nguồn dữ liệu và yêu cầu

| Nhóm màn hình | Bảng nguồn chủ yếu | Nhóm FR |
|---|---|---|
| Chung, tài khoản, cơ cấu, nhật ký | Users, UserRoles, Departments, Positions, Notifications, AuditLogs | F01 |
| Danh mục, khóa, phiên bản, biên soạn | Categories, Courses, CourseVersions, Modules, LearningActivities, Questions, InstructorAssignments | F02, F04 |
| Kho tài liệu, kiểm duyệt tài liệu | Documents, DocumentVersions, DocumentAccess, Categories, AuditLogs | F02 |
| Chương trình, giao học, khám phá/đăng ký | LearningPaths, LearningPathCourses, TrainingAssignments, Courses, CourseVersions, Classes, Enrollments | F03, F04 |
| Lớp, lịch, buổi và điểm danh | Classes, ClassSessions, InstructorAssignments, Enrollments, Attendances | F03, F04 |
| Học tập, chấm bài, kết quả | Enrollments, ActivityProgress, QuizAttempts, AssignmentSubmissions, Attendances, LearningActivities | F04 |
| Diễn đàn | Courses, Classes, ForumPosts, Enrollments, InstructorAssignments, AuditLogs | F05 |
| Hồ sơ và báo cáo | Enrollments, ActivityProgress, QuizAttempts, AssignmentSubmissions, Attendances, TrainingAssignments, LearningPathCourses; các view/truy vấn tổng hợp | F06 |

### 8.1. Những gì không đưa lên sidebar

- Không thêm quản lý nhu cầu/kế hoạch đào tạo năm, ngân sách/chi phí, phòng học thành danh mục riêng, đánh giá giảng viên/khảo sát, khung năng lực.
- Không có cấu hình quyền chi tiết, màn hình cấu hình hệ thống hay menu ngân hàng câu hỏi chung.
- Không thêm bookmark, diễn đàn độc lập, đăng ký theo dõi, quản lý tệp chung, phòng họp trực tuyến tích hợp sâu.
- Không tạo các mục “Quản lý phiên bản”, “Phân công giảng viên”, “Điểm danh” hoặc “Buổi học” cấp cao riêng nếu đã có đúng ngữ cảnh khóa/lớp; Chấm bài là ngoại lệ hợp lý vì GV cần xử lý tập trung nhiều lớp/khóa.
- Không tạo một cơ chế lưu số liệu riêng cho dashboard, lịch hạn, diễn đàn gần nhất, tiến độ chương trình hoặc báo cáo; tính từ dữ liệu hiện có.

## 9. Tiêu chí nghiệm thu điều hướng

1. Mỗi vai trò có đúng nhóm menu và lối đi tới các yêu cầu thuộc phạm vi của mình; không hiển thị hành động mà vai trò không được phép.
2. Chuyển vai trò không làm rò dữ liệu hoặc quyền của vai trò trước; yêu cầu truy cập trực tiếp URL ngoài phạm vi bị từ chối.
3. Từ danh sách mở được chi tiết đúng khóa/phiên bản/lớp/ghi danh; breadcrumb và tab thể hiện chính xác ngữ cảnh.
4. Trạng thái, quyền, hạn và điều kiện tiên quyết hiện đúng; nút bị vô hiệu có giải thích; có màn hình trống, lỗi, đang tải và kết quả thao tác rõ ràng.
5. Mỗi tác vụ AD01–AD05 có đường điều hướng hoàn chỉnh, không cần thao tác ở một menu thuộc vai trò khác nếu chưa được cấp quyền.
6. Số liệu báo cáo, màn hình học và hồ sơ đối chiếu được với cùng dữ liệu nghiệp vụ; Excel/PDF dùng cùng tập lọc và phạm vi quyền.
7. Đúng phương án CSDL 27 bảng và chính sách PL-01–PL-07; không tái đưa chức năng đã loại ra vào bằng mục menu mới.

---

## 10. Tổng kết

| Vai trò | Số nhóm sidebar | Số mục cấp cao | Trọng tâm |
|---|---:|---:|---|
| Nhân viên | 4 | 8 | Học tập, tri thức và kết quả cá nhân |
| Giảng viên | 4 | 8 | Nội dung, giảng dạy, trao đổi và theo dõi |
| Quản lý đào tạo | 4 | 11 | Quản lý nội dung, tổ chức, theo dõi và báo cáo |
| Quản trị hệ thống | 3 | 5 | Tài khoản, cơ cấu và nhật ký |

**Lưu ý triển khai:** Các tên nhóm, tuyến đường, thành phần dashboard và vị trí nút là phương án thiết kế giao diện, có thể chỉnh khi làm Figma. Quyền xuất hồ sơ của NV, chính sách rút/hủy/gia hạn, điều chỉnh chương trình đã giao và các điều kiện chuyển trạng thái cần được thống nhất với đặc tả nghiệp vụ trước khi lập trình; tài liệu không tự mở rộng quyền hoặc xác nhận các tính năng này đã triển khai.

---

## 11. Tình trạng áp dụng trong mã nguồn (12/12/2026)

Phần này ghi thêm khi lập trình; các mục 1–10 giữ nguyên bản đề xuất.

### 11.1. Đường dẫn thật

Giữ đường dẫn sẵn có vì thông báo đã gửi và liên kết cũ trỏ vào đó. Nguồn: `frontend/src/menu.tsx`, `frontend/src/App.tsx`.

| Màn hình | Đường dẫn |
|---|---|
| NV-01 → NV-08 | `/`, `/explore`, `/my/courses`, `/my/paths`, `/#lich`, `/documents`, `/forum`, `/my/profile` |
| GV-01 → GV-08 | `/`, `/teach/courses`, `/documents` + `/teach/documents`, `/teach/classes`, `/#lich`, `/teach/grading`, `/forum`, `/teach/reports` |
| QL-01 → QL-06 | `/`, `/manage/courses` + `/manage/categories`, `/manage/reviews`, `/manage/documents` + `/manage/document-categories`, `/manage/paths`, `/manage/assign` |
| QL-07 → QL-11 | `/manage/classes` + `/manage/schedule`, `/manage/enrollments`, `/forum`, `/manage/profiles`, `/manage/reports` |
| QT-01 → QT-05 | `/`, `/admin/users`, `/admin/departments`, `/admin/positions`, `/admin/audit` |

Khác bản đề xuất: Lịch học (NV-05) và Lịch giảng dạy (GV-05) nằm trong trang Tổng quan theo yêu cầu người dùng, không có mục menu riêng. Đường dẫn cũ `/schedule`, `/my/schedule`, `/teach/schedule` chuyển tới `/#lich`.

### 11.2. Chuyển vai trò

- Giao diện gửi header `X-Active-Role`; máy chủ chỉ xét quyền của vai trò đó. Header chỉ thu hẹp quyền, không cấp thêm. Không có header (mở tệp trực tiếp) thì xét mọi vai trò được cấp.
- Mở liên kết thuộc vai trò khác mà tài khoản cũng có: tự chuyển vai trò và báo. Tài liệu, diễn đàn bị từ chối: gợi ý vai trò khác.
- Lựa chọn nhớ theo từng thẻ trình duyệt.

### 11.3. Trang học (NV-03)

`/learn/:id?tab=` với `overview`, `content`, `sessions` (chỉ Blended), `assessment`, `forum`, `result`. Không có `tab` thì mở Nội dung học, để nút "Học tiếp" vào thẳng bài đang dở.

### 11.4. Bộ lọc trên đường dẫn và xuất báo cáo

- Danh sách của QLĐT giữ bộ lọc trên đường dẫn, nên mỗi dòng ở "Công việc cần xử lý" và mỗi số trong báo cáo mở đúng danh sách tương ứng.
- Mã biểu mẫu: `BC-DT01` Tổng quan (Triển khai là Phụ lục 1), `BC-DT02` Kết quả theo khóa, `BC-DT03` Phòng ban, `BC-DT04` Chương trình, `BC-DT05` Lớp, `HS-DT01` Hồ sơ cá nhân.
- Excel và PDF lấy cùng một tập dữ liệu từ máy chủ (`ReportExports`), có hộp xem trước số dòng. PDF in bằng trình duyệt ("Lưu dưới dạng PDF"), tối đa 2.000 dòng chi tiết; nhiều hơn thì dùng Excel.

### 11.5. Chưa làm

| Mục | Nội dung | Ghi chú |
|---|---|---|
| NV-04 | Mô tả, mục tiêu chương trình | API của nhân viên chưa trả về |
| QL-01 | Biểu đồ xu hướng trên trang tổng quan | Nằm ở Báo cáo thống kê; trang tổng quan đã có bộ lọc kỳ, phòng ban, hình thức |
| QL-11 | Báo cáo BC-DT02 lọc theo phiên bản và lớp, BC-DT03 lọc theo chức danh | Lọc được theo kỳ, phòng ban, khóa, hình thức |
| QL-03 | Lịch sử duyệt gộp; người gửi và thời điểm gửi của tài liệu | Lịch sử xem ở từng khóa, từng tài liệu |
| QL-08 | Lọc theo phiên bản, chức danh, kỳ; chốt kết quả từng ghi danh Self-paced | Chốt kết quả cần thống nhất nghiệp vụ |
| GV-02 | Chia trang chi tiết khóa thành đủ 6 tab | Đã có tab Thông tin và phiên bản, Học viên (chỉ khóa Self-paced) |
| GV-08 | Thẻ chỉ tiêu ở tab Lớp | Đã có ở tab Khóa Self-paced |
