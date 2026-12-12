# BRAVO LMS — Thực hiện 5 quy trình chính trên web (AD01 → AD05)

Một kịch bản liền mạch: làm lần lượt từ AD01 tới AD05, dữ liệu của bước trước dùng cho bước sau. Phù hợp để tự thử hoặc demo bảo vệ. Giải thích từng chức năng theo vai trò: [huong-dan-su-dung.md](huong-dan-su-dung.md).

## 0. Chuẩn bị

1. Chạy backend và frontend theo `README.md`, mở http://localhost:5173.
2. Mật khẩu các tài khoản mẫu: hằng `DemoPassword` trong `backend/BravoLms.Api/Data/Seed/DevSeeder.cs`.
3. Mỗi người dùng cần **một phiên trình duyệt riêng**: ba tài khoản cùng lúc thì dùng cửa sổ thường, cửa sổ ẩn danh và một trình duyệt khác (hoặc hồ sơ Chrome khác). Hai thẻ trong cùng cửa sổ dùng chung một đăng nhập.
4. Kiểm tra tên vai trò ở thanh trên cùng; bấm vào để chuyển nếu chưa đúng.

| Tài khoản | Vai trò cần chọn | Dùng ở |
|---|---|---|
| `qldt` | Quản lý đào tạo | AD01, AD02, AD03, AD05 |
| `gv.lan` | Giảng viên | AD01, AD05 |
| `nv.chi` | Nhân viên | AD03, AD04 |
| `nv.an`, `nv.binh` | Nhân viên | AD02, AD05 |

| Tệp để tải lên | Đường dẫn |
|---|---|
| Video 6 giây (xem hết nhanh khi demo) | `frontend/e2e/fixtures/video-6-giay.mp4` |
| PDF mẫu | `backend/BravoLms.Api/storage/seed/quy-trinh-trien-khai.pdf` |

Kịch bản tạo hai khóa: **DEMO-01** (Tự học trực tuyến, dùng cho AD03–AD04) và **DEMO-02** (Học kết hợp, dùng cho AD02 và AD05). Muốn làm lại lần nữa thì đổi mã (DEMO-03, DEMO-04…), vì mã khóa và mã lớp không được trùng.

---

## 1. AD01 — Xây dựng và xuất bản khóa đào tạo

**Người làm:** QLĐT → GV → QLĐT.

### Bước 1. QLĐT tạo khóa và phân công giảng viên (`qldt`)
1. Menu **Khóa đào tạo** → **Tạo khóa đào tạo**.
2. Nhập **Mã khóa** `DEMO-01`, **Tên khóa đào tạo**, chọn **Danh mục**, **Hình thức** = *Tự học trực tuyến*, **Thời lượng dự kiến (giờ)** = 2 → **Tạo khóa đào tạo**.
3. Ở trang chi tiết khóa, khung **Giảng viên** → **Phân công** → chọn `gv.lan`, đánh dấu phụ trách chính → **Lưu**.

### Bước 2. GV soạn nội dung (`gv.lan`)
1. Menu **Khóa đào tạo phụ trách** → mở khóa DEMO-01 → **Soạn nội dung v1**.
2. **Thêm chương** → nhập **Tên chương** → **Lưu**.
3. Bấm nút **Hoạt động** ở chương vừa tạo và thêm lần lượt ba mục dưới đây, mỗi mục kết thúc bằng **Thêm hoạt động**:

| Loại | Nhập |
|---|---|
| **Video** | Tải tệp `.mp4`, **Tiêu đề**; thời lượng được đọc tự động |
| **Tài liệu** | Tải PDF, **Tiêu đề**, chọn **Yêu cầu người học xác nhận đã đọc** |
| **Bài kiểm tra (quiz)** | **Tiêu đề**, **Điểm đạt** 80, **Số lượt làm tối đa** 3, **Hoạt động tiên quyết** = video vừa tạo |

4. Mở bài kiểm tra → **Thêm câu hỏi** → nhập nội dung, các phương án, chọn đáp án đúng → **Lưu**. Làm ít nhất một câu.
5. **Kiểm tra nội dung**. Nếu có lỗi, bấm vào lỗi để tới đúng hoạt động cần sửa.
6. **Gửi duyệt** → xác nhận **Gửi duyệt**. Nội dung bị khóa sửa trong lúc chờ.

### Bước 3. QLĐT kiểm duyệt (`qldt`)
1. Menu **Kiểm duyệt nội dung** → bấm vào khóa DEMO-01 để xem nội dung.
2. Chọn một trong hai:
   - **Yêu cầu chỉnh sửa** → nhập nội dung cần sửa (bắt buộc) → **Trả về**. GV tải lại trang, đọc phản hồi, sửa rồi **Gửi duyệt** lại.
   - **Xuất bản** → xác nhận **Xuất bản**.

Khóa do chính QLĐT soạn thì không cần gửi duyệt: ở trình soạn bấm **Đăng ngay**.

**Kết quả:** phiên bản hiện *Đã xuất bản* và không sửa được nữa. Muốn đổi nội dung thì **Tạo phiên bản mới**.

### Bước 4. Làm tương tự cho khóa đào tạo kết hợp DEMO-02
Lặp lại bước 1–3 với ba khác biệt:
- **Hình thức** = *Học kết hợp*.
- Thêm hoạt động **Buổi học**, chọn **Bắt buộc điểm danh có mặt để hoàn thành**. Ngày giờ chưa nhập ở đây mà xếp khi mở lớp (AD02).
- Thêm hoạt động **Bài tập**: **Hướng dẫn nộp bài**, **Điểm đạt** 70.

Khóa đào tạo kết hợp bắt buộc có cả buổi học lẫn hoạt động tự học thì mới gửi duyệt được.

---

## 2. AD02 — Tổ chức và phân công đào tạo

**Người làm:** QLĐT (`qldt`). **Cần có:** DEMO-02 đã xuất bản.

### Bước 1. Mở lớp
1. Menu **Lớp đào tạo** → **Tạo lớp**.
2. Chọn **Khóa đào tạo** DEMO-02, nhập **Mã lớp** `DEMO-02-L1`, **Tên lớp**, **Sức chứa** 10. **Thời gian lớp:** bắt đầu **hôm nay** để làm được AD05 ngay, kết thúc sau vài ngày → **Tạo lớp**.
3. Lớp đang ở trạng thái *Nháp – chưa đủ lịch*.

### Bước 2. Phân công giảng viên và xếp lịch
1. Tab **Giảng viên** → **Phân công giảng viên lớp** → chọn `gv.lan` → **Lưu**. Chưa có giảng viên thì nút thêm buổi học bị mờ.
2. Tab **Lịch buổi học** → **Thêm buổi học** → chọn **Hoạt động buổi học**, **Giảng viên buổi**, **Ngày** hôm nay, **Giờ**, và **Phòng học** hoặc **Link họp trực tuyến** → **Lưu**.

> Điểm danh chỉ mở từ 30 phút trước giờ bắt đầu. Để làm tiếp AD05 ngay, đặt giờ bắt đầu trước hoặc sát giờ hiện tại.

Khi đủ buổi cho mọi buổi học bắt buộc, lớp tự chuyển sang *Đã lập lịch* (hoặc *Đang diễn ra* sau khi tới ngày bắt đầu).

### Bước 3. Giao học
1. Menu **Triển khai đào tạo** → **Giao học**.
2. **Giao** = *Lớp học* → chọn lớp DEMO-02-L1 → **Tiếp**.
3. Bước **Học viên**: lọc **Phòng ban** và **Chức danh** (dùng cùng lúc được), tích `nv.an` và `nv.binh` → **Tiếp**. Muốn lấy cả nhóm đang lọc thì bấm **Chọn cả … người**; đổi bộ lọc không làm mất người đã chọn.
4. Đặt **Hạn hoàn thành** nếu cần → **Xem trước**.
5. Đọc bảng xem trước (bấm **Bỏ** ở dòng nào thì loại người đó) rồi bấm **Xác nhận giao cho 2 nhân viên**.

| Nhãn xem trước | Ý nghĩa |
|---|---|
| Tạo mới | Chưa từng học, tạo lượt học mới |
| Dùng chung | Đang học khóa này từ nguồn khác, không tạo lượt thứ hai |
| Công nhận | Đã đạt trước đó, không phải học lại |
| Học lại | Lần trước chưa đạt hoặc đã rút/hủy |

**Kết quả:** `nv.an` mở **Khóa đào tạo của tôi** thấy khóa kèm tên lớp; `gv.lan` thấy lớp ở **Lớp đào tạo phụ trách**.

### Tùy chọn: giao cả chương trình nhiều khóa
1. Menu **Chương trình đào tạo** → **Tạo chương trình** → nhập mã, tên.
2. Ở trang chi tiết, chọn từng khóa ở ô **Thêm khóa đào tạo vào chương trình**; chỉnh thứ tự, bắt buộc, khóa tiên quyết → **Lưu danh sách**. Khóa có tiên quyết bị khóa với nhân viên tới khi họ đạt khóa trước.
3. **Áp dụng chương trình** → **Giao chương trình**. Khóa đào tạo kết hợp trong chương trình phải chọn một lớp đang nhận học viên.

Đã giao thì không đổi được danh sách khóa của chương trình.

---

## 3. AD03 — Đăng ký khóa đào tạo

**Người làm:** QLĐT → NV. **Cần có:** DEMO-01 đã xuất bản.

### Bước 1. QLĐT mở đăng ký (`qldt`)
1. Menu **Triển khai đào tạo** → **Mở đăng ký**.
2. **Nội dung** = *Khóa tự học* → chọn DEMO-01.
3. **Đối tượng được đăng ký** = *Toàn công ty* (hoặc phòng ban, chức danh). Để trống thời gian thì mở ngay và không giới hạn → **Mở đăng ký**.

### Bước 2. Nhân viên đăng ký (`nv.chi`)
1. Menu **Khám phá khóa đào tạo** → tìm `DEMO-01` → mở khóa.
2. **Đăng ký** → xác nhận **Đăng ký**. Hệ thống chuyển thẳng vào trang học.

**Kết quả:** khóa xuất hiện ở **Khóa đào tạo của tôi** với nguồn *Tự đăng ký*.

**Đăng ký khóa đào tạo kết hợp:** QLĐT chọn **Nội dung** = *Lớp học* khi mở đăng ký; nhân viên phải chọn lớp trước khi bấm **Đăng ký**. Lớp đủ người hiện *Hết chỗ* và không chọn được.

| Không đăng ký được vì | Cách xử lý |
|---|---|
| *Khóa chưa mở đăng ký cho bạn* | QLĐT mở đăng ký cho đúng phòng ban, chức danh |
| *Bạn đang học khóa này* | Bấm **Vào học**; mỗi người chỉ có một lượt đang học cho một khóa |
| *Hết chỗ* | QLĐT tăng sức chứa hoặc mở thêm lớp |

---

## 4. AD04 — Học tự học trực tuyến (Self-paced)

**Người làm:** NV (`nv.chi`). **Cần có:** đã đăng ký DEMO-01.

1. Menu **Khóa đào tạo của tôi** → **Bắt đầu học** (hoặc **Học tiếp**).
2. Thử mở **Bài kiểm tra** trước: hệ thống báo *Hoạt động đang bị khóa* vì chưa xem video.
3. Mở **Video** và xem hết. Tua vượt phần chưa xem không được tính. Xem đủ tỷ lệ thì tự hoàn thành.
4. Mở **Tài liệu**, đọc rồi bấm **Tôi đã đọc xong**.
5. Mở **Bài kiểm tra** → **Bắt đầu làm bài** → trả lời từng câu → **Nộp bài** → xác nhận **Nộp bài**.
   - Chưa đạt: không hiện đáp án đúng; bấm **Về trang học** → **Làm lại**.
   - Đạt, hoặc đã hết lượt: hiện đáp án đúng. Điểm chính thức là điểm cao nhất. Hết lượt mà chưa đạt thì vẫn học tiếp được phần sau; khi không còn phần nào để làm, khóa kết thúc **chưa đạt** và có thể đăng ký học lại.

**Kết quả:** xong mọi hoạt động bắt buộc thì trang học báo *Bạn đã hoàn thành khóa đào tạo.* Kiểm tra lại ở:
- `nv.chi`: tab **Đánh giá**, tab **Kết quả**, và menu **Hồ sơ đào tạo**.
- `gv.lan`: menu **Báo cáo** → tab **Khóa tự học** → mở danh sách học viên của khóa.

---

## 5. AD05 — Học kết hợp (Blended)

**Người làm:** GV → NV → GV → QLĐT. **Cần có:** lớp DEMO-02-L1 đã giao cho `nv.an`, `nv.binh` (AD02).

### Bước 1. GV điểm danh (`gv.lan`)
1. Menu **Lớp đào tạo phụ trách** → mở lớp → tab **Điểm danh**.
2. Chọn `nv.an` = **Có mặt**, `nv.binh` = **Vắng** → **Lưu điểm danh (2)**.

Chỉ **Có mặt** mới tính hoàn thành buổi học. **Vắng có phép** phải nhập lý do thì mới lưu được và không tính là tham dự; người đến muộn ghi **Có mặt**, thêm ghi chú nếu cần.

### Bước 2. Học viên nộp bài (`nv.an`)
1. **Khóa đào tạo của tôi** → vào khóa DEMO-02. Buổi học đã hoàn thành.
2. Làm các hoạt động tự học khác nếu có.
3. Mở **Bài tập** → chọn tệp. **Chọn tệp là nộp ngay**, không có bước xác nhận.

### Bước 3. GV chấm bài (`gv.lan`)
1. Menu **Chấm bài** → dòng của `nv.an` → **Chấm**.
2. Nhập **Điểm (0–100)** từ mức đạt trở lên, **Nhận xét** → **Lưu điểm**.

### Bước 4. QLĐT kết thúc lớp và chốt kết quả (`qldt`)
1. Menu **Lớp đào tạo** → mở lớp → **Kết thúc lớp** → xác nhận.
2. Tab **Theo dõi và kết quả** → **Chốt kết quả** → kiểm tra danh sách người sẽ không đạt → xác nhận **Chốt kết quả**.

Nút chốt bị mờ khi lớp chưa kết thúc hoặc còn bài chờ chấm. Đã chốt thì không sửa được điểm danh.

**Kết quả:** `nv.an` hoàn thành khóa; `nv.binh` hiện *Đã chốt, chưa đạt* ở **Khóa đào tạo của tôi** → **Đã kết thúc**. QLĐT xem số liệu ở **Báo cáo thống kê**.

---

## 6. Lỗi thường gặp

| Hiện tượng | Nguyên nhân và cách xử lý |
|---|---|
| Không thấy mục menu | Đang dùng vai trò khác; bấm tên vai trò trên thanh trên cùng để chuyển |
| Gửi duyệt báo lỗi | Thiếu thời lượng, chương rỗng, quiz chưa có câu hỏi…; bấm vào lỗi để tới chỗ sửa |
| Không tìm thấy khóa khi giao học | Khóa chưa xuất bản, hoặc là khóa đào tạo kết hợp (phải giao qua **Lớp học**) |
| Không thấy lớp khi giao học | Lớp còn *Nháp*: chưa xếp đủ buổi học |
| Tab **Điểm danh** bị mờ hoặc không lưu được | Lớp còn *Nháp*, hoặc chưa tới 30 phút trước giờ học |
| Tệp tải lên bị từ chối | Tệp sai loại hoặc nội dung không khớp đuôi tệp (ví dụ đổi tên `.docx` thành `.pdf`) |
| Tài khoản bị tạm khóa | Sai mật khẩu 5 lần; chờ 15 phút hoặc nhờ `admin` mở khóa |
