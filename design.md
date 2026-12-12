# BRAVO LMS — Hệ thống thiết kế giao diện

> Nguồn chuẩn về giao diện của BRAVO LMS: màu, chữ, khoảng cách, thành phần, bố cục, tương tác. Bản 1.0, 12/12/2026.
>
> - **Trạng thái:** đã áp dụng vào `frontend/src` từ 12/12/2026. Mã mới phải theo tài liệu này; đổi token thì sửa cả mục 14.
> - **Phạm vi:** chỉ giao diện. Không đổi nghiệp vụ, CSDL, API, phân quyền. Khi mâu thuẫn, tài liệu nghiệp vụ và đặc tả yêu cầu được ưu tiên.
> - **Lưu ý:** bảng màu navy/teal là lựa chọn của đề tài, không phải bộ nhận diện chính thức đã được BRAVO xác nhận.

**Cách đọc:** "phải" là bắt buộc; "nên" được phép khác nếu có lý do ghi trong mã. Kích thước là px. Token viết dạng `--bravo-*`, giá trị ở mục 14.

| Cần làm | Đọc |
|---|---|
| Trang mới | Mục 6, 8, 10, 16; thêm mục 9 nếu có biểu đồ |
| Thành phần mới hoặc sửa thành phần | Mục 3, 8, 11, 12 |
| Áp dụng giao diện mới vào mã | Mục 14, 15 |

---

## 1. Triết lý thiết kế

Người dùng là nhân viên BRAVO dùng phần mềm nghiệp vụ cả ngày. Giao diện phải giúp họ tìm đúng việc, làm xong và quay lại công việc.

Thứ tự ưu tiên khi phải chọn: **(1)** dễ dùng, **(2)** nhanh cho nghiệp vụ, **(3)** nhất quán, **(4)** tiếp cận được, **(5)** đẹp. Riêng các yêu cầu tiếp cận ghi "phải" ở mục 12 là mức sàn, không được đánh đổi.

| Nguyên tắc | Nghĩa là |
|---|---|
| Việc cần làm đứng trước | Đầu trang là việc đang chờ người dùng, không phải lời chào hay số liệu trang trí |
| Dày thông tin nhưng dễ quét | Bảng là dạng mặc định cho danh sách nghiệp vụ; phân cấp bằng cỡ chữ, độ đậm và khoảng cách trước, màu sau |
| Một cách cho một việc | Cùng một trạng thái, thao tác, định dạng ngày thì giống nhau ở mọi vai trò |
| Màu có nghĩa | Teal là thao tác chính, mục đang chọn, liên kết. Màu ngữ nghĩa là trạng thái. Còn lại là trung tính |
| Không có phần tử vô ích | Không giải thích được phần tử giúp việc gì thì bỏ |

### Hiện trạng trước khi áp dụng

Ghi lại để biết lý do của các quy định; V1 đến V12 đã xử lý ngày 12/12/2026.

Nền tảng: React 18, Vite, Ant Design 5.29, `@ant-design/icons`, TanStack Query. Không có Tailwind hay thư viện CSS khác. Cấu hình giao diện chỉ gồm `colorPrimary` và `borderRadius` trong `src/main.tsx`; `src/index.css` chỉ có vài dòng.

**Giữ lại:** Ant Design và bộ biểu tượng hiện có; khung menu trái theo vai trò (`src/menu.tsx`); các thành phần `StatusTag`/`LabelTag`, `ReasonModal`, `OrgSelects`, `ActivityIcon`, `NotificationBell`, `charts.tsx`, `ReportFilterBar`, `ExportButton`; hàm ngày giờ `src/lib/time.ts`.

**Cần chuẩn hóa:**

| # | Vấn đề | Ở đâu | Quy định mới |
|---|---|---|---|
| V1 | Khoảng 40 chỗ viết thẳng mã màu; cùng nghĩa "hoàn thành" mà có `#52c41a` và `#389e0d` | `LearnPage`, `TrackingTab`, `PathProgressCard`, `documents/shared`, `forum/*`… | Mục 3 |
| V2 | Liên kết và thanh tiến độ màu xanh dương mặc định, không ăn với màu chính | Toàn hệ thống | Mục 3, 14 |
| V3 | Nhãn màu dùng cho cả hình thức học, vai trò, tên giảng viên, danh mục; một dòng bảng có tới 4 nhãn | `CoursesPage`, `ExplorePage`, `UsersPage` | Mục 8.15 |
| V4 | Cùng trạng thái nhưng khác chữ hoặc màu giữa `StatusTag.tsx` và `labels.ts` | Bảng ở mục 8.15 | Mục 8.15 |
| V5 | Tên trang nằm trong tiêu đề thẻ, cỡ 16; trang không có `h1`; `Title` dùng lẫn cấp 3, 4, 5 | Hầu hết các trang | Mục 8.4 |
| V6 | Lối quay lại đặt lúc bên phải, lúc bên trái; chỉ 1 trang có breadcrumb | `ClassDetailPage`, `PathDetailPage`, `TopicPage` | Mục 8.3 |
| V7 | Menu trái cuộn theo trang, mất khỏi màn hình khi bảng dài | `AppLayout` | Mục 6 |
| V8 | Phần trăm lúc `66.67%` lúc `66,7%` | `Progress` so với `fmtRate` | Mục 12 |
| V9 | Nối mã và tên lúc `—` lúc `–` | `CourseDetailPage` so với `LearnPage` | Mục 12 |
| V10 | Danh sách khóa của tôi là lưới thẻ, khó so hạn và tiến độ | `MyCoursesPage` | Mục 10.7 |
| V11 | Trang chủ lặp lại menu, không có việc cần làm (trang tạm từ Sprint 0) | `HomePage` | Mục 10.2 |
| V12 | Cột số ở một số bảng căn trái | `AssignPage`, `ClassesPage` | Mục 8.11 |

---

## 2. Nhận diện thương hiệu

### Logo

| Tệp (trong `frontend/`) | Nội dung | Dùng ở | Cỡ hiển thị |
|---|---|---|---|
| `src/assets/logo.webp` | Đầy đủ, có dòng chú thích | Trang đăng nhập, dưới 992 | Cao 72 |
| `src/assets/logo-gon.webp` | Biểu tượng + "BRAVO LMS" | Không dùng trong ứng dụng (chữ đen, chỉ cho nền trắng) | Cao 40 |
| `src/assets/logo-bieu-tuong.webp` | Chỉ biểu tượng | Đầu menu trái (ô trắng 40, kèm tên chữ trắng 18/700), nửa teal đậm trang đăng nhập | 30 × 30; 52 × 52 |
| `public/favicon.png` | Biểu tượng 64 × 64 | Tab trình duyệt | — |

- **Chỉ đặt logo trên nền trắng hoặc nền rất nhạt.** Trên navy, chữ "BRAVO" chỉ còn tương phản khoảng 1,2:1 và phần xanh đậm của biểu tượng khoảng 1,7:1, gần như không thấy. Trên navy thì đặt **biểu tượng** trong ô trắng 72 bo 10, tên "BRAVO LMS" viết bằng chữ trắng bên cạnh (xem 10.1), vì chưa có tệp logo âm chính thức.
- Vùng trống quanh logo tối thiểu bằng 1/4 chiều cao logo. Trong ô 56 ở đầu menu, khoảng trống trên dưới là 8. Không kéo méo, đổi màu, thêm bóng hay viền.
- Xanh dương, teal, cam của logo được dùng trong giao diện với sắc độ riêng và ý nghĩa cố định (mục 3.5). Dải chuyển màu chỉ thuộc về logo.
- Ảnh logo phải có `alt="BRAVO LMS"`.

### Tính cách

Nghiêm túc, gọn, đáng tin. Giọng văn ngắn, trực tiếp, động từ đứng đầu ("Giao học", "Gửi duyệt"). Không khẩu hiệu, không chấm than, không biểu tượng cảm xúc.

---

## 3. Màu sắc và token ngữ nghĩa

Thành phần chỉ dùng token ngữ nghĩa, **không viết mã màu trực tiếp**. Ngoại lệ duy nhất: `src/theme/theme.ts` và `src/theme/tokens.css`.

### 3.1 Màu chính và màu nền

| Token | Giá trị | Dùng cho |
|---|---|---|
| `--bravo-brand` | `#0B5C53` | Menu trái, ngăn kéo menu, nửa trái trang đăng nhập |
| `--bravo-navy` | `#12213B` | Chỉ còn tooltip và nền trình phát video |
| `--bravo-brand-hover`, `--bravo-brand-active` | `#0F6B61`, `#063F39` | Rê chuột; mục đang chọn trên nền teal đậm |
| `--bravo-on-brand` | `#FFFFFF` | Chữ chính trên teal đậm |
| `--bravo-on-brand-muted` | `#B7DDD7` | Chữ phụ trên teal đậm |
| `--bravo-on-brand-accent` | `#F5B04C` | Vạch mục đang chọn trên menu |
| `--bravo-primary` | `#00796B` | Nút chính, liên kết, vạch tab đang chọn, thanh tiến độ |
| `--bravo-primary-hover` | `#00695C` | Rê chuột trên nút chính, liên kết |
| `--bravo-primary-active` | `#005B50` | Nhấn; màu chữ trên nền teal nhạt |
| `--bravo-primary-subtle` | `#E0F2EF` | Nền mục đang chọn (dòng bảng, ngày, ô chọn) |
| `--bravo-primary-subtle-hover` | `#CDE9E4` | Rê chuột trên mục đang chọn |
| `--bravo-bg-app` | `#E6F0EF` | Nền ứng dụng, ngả teal để cân với menu |
| `--bravo-bg-surface` | `#FFFFFF` | Thẻ, bảng, biểu mẫu, hộp thoại |
| `--bravo-bg-subtle` | `#F3F8F7` | Đầu bảng, vùng phụ, rê chuột trên dòng |
| `--bravo-bg-neutral` | `#EEF1F5` | Nhãn trung tính, rãnh `Segmented` |
| `--bravo-border` | `#E0E4E9` | Viền thẻ, đường kẻ bảng |
| `--bravo-border-strong` | `#CBD3DD` | Viền nút phụ |
| `--bravo-border-control` | `#8592A3` | Viền ô nhập, ô chọn, checkbox, radio |

### 3.2 Chữ

| Token | Giá trị | Dùng cho |
|---|---|---|
| `--bravo-text` | `#182230` | Nội dung chính |
| `--bravo-text-secondary` | `#566479` | Chữ phụ, tiêu đề KPI, trục biểu đồ |
| `--bravo-text-placeholder` | `#64748B` | Gợi ý trong ô nhập, **chỉ trên nền trắng** |
| `--bravo-text-disabled` | `#94A3B8` | **Chỉ** cho thành phần bị khóa |

### 3.3 Ngữ nghĩa

| Nhóm | Đặc | Nền nhạt | Viền | Chữ trên nền nhạt | Nghĩa |
|---|---|---|---|---|---|
| Success | `#16835D` | `#E7F4EE` | `#A9D8C3` | `#12704F` | Hoàn thành, đạt, đã duyệt, đang hoạt động |
| Warning | `#B7791F` | `#FDF4E3` | `#ECD09A` | `#8A5A12` | Chờ xử lý, sắp đến hạn |
| Danger | `#C53D3D` | `#FCEBEB` | `#EFB8B8` | `#A93232` | Quá hạn, không đạt, vắng, thao tác hủy |
| Info | `#2563A6` | `#E8F0F9` | `#B0CBE8` | `#1F5590` | Đang học, đã lập lịch, thông tin |
| Neutral | — | `#EEF1F5` | `#CBD3DD` | `#475569` | Nháp, chưa bắt đầu, đã hủy, ngừng dùng |

Cột "Đặc" dùng cho biểu tượng, chấm, thanh, nền nút. `#B7791F` chỉ đạt 3,64:1 trên nền trắng nên **không dùng làm màu chữ**; chữ cảnh báo dùng `--bravo-warning-text`.

### 3.4 Điểm khác so với bảng màu đề xuất ban đầu

| Đề xuất | Chốt | Lý do (tương phản đã tính) |
|---|---|---|
| Chữ phụ `#64748B` | `#566479` | Trên nền ứng dụng `#F1F3F6` chỉ 4,28:1, dưới mức 4,5. Màu mới đạt 5,41:1 |
| Placeholder `#94A3B8` | `#64748B` | 2,56:1 trên trắng, khó đọc; màu mới 4,76:1 |
| Viền ô nhập `#E0E4E9` | `#8592A3` | 1,28:1, khó thấy ranh giới ô; WCAG 1.4.11 yêu cầu 3:1, màu mới 3,16:1 |
| Chữ trạng thái dùng màu đặc | Thêm màu chữ riêng | Trên nền nhạt cùng nhóm: success 4,18, warning 3,33, danger 4,43. Màu chữ riêng đều từ 5,3 trở lên |
| Chữ mục menu đang chọn `#00796B` | `#005B50` | Tăng từ 4,59 lên 6,94:1 trên `#E0F2EF` |

### 3.5 Quy tắc

- Không dùng tím, hồng, cyan, màu chói, dải chuyển màu. Ngoại lệ: năm màu `--bravo-cover-*` chỉ dùng cho bìa khóa đào tạo và thanh tiến độ trên thẻ có bìa đó. Không dùng màu đặt sẵn của Ant Design (`blue`, `purple`, `cyan`, `gold`, `geekblue`, `magenta`…).
- **Mỗi màu một ý nghĩa.** Thêm màu ở ô biểu tượng, số liệu, biểu đồ thì theo bảng này, không tô cho đẹp:

  | Màu | Nghĩa | Ô biểu tượng (nền / hình và số) |
  |---|---|---|
  | Xanh dương | Ghi danh, đang học, tài khoản | `--bravo-blue-tile` / `--bravo-blue-ink` |
  | Teal | Hoàn thành, đạt, thao tác chính, mục đang chọn | `--bravo-teal-tile` / `--bravo-teal-ink` |
  | Cam | Lịch, buổi học, tham dự, việc đang chờ, cơ cấu tổ chức | `--bravo-amber-tile` / `--bravo-amber-ink` |
  | Đỏ | Chỉ quá hạn, hạn hoàn thành, lỗi, không đạt | `--bravo-red-tile` / `--bravo-red-ink` |
  | Xám | Chưa bắt đầu, số 0 không cần chú ý | `--bravo-bg-neutral` / `--bravo-neutral-text` |

- Bảng, biểu mẫu, báo cáo giữ nền trắng.
- Một vùng nhìn chỉ nên có một nút nền teal.
- Info (xanh dương) không dùng cho liên kết; liên kết là teal.
- Chưa hỗ trợ giao diện tối. Không viết kiểu riêng cho chế độ tối khi chưa có bộ token tối được duyệt.

---

## 4. Chữ

**Font:** giữ font hệ thống, `Segoe UI` đứng đầu. Lý do: có sẵn trên Windows, đủ dấu tiếng Việt, không phải tải font hay đổi CSP. Không cài Inter. Phải đặt `font-family` cho `body`: hiện `body` rơi về font mặc định của trình duyệt (Times New Roman), chỉ phần nằm trong Ant Design mới đúng.

| Vai trò | Cỡ / dòng | Đậm | Màu | Ant Design |
|---|---|---|---|---|
| Tên trang (`h1`) | 24 / 32 | 600 | text | Trong `PageHeader` |
| Tiêu đề khu vực (`h2`) | 18 / 26 | 600 | text | Tiêu đề hộp thoại, khu vực lớn |
| Tiêu đề thẻ | 16 / 24; thẻ nhỏ 15 / 22 | 600 | text | `Card title` |
| Nội dung | 14 / 22 | 400 | text | Mặc định |
| Bảng | 14 / 22; bảng nhỏ 13 / 20 | 400, đầu bảng 600 | text | `Table` |
| Nhãn ô nhập | 13 / 20 | 500 | text | `Form.Item label` |
| Mục menu | 14 / 22 | 500 | text | `Menu` |
| Nút | 14 / 22 | 500 | theo nút | `Button` |
| Chữ phụ, chú thích | 12 / 18 hoặc 13 / 20 | 400 | text-secondary | `Text type="secondary"` |
| Giá trị KPI | 28 / 36 | 600 | text | `Statistic` |

- **`Segoe UI` không có độ đậm 500**; trình duyệt thường hiển thị thành 400. Vì vậy không dựa vào 500 để phân cấp; cần nổi bật thì dùng 600.
- Cỡ nhỏ nhất là 12. Cỡ 11 chỉ cho nhãn trục biểu đồ.
- Chữ đậm chỉ cho tiêu đề, mã định danh, giá trị KPI và dòng tổng.
- Không viết hoa toàn bộ, không giãn chữ, không in nghiêng để nhấn mạnh.
- Số trong bảng và KPI dùng chữ số đều cột: `font-variant-numeric: tabular-nums`.
- Đoạn văn dài (mô tả khóa, bài diễn đàn) rộng tối đa khoảng 75 ký tự (`max-width: 72ch`).

---

## 5. Khoảng cách

Lưới 4px: **4, 8, 12, 16, 20, 24, 32, 40, 48**. Mã hiện có các giá trị 2, 6, 10, 18 thì đổi về bậc gần nhất. Ngoại lệ: khoảng 2 giữa các cột biểu đồ, giữa mục menu và giữa sự kiện trong ô lịch.

| Token | px | Dùng cho |
|---|---|---|
| `--bravo-space-1` | 4 | Nhãn với ô nhập, tên với dòng phụ |
| `--bravo-space-2` | 8 | Biểu tượng với chữ, giữa các nút |
| `--bravo-space-3` | 12 | Giữa các ô lọc, bộ lọc với bảng |
| `--bravo-space-4` | 16 | Giữa các thẻ, lề trong thẻ nhỏ |
| `--bravo-space-5` | 20 | Lề trong thẻ, giữa các trường biểu mẫu |
| `--bravo-space-6` | 24 | Lề nội dung trang, giữa các khu vực |
| `--bravo-space-8`, `-10`, `-12` | 32, 40, 48 | Lề trang đăng nhập, trạng thái rỗng |

Khoảng cách giữa hai khối do khối cha quyết định (`Space`, `Flex`, `Row gutter`), không cộng dồn `marginTop` và `marginBottom`.

---

## 6. Bố cục và co giãn

### Khung ứng dụng

```
┌──────────────┬──────────────────────────────────────────────┐
│ Logo (trắng) │ [Thu gọn] [Ô tìm nhanh]  [Chuông] Họ tên (trắng) │ 56
├──────────────┼──────────────────────────────────────────────┤
│ Menu 240     │ Breadcrumb                                   │
│ (trắng, tự   │ Tên trang                       [Nút chính]  │
│  cuộn riêng) │ Bộ lọc                                       │
│              │ Nội dung (lề 24)                             │
└──────────────┴──────────────────────────────────────────────┘
```

| Phần | Quy định |
|---|---|
| Thanh trên | Cao 56, nền trắng, viền dưới `--bravo-border`, dính đầu trang |
| Menu trái | Rộng 240, thu gọn 64, nền `--bravo-brand`, chữ `#E0F2EF`, tên nhóm `#A9D6CF`. Trên điện thoại, ngăn kéo menu cùng nền. **Dính và cuộn riêng**: `position: sticky; top: 0; height: 100vh`, phần menu `overflow-y: auto`, khối logo đứng yên |
| Nội dung | Lề 24 từ 992 trở lên, 16 dưới mức đó |
| Độ rộng | Bảng, báo cáo, lịch: hết bề ngang. Biểu mẫu: tối đa 720. Trang đọc (tài liệu, chủ đề): tối đa 960 |
| Lưới | `Row gutter={[16, 16]}`, 24 cột |

### Điểm gãy (theo Ant Design)

| Mức | Từ | Hành vi |
|---|---|---|
| xs, sm | 0 | Menu ẩn, mở bằng nút "Mở menu"; ô lọc và nút xếp dọc; bảng cuộn ngang; lịch chuyển sang danh sách |
| md | 768 | Menu thu gọn 64; biểu mẫu 2 cột |
| lg | 992 | Menu 240; lề 24; trang đăng nhập chia đôi |
| xl | 1200 | Bố cục 2 khối cạnh nhau (biểu đồ + bảng, lịch + chi tiết ngày) |
| xxl | 1600 | Hàng KPI 6 thẻ |

- Hai cỡ chính phải kiểm: **1366 × 768** và **1920 × 1080**. Ở 1366, vùng nội dung còn khoảng 1078, trừ lề thẻ còn khoảng 1036; bảng nghiệp vụ nên vừa bề ngang này mà không cuộn.
- **Trang của nhân viên phải dùng được từ 360** (NFR-U04): không che nút, không tràn nội dung chính. Trang quản lý ở cỡ nhỏ chỉ cần đọc và thao tác được, cho phép bảng cuộn ngang.
- Không lồng thẻ trong thẻ để tạo khung. Nội dung trong một thẻ chia bằng tiêu đề và đường kẻ. Thẻ KPI và biểu đồ đặt thẳng trên nền ứng dụng.

---

## 7. Viền, bo góc, độ nổi

| Đối tượng | Bo góc | Viền | Bóng |
|---|---|---|---|
| Nhãn, checkbox | 4 | 1px theo nhóm màu | Không |
| Nút, ô nhập, mục menu | 6 | 1px; ô nhập `border-control`, ô lọc và nút phụ `border-strong` | Không |
| Thẻ, bảng | 10 | 1px `--bravo-border` | `--bravo-shadow-card`, rất nhẹ |
| Danh sách thả, popover, tooltip | 8; tooltip 6 | Không | `--bravo-shadow-popup` |
| Hộp thoại, ngăn kéo | 8; ngăn kéo 0 | Không | `--bravo-shadow-modal` |

- Thẻ ngoài cùng trong vùng nội dung có bóng `--bravo-shadow-card` để tách khỏi nền xám; thẻ lồng bên trong thì không. Bóng không đổi khi rê chuột. Bóng đậm hơn chỉ có nghĩa "nằm đè lên lớp khác".
- Lề ngang của tiêu đề thẻ bằng lề nội dung (16) để chữ thẳng một hàng dọc.
- Không dùng hình viên thuốc. Ngoại lệ: chấm số thông báo, công tắc, thanh tiến độ.

---

## 8. Đặc tả thành phần

### 8.0 Quy ước chung cho mọi thành phần

Các mục sau chỉ ghi phần riêng; phần không ghi thì theo bảng này.

| Trạng thái | Biểu hiện |
|---|---|
| Mặc định | Theo token của thành phần |
| Rê chuột | Đổi nền hoặc màu trong 120–160ms. Không phóng to, không nổi lên |
| Focus bàn phím | Vòng `2px solid --bravo-primary`, cách 2px; trên nền teal đậm là vòng trắng. Không bao giờ bỏ `outline` mà không thay thế |
| Nhấn | Màu `-active` |
| Khóa | Chữ `--bravo-text-disabled`, nền `--bravo-bg-neutral`, con trỏ `not-allowed`. Nút bị khóa do nghiệp vụ phải nói lý do bằng chữ cạnh nút hoặc `Tooltip` (bọc nút trong `span`) |
| Đang xử lý | Nút hiện vòng quay và **không nhận bấm lần hai** (NFR-U03) |
| Lỗi | Viền `--bravo-danger`, dòng lỗi ngay dưới, nêu cách sửa |

Chuẩn chung: cỡ chữ theo mục 4; vùng bấm tối thiểu 24 × 24 trên máy tính, 40 × 40 ở cỡ xs/sm. Nút chỉ có biểu tượng phải có `aria-label` tiếng Việt.

### 8.1 Thanh trên cùng

| | |
|---|---|
| Mục đích | Thu gọn menu, tìm nhanh, chuyển vai trò (khi có từ 2 vai trò), thông báo, tài khoản |
| Hình thức | Cao 56, nền trắng, viền dưới 1px, lề ngang 16–24. Dùng class `bravo-header` |
| Nội dung | Trái: nút thu gọn, ô tìm nhanh rộng tối đa 360 (`HeaderSearch`: gõ rồi chọn danh sách để tìm; ẩn dưới 768 và với QTH). Phải: chuông, ảnh đại diện 32 bằng hai chữ cái đầu tên, họ tên 14/600, vai trò 12 màu chữ phụ |
| Trạng thái | Rê chuột theo nút chữ của Ant Design; focus vòng teal. Số chưa đọc nền `--bravo-danger`, tối đa "99+" |
| Cách dùng | Dưới 576 chỉ còn biểu tượng |
| Tiếp cận | Thẻ `header`; giữ nhãn "Thu gọn menu", "Mở menu", "Thông báo"; menu tài khoản mở được bằng phím |
| Tránh | Vai trò dạng nhãn có viền; logo chữ đen đặt trên navy |

### 8.2 Menu trái

| | |
|---|---|
| Mục đích | Điều hướng của **vai trò đang dùng**; nguồn duy nhất là `src/menu.tsx`. Trang cùng mục dùng `RouteTabs`, không thêm mục menu |
| Hình thức | Nền trắng. Mục cao 36, cách nhau 2, bo 6, biểu tượng 16. Tiêu đề nhóm 12, `--bravo-text-secondary`, không viết hoa toàn bộ |
| Đang chọn | Nền `--bravo-brand-active`, chữ và biểu tượng trắng đậm, vạch trái 3px `--bravo-on-brand-accent` (có vạch để không chỉ dựa vào màu). Vòng focus màu trắng, nằm trong mục |
| Rê chuột | Nền `--bravo-bg-neutral` |
| Cách dùng | Tối đa 1 cấp. Thứ tự nhóm: Học tập, Giảng dạy, Quản lý đào tạo, Quản trị hệ thống. Thu gọn thì hiện tooltip tên mục |
| Tiếp cận | Giữ `aside` và liên kết thật (`Link`) để mở được tab mới; mục đang chọn có `aria-current="page"` |
| Tránh | Nhãn "Mới", số đếm ở mọi mục, menu nhiều cấp. Chỉ hiện số đếm khi là việc phải xử lý (chờ duyệt, chờ chấm) |

### 8.3 Breadcrumb

| | |
|---|---|
| Mục đích | Cho biết vị trí và là lối quay lại **duy nhất** ở trang con |
| Hình thức | 13/20, chữ phụ; cấp cuối màu `--bravo-text`, không là liên kết. Nằm trên tên trang, cách 4 |
| Cách dùng | Chỉ ở trang từ cấp 2. Ví dụ: `Lớp đào tạo / TK-201-2027-01`. Cấp đầu trùng tên mục menu và giữ bộ lọc cũ (NFR-U07) |
| Trạng thái | Cấp trước rê chuột chuyển teal, có gạch chân |
| Tiếp cận | `nav` có `aria-label="Đường dẫn"` |
| Tránh | Breadcrumb ở trang cấp 1; thêm nút "Quay lại" hay liên kết "Danh sách…" ở góc phải |

Ngoại lệ: trang học và trang làm quiz là chế độ tập trung, dùng nút mũi tên trái cạnh tên khóa.

### 8.4 Tiêu đề trang (`PageHeader`)

Thành phần dùng chung cần tạo, thay cho việc đặt tên trang trong `Card title`.

| | |
|---|---|
| Mục đích | Cho biết đang ở đâu và việc chính của trang |
| Hình thức | Breadcrumb (nếu có), rồi một hàng: `h1` 24/32/600 + nhãn trạng thái, bên phải là nút. Dòng phụ 13 tùy chọn. Cách nội dung 16 |
| Cách dùng | Đúng 1 `h1` mỗi trang, trùng tên mục menu. Thực thể viết `MÃ – Tên`. Nhiều nhất 1 nút chính + 2 nút phụ, còn lại vào menu "Thao tác khác" |
| Co giãn | Dưới 768 nút xuống hàng dưới, căn trái |
| Tiếp cận | Tiêu đề hộp thoại, thẻ bắt đầu từ `h2` |
| Tránh | Biểu tượng trước tên trang; đoạn mô tả trang; nền màu |

### 8.5 Nút

| Loại | Ant Design | Hình thức | Dùng khi |
|---|---|---|---|
| Chính | `type="primary"` | Nền teal, chữ trắng | Việc chính của trang hoặc hộp thoại; mỗi vùng 1 nút |
| Phụ | mặc định | Nền trắng, viền `--bravo-border-strong` | Việc khác ngang cấp |
| Bậc ba | `type="text"`, `type="link"` | Không viền | Thao tác trong dòng bảng, trong thẻ |
| Hủy/xóa | `danger` | Viền và chữ `--bravo-danger`; nền đỏ chỉ ở nút xác nhận trong hộp thoại | Hủy lớp, rút học, ngừng công bố, xóa |

- Cao 36; trong bảng 28; trang đăng nhập và nút chính trên điện thoại 40. Lề ngang khoảng 16. Hai nút cách nhau 8.
- Chữ là động từ + đối tượng: "Mở lớp", "Giao học". Không dùng "OK", "Submit", "Thực hiện".
- Biểu tượng chỉ cho thao tác quen: thêm, tải lên, xuất Excel, sửa.
- Trong hộp thoại, nút chính ở ngoài cùng bên phải.
- Không dùng `primary ghost` cho mọi dòng bảng; "Học tiếp" trong bảng là nút phụ cỡ nhỏ.

### 8.6 Ô nhập và ô nhiều dòng

| | |
|---|---|
| Hình thức | Cao 36, nền trắng, viền 1px `--bravo-border-control`, bo 6, lề ngang 12, chữ 14 |
| Nhãn | Ở trên ô, 13, cách 4. Trường bắt buộc có dấu `*`; biểu mẫu ngắn mà mọi trường đều bắt buộc thì không cần |
| Focus | Viền `--bravo-primary`, quầng teal nhạt 2px |
| Gợi ý | Dòng phụ 12 dưới ô cho quy tắc nhập. Placeholder chỉ là ví dụ ("VD: ERP-102"), không thay nhãn |
| Lỗi | "Nhập mã khóa đào tạo", "Mã tối đa 30 ký tự". Kiểm khi rời ô và khi gửi; lỗi máy chủ theo trường thì gắn vào đúng ô |
| Nhiều dòng | 3 dòng, tự giãn tối đa 8, có đếm ký tự nếu giới hạn |
| Bố cục | 1 cột; ghép 2 cột chỉ khi hai trường đi đôi (mã + tên, ngày bắt đầu + kết thúc) |
| Tiếp cận | Nhãn gắn với ô qua `Form.Item name`. Ô tự viết **phải nhận và truyền `id`**, nếu không nhãn mất liên kết (đã từng lỗi ở `CategorySelect`) |
| Tránh | Nhãn nằm trong ô; khóa nút gửi mà không nói thiếu gì |

### 8.7 Ô chọn một và nhiều

| | |
|---|---|
| Hình thức | Như ô nhập. Danh sách thả bo 8, mục cao 36, mục chọn nền `--bravo-primary-subtle`; chọn nhiều kèm dấu tích |
| Cách dùng | Trên 7 mục phải có `showSearch`. Trên 200 mục phải tìm trên máy chủ. Với 2–4 lựa chọn loại trừ nhau cần thấy ngay, dùng `Segmented` hoặc radio |
| Chọn nhiều | `maxTagCount="responsive"`; thẻ đã chọn nền trung tính |
| Dùng lại | `DepartmentSelect`, `PositionSelect`, `CategorySelect`; không viết lại |
| Nhãn trong ô | `MÃ – Tên` với khóa đào tạo, lớp, chương trình |
| Tiếp cận | Trong bộ lọc không có nhãn nhìn thấy thì phải có `aria-label` |
| Tránh | Cắt danh sách ở máy chủ mà giao diện không biết (người phía sau không chọn được) |

### 8.8 Ô chọn ngày, giờ

| | |
|---|---|
| Định dạng | `DD/MM/YYYY`, `DD/MM/YYYY HH:mm`, giờ 24. Tuần bắt đầu từ thứ Hai |
| Hình thức | Như ô nhập. Rộng 140 (ngày), 180 (ngày giờ), 260 (khoảng). Cho gõ tay |
| Khoảng thời gian | `RangePicker` với mốc sẵn: Tháng này, Tháng trước, Quý này, Năm nay (đã có ở `ReportFilterBar`) |
| Cách dùng | Giờ buổi học ghi rõ trong nhãn "(giờ Việt Nam)". Ngày không hợp lệ thì khóa trong lịch, ví dụ ngày ngoài thời gian lớp |
| Tiếp cận | Nhập được hoàn toàn bằng bàn phím, không bắt buộc mở lịch |
| Tránh | Tự cộng trừ 7 giờ; luôn đổi múi giờ bằng `dayjs` từ `src/lib/time.ts` |

### 8.9 Ô tìm kiếm

| | |
|---|---|
| Hình thức | `Input.Search`, rộng 240–280, đứng đầu bộ lọc, có nút xóa |
| Cách dùng | Placeholder nêu trường tìm được ("Mã hoặc tên khóa"). Tìm khi Enter hoặc bấm nút; chỉ tự tìm (trễ 300ms) khi lọc tại chỗ. Tìm mới thì về trang 1 |
| Tiếp cận | Phải có `aria-label` |
| Tránh | Nhiều ô tìm kiếm trên một trang |

### 8.10 Checkbox, radio, công tắc

| | |
|---|---|
| Hình thức | 16 × 16, viền `--bravo-border-control`; đã chọn nền teal. Nhãn bên phải bấm được, cách 8 |
| Dùng gì | Checkbox: chọn nhiều hoặc đồng ý, có hiệu lực khi gửi. Radio: chọn một trong 2–5. Công tắc: bật/tắt có hiệu lực **ngay** |
| Quiz | Radio cho một đáp án, checkbox cho nhiều đáp án; mỗi phương án là một hàng cao tối thiểu 40, bấm được cả hàng |
| Tiếp cận | Nhóm có nhãn (`role="group"` hoặc `fieldset`); công tắc có chữ nói rõ đang bật cái gì |
| Tránh | Công tắc trong biểu mẫu có nút Lưu |

### 8.11 Bảng dữ liệu

Thành phần quan trọng nhất của hệ thống.

| | |
|---|---|
| Khung | Nằm thẳng trong một thẻ trắng viền 1px. Không kẻ dọc, chỉ kẻ ngang `--bravo-border` |
| Đầu bảng | Nền `--bravo-bg-subtle`, chữ 13–14/600, cao 44–48; bảng dài trên 15 dòng thì dính đầu |
| Dòng | `size="middle"`: cao 44–48. `size="small"`: khoảng 38, cho bảng trong thẻ và báo cáo. Dòng có chữ phụ ở cột định danh cao tối đa khoảng 64 |
| Rê chuột, chọn | Nền `--bravo-bg-subtle`, `--bravo-primary-subtle` |
| Căn lề | Chữ, ngày, trạng thái: trái. Số, phần trăm, điểm: **phải**, tiêu đề cột căn theo |
| Ô trống | `—` màu phụ. Không để trắng, không ghi "null", "N/A" |
| Tràn chữ | Tên tối đa 2 dòng rồi cắt, xem đủ ở trang chi tiết hoặc tooltip. Mã, ngày, trạng thái không xuống dòng |

**Thứ tự cột:** định danh (mã + tên), thông tin chính, số liệu, hạn/ngày, trạng thái, thao tác. Nên từ 5 đến 8 cột; thông tin ít dùng đưa vào trang chi tiết hoặc dòng phụ.

**Cột định danh:** tên là liên kết teal dẫn tới chi tiết; dòng phụ 12 ghi danh mục hoặc phiên bản. Nếu cả dòng bấm được (`onRow`) thì vẫn phải có liên kết thật trong ô này để dùng bàn phím.

**Cột thao tác:** luôn ở cuối, căn phải, có tiêu đề "Thao tác". Một thao tác chính hiện thẳng; còn lại vào menu ba chấm có `aria-label` gồm tên đối tượng ("Thao tác với Phạm Minh An"). Bảng cuộn ngang thì ghim cột này.

**Sắp xếp, lọc:** chỉ bật sắp xếp khi API sắp được toàn bộ dữ liệu; bảng phân trang ở máy chủ mà sắp tại chỗ là sai kết quả. Danh sách việc sắp mặc định theo mức gấp.

**Điện thoại (dưới 768):** dùng `components/DataTable` thay cho `Table`. Mỗi dòng thành một khối: cột định danh làm tiêu đề (kèm mã hoặc số thứ tự nếu cột đầu là mã), các cột sau là cặp tên – giá trị, "Thao tác" nằm cuối. Bảng có ô chọn dòng, dòng mở rộng, dòng tổng hoặc `onChange` thì tự giữ dạng bảng cuộn ngang.

**Tránh:** sọc xen kẽ; ảnh đại diện từng dòng; nhãn bọc mọi giá trị; đổi bảng nghiệp vụ thành lưới thẻ trên máy tính; bảng trong bảng quá 1 cấp.

### 8.12 Phân trang

| | |
|---|---|
| Hình thức | Góc phải dưới bảng, cách 16. Tổng số kèm đơn vị ở đầu cụm: "128 lớp". Trang hiện tại viền và chữ teal |
| Cách dùng | Mặc định 20 dòng, chọn được 20/50/100. Ẩn khi dữ liệu cố định dưới 10 dòng |
| Hành vi | Đổi bộ lọc thì về trang 1; sửa xong một dòng thì **giữ nguyên trang** |
| Tránh | Cuộn vô hạn; tải toàn bộ rồi chia trang tại chỗ với danh sách lớn |

### 8.13 Bộ lọc

| | |
|---|---|
| Hình thức | Một hàng trên bảng, cách nhau 12, tự xuống dòng; cách bảng 12. Không có khung riêng. Viền ô nhạt hơn ô nhập (`border-strong`, qua `filterTheme`) vì ô lọc đã có chữ gợi ý và biểu tượng; đây là ngoại lệ có chủ ý của mức viền 3:1 ở mục 12, ô nhập trong biểu mẫu không được dùng |
| Thứ tự | Tìm kiếm, kỳ thời gian, phòng ban, khóa đào tạo, các ô khác, nút "Xóa bộ lọc" (chỉ hiện khi đang lọc) |
| Cách dùng | Có hiệu lực ngay khi chọn, không có nút "Áp dụng". Tối đa 5 ô; thừa thì đưa vào "Lọc thêm" |
| Giữ trạng thái | Nên lưu bộ lọc trên URL (`?status=…&page=2`) để quay lại đúng chỗ (NFR-U07). Không đưa dữ liệu cá nhân như tên, email vào URL |
| Xuất Excel | Nút phụ ở cuối hàng lọc, xuất theo đúng bộ lọc đang xem |

### 8.14 Tab và Segmented

| | |
|---|---|
| Tab | Chia nội dung khác loại của cùng một đối tượng (lớp: Lịch buổi học, Điểm danh, Học viên…). Cao khoảng 44, chữ 14, tab chọn chữ `--bravo-primary-active` + vạch 2px teal. Tối đa 7 tab |
| Segmented | Đổi cách xem hoặc lọc nhanh 2–4 giá trị trên cùng dữ liệu (Tháng/Danh sách, Chờ chấm/Đã chấm) |
| Cách dùng | Số đếm viết trong tên: "Học viên (12)". Nên lưu tab trên URL |
| Tránh | Tab trong tab; dùng tab cho các bước có thứ tự (dùng `Steps`) |

### 8.15 Nhãn trạng thái

| | |
|---|---|
| Mục đích | Chỉ cho **trạng thái thay đổi theo quy trình**. Mỗi dòng bảng nên có 1 nhãn, nhiều nhất 2 |
| Hình thức | Cao 22, chữ 12/400, lề ngang 8, bo 4, nền nhạt + viền + chữ cùng nhóm ngữ nghĩa |
| Cách gọi | Chỉ qua `StatusTag` hoặc `LabelTag`, với 5 giá trị: `default` (neutral), `processing` (info), `success`, `warning`, `error` (danger) |
| Tiếp cận | Luôn có chữ, không chỉ chấm màu (NFR-U05) |

**Không dùng nhãn màu cho:** hình thức học, vai trò, danh mục, phòng ban, tên giảng viên, mã lớp, nguồn ghi danh. Những thứ này là chữ thường ("Self-paced", "Nguyễn Thị Lan (chính)").

**Bảng thống nhất.** Cột cuối là chỗ mã đang lệch, cần sửa:

| Đối tượng | Mã | Chữ | Nhóm | Đang lệch |
|---|---|---|---|---|
| Ghi danh | NOT_STARTED | Chưa bắt đầu | neutral | |
| Ghi danh | IN_PROGRESS | Đang học | info | |
| Ghi danh | COMPLETED | Hoàn thành | success | |
| Ghi danh | CLOSED | Không đạt | danger | "Đã chốt – chưa đạt", đỏ ở `StatusTag`; "Không đạt", vàng ở `labels.ts` |
| Ghi danh | WITHDRAWN | Đã rút | neutral | |
| Ghi danh | CANCELLED | Đã hủy | neutral | Xám ở `StatusTag`, đỏ ở `labels.ts` |
| Phiên bản khóa, tài liệu | DRAFT | Nháp | neutral | |
| Phiên bản khóa, tài liệu | PENDING | Chờ duyệt | warning | |
| Phiên bản khóa | PUBLISHED | Đã xuất bản | success | |
| Tài liệu | PUBLISHED | Đã công bố | success | Khác chữ với khóa đào tạo là có chủ ý |
| Phiên bản tài liệu | APPROVED | Đã duyệt | success | |
| Phiên bản tài liệu | REJECTED | Yêu cầu sửa | danger | |
| Phiên bản khóa | ARCHIVED | Lưu trữ | neutral | `StatusTag` ghi "Ngừng công bố" |
| Khóa, tài liệu | ARCHIVED, UNPUBLISHED | Ngừng công bố | neutral | |
| Chương trình | ACTIVE, ARCHIVED | Đang áp dụng, Ngừng áp dụng | success, neutral | |
| Lớp | DRAFT | Nháp – chưa đủ lịch | neutral | |
| Lớp | SCHEDULED | Đã lập lịch | info | "Đã lên lịch" ở `StatusTag`; màu `blue` đặt sẵn |
| Lớp | IN_PROGRESS | Đang diễn ra | info | |
| Lớp | COMPLETED | Đã kết thúc | neutral | Đang xanh lá; kết thúc lớp chưa phải là kết quả tốt |
| Lớp, buổi học | CANCELLED | Đã hủy | neutral | Đang đỏ |
| Buổi học | PLANNED, DONE | Dự kiến, Đã diễn ra | neutral, success | |
| Điểm danh | PRESENT | Có mặt | success | |
| Điểm danh | ABSENT | Vắng | danger | |
| Điểm danh | EXCUSED | Vắng có phép | neutral | |
| Bài nộp | SUBMITTED | Chờ chấm | warning | Đang là info; đây là việc chờ xử lý |
| Bài nộp | GRADED | Đã chấm | success | |
| Lần làm quiz | IN_PROGRESS, SUBMITTED, EXPIRED | Đang làm, Đã nộp, Hết giờ | info, neutral, warning | |
| Kết quả | PASSED, FAILED | Đạt, Không đạt | success, danger | "Chưa đạt" khi còn lượt làm lại thì dùng warning |
| Tài khoản | ACTIVE, LOCKED | Đang hoạt động, Đã khóa | success, danger | |
| Giao học T1–T4 | NEW | Tạo mới | info | `blue` |
| Giao học T1–T4 | SHARED | Dùng chung | neutral | `gold` |
| Giao học T1–T4 | RECOGNIZED | Công nhận | success | |
| Giao học T1–T4 | RETAKE | Học lại | warning | `purple` |
| Giao học T1–T4 | SKIPPED | Không ghi danh | neutral | |

"Quá hạn" **không phải trạng thái lưu trong CSDL** mà là cờ tính toán: hiện bằng chữ `--bravo-danger-text` cạnh ngày hạn ("Hạn 05/12/2026 · quá hạn 7 ngày"), không thay nhãn trạng thái.

### 8.16 Thẻ KPI

| | |
|---|---|
| Mục đích | Trả lời một câu hỏi bằng một con số có ngữ cảnh |
| Hình thức | Thẻ trắng viền 1px, lề 16, **cùng chiều cao** trong hàng (tối thiểu 104). Tên 13 chữ phụ; giá trị 28/600; dòng ngữ cảnh 12 |
| Ngữ cảnh | Tỷ lệ luôn có tử số / mẫu số: "9,1%" kèm "1 / 11 lượt ghi danh". Mẫu số 0 thì `—` và "Chưa có dữ liệu trong kỳ" |
| Định nghĩa | Biểu tượng thông tin 14 mở tooltip định nghĩa, focus được bằng bàn phím. Mã KPI-0x để trong tooltip, không để ở tên |
| Màu | Ô biểu tượng 32, bo 8 (`.bravo-tile`) đứng trước con số, số cùng màu, theo bảng ở mục 3.5. KPI-04 (quá hạn) xám khi bằng 0, đỏ khi lớn hơn 0. Không tô nền thẻ. `StatRow` dùng cùng kiểu: khai `icon`, `tone` |
| Bố cục | 6 thẻ/hàng từ 1600, 3 thẻ ở 1366, 2 ở sm, 1 ở xs |
| Dạng dải | `KpiRow strip`: 6 chỉ số trong **một** thẻ, ngăn bằng vạch dọc, giá trị 24/600. Dùng ở trang tổng quan, nơi việc cần xử lý quan trọng hơn chỉ số; trang Báo cáo vẫn dùng thẻ rời |
| Tránh | Biểu tượng lớn hơn 32; mũi tên tăng giảm khi API không trả kỳ trước; số liệu không có thật |

### 8.17 Biểu đồ

| | |
|---|---|
| Khung | Thẻ có tiêu đề 15–16, biểu đồ cao 220–280 |
| Đang tải | Khung xám cùng chiều cao |
| Rỗng | Một dòng "Chưa có dữ liệu trong kỳ" |
| Lỗi | `Alert` kèm "Thử lại" |
| Chuẩn chi tiết | Mục 9 |

### 8.18 Lịch

| | |
|---|---|
| Hình thức | Lưới tháng viền `--bravo-border`, đủ 4 cạnh ô; ô cao tối thiểu 96; số ngày 13 ở góc phải trên; ngày ngoài tháng chữ `--bravo-text-disabled` |
| Hôm nay | Số ngày trắng trên ô vuông teal 24 × 24, bo 4 |
| Ngày đang chọn | Nền `--bravo-primary-subtle`. Phải phân biệt được với hôm nay |
| Sự kiện | Cao 22, chữ 12, bo 4, vạch trái 3px. Viết `08:30 TK-201-2027-01`, cắt khi tràn. Tối đa 3, còn lại "+2 sự kiện" |
| Màu | Buổi học và buổi tôi dạy: cam (`amber-tile`, vạch `amber-line`). Hạn hoàn thành: danger, luôn kèm chữ "Hạn". Đã hủy: neutral, gạch ngang + chữ "Đã hủy". Không quá 4 loại, không tô màu theo từng lớp |
| Chi tiết | Bấm sự kiện mở ngăn kéo 420 có địa điểm, link họp, chuẩn bị. Từ xl có cột danh sách của ngày đang chọn |
| Cỡ nhỏ | Mặc định dạng danh sách theo ngày |
| Tiếp cận | Sự kiện là nút thật, nhãn đọc đủ "08:30 đến 11:30, lớp TK-201-2027-01, Phòng họp tầng 3" |
| Tránh | Dùng ký tự `⚑` thay biểu tượng (dùng `FlagOutlined`); hai bộ nút Tháng/Năm chồng chức năng |

### 8.19 Hộp thoại và ngăn kéo

| | |
|---|---|
| Dùng gì | Hộp thoại: tạo/sửa ngắn, xác nhận. Ngăn kéo: xem chi tiết mà không rời danh sách. Trang riêng: trên khoảng 8 trường hoặc nhiều bước |
| Kích thước | Hộp thoại 420 (xác nhận), 520 (mặc định), 640 (biểu mẫu 2 cột), 800 (bảng). Ngăn kéo 420 hoặc 640. Cao quá 80% màn hình thì phần thân cuộn, nút đứng yên |
| Tiêu đề | 18/600, trùng với chữ trên nút mở: "Mở lớp" mở hộp "Mở lớp" |
| Xác nhận | Bắt buộc khi: hủy, rút, xóa, ngừng công bố, chốt kết quả, nộp bài. Nêu rõ đối tượng và hậu quả: "Hủy lớp TK-201-2027-01? 12 học viên sẽ bị hủy ghi danh." Nút ghi đúng hành động ("Hủy lớp"), nút kia là "Đóng" để không lẫn hai chữ "Hủy" |
| Có lý do | Dùng `ReasonModal` (lý do được ghi AuditLogs) |
| Hành vi | Esc để đóng; đã nhập dữ liệu thì hỏi trước khi bỏ. Đóng xong focus về nút đã mở. Gửi lỗi thì giữ nguyên dữ liệu |
| Tiếp cận | Focus nằm trong hộp thoại; tiêu đề gắn với hộp thoại |
| Tránh | Hộp thoại chồng hộp thoại; hộp thoại chỉ để báo thành công; `destroyOnClose` (đã lỗi thời, dùng `destroyOnHidden`) |

### 8.20 Menu thả xuống

| | |
|---|---|
| Hình thức | Rộng 160–280, mục cao 36, bo 8, bóng `--bravo-shadow-popup` |
| Cách dùng | Tối đa 8 mục. Thao tác nguy hiểm nằm cuối, sau đường kẻ, chữ đỏ. Mục chưa dùng được thì khóa kèm lý do; mục ngoài quyền thì ẩn |
| Tiếp cận | Mở bằng Enter, đi bằng phím mũi tên, đóng bằng Esc |
| Tránh | Menu nhiều cấp; giấu việc chính của trang vào menu |

### 8.21 Thông báo

| Loại | Dùng khi | Quy định |
|---|---|---|
| Nổi (`message`) | Kết quả thao tác vừa làm | Trên, giữa; 3 giây, lỗi 5 giây. "Đã mở lớp TK-201-2027-02". Tối đa 3 |
| Trong trang (`Alert`) | Tình trạng kéo dài, lỗi tải, cảnh báo trước thao tác | Ngay trên vùng liên quan; có nút xử lý nếu có |
| Chuông | Việc từ hệ thống hoặc người khác | Popover 360, 8 tin mới nhất. Chưa đọc: chữ đậm + chấm teal + nền `--bravo-primary-subtle` |
| Cạnh trường | Lỗi nhập liệu | Mục 8.6 |

Lỗi từ API đã có trình báo chung trong `src/lib/queryClient.tsx`; màn hình tự hiện lỗi thì đặt `meta.silent` để không báo hai lần. Không báo thành công cho việc tự thấy được (lọc, chuyển trang, tự lưu quiz).

### 8.22 Tooltip

| | |
|---|---|
| Hình thức | Nền `--bravo-navy`, chữ trắng 12, rộng tối đa 280, trễ 300ms |
| Dùng cho | Tên nút biểu tượng, lý do bị khóa, định nghĩa KPI, chữ bị cắt |
| Tiếp cận | Hiện cả khi focus bằng bàn phím |
| Tránh | Chứa thông tin bắt buộc phải biết (điện thoại không rê chuột được); chứa nút, liên kết |

### 8.23 Trạng thái rỗng

| Tình huống | Nội dung |
|---|---|
| Chưa có dữ liệu | Nói rõ và chỉ bước tiếp: "Chưa có lớp nào." + nút "Mở lớp" nếu có quyền |
| Lọc không ra | "Không có lớp phù hợp bộ lọc." + "Xóa bộ lọc" |
| Không còn việc | "Không có bài chờ chấm." Không chúc mừng |

Trong vùng lớn dùng `components/EmptyState` (bảng: `emptyTable`), hình 96 × 64 nét mảnh một điểm nhấn teal, chọn theo loại: `list`, `search` (lọc không ra), `course`, `calendar`, `people`, `done` (hết việc). Trong thẻ nhỏ chỉ một dòng chữ phụ. Lề dọc 24. Không để chữ mặc định "Trống".

### 8.24 Trạng thái đang tải

| Tình huống | Cách hiện |
|---|---|
| Dưới 300ms | Không hiện gì |
| Lần đầu vào trang | `Skeleton` hoặc `Card loading` đúng hình nội dung, tránh giật bố cục |
| Lọc, đổi trang | Giữ dữ liệu cũ, phủ vòng quay của `Table` |
| Nút gửi | `loading` trên chính nút đó |
| Tải tệp, xuất Excel | Thanh tiến độ nếu biết phần trăm, không thì `loading` trên nút |

Không dùng màn hình chờ toàn trang sau khi đã đăng nhập.

### 8.25 Trạng thái lỗi

| Lỗi | Cách hiện |
|---|---|
| Nhập sai | Cạnh trường; khi gửi thì cuộn và focus tới lỗi đầu tiên |
| Vi phạm nghiệp vụ (400, 409) | `Alert` trong hộp thoại hoặc thông báo nổi, dùng câu tiếng Việt của máy chủ |
| Không tải được | `Alert type="error"` tại vùng đó + "Thử lại"; phần khác của trang vẫn dùng được |
| 403, 404 | Trang kết quả (`ErrorPages.tsx`) + "Về trang chủ" |
| Hết phiên | Về trang đăng nhập, đăng nhập xong quay lại trang cũ |
| Tự lưu thất bại (quiz, video) | `Alert` cảnh báo đứng yên tới khi lưu được |

Không hiện mã lỗi kỹ thuật hay vết lỗi cho người dùng.

### 8.26 Tải tệp lên

| | |
|---|---|
| Hình thức | `Upload.Dragger` cao 120–140, viền nét đứt `--bravo-border-control`, nền `--bravo-bg-subtle`. Diễn đàn dùng nút thường |
| Bắt buộc ghi | Loại tệp và dung lượng tối đa **trước khi** chọn tệp; lấy từ API nếu API có trả |
| Tiến trình | Tên, dung lượng, thanh phần trăm. Tải xong: tên tệp + "Thay tệp" |
| Lỗi | Nêu nguyên nhân: "Tệp lớn hơn 20 MB", "Nội dung tệp không khớp đuôi .pdf" |
| Rê tệp vào | Viền teal, nền `--bravo-primary-subtle` |
| Tiếp cận | Dùng được bằng Enter/Space, không chỉ kéo thả |
| Tránh | Báo xong khi tệp mới tải lên mà chưa lưu vào hoạt động hoặc bài nộp |

### 8.27 Biểu tượng

- Chỉ dùng `@ant-design/icons`, kiểu viền (`*Outlined`). Không cài Lucide hay bộ khác.
- Cỡ 14 cạnh chữ nhỏ, 16 mặc định, 20 tối đa; riêng vùng kéo thả tệp được 32. Màu theo chữ bên cạnh.
- Kiểu đặc (`*Filled`) chỉ cho trạng thái hoàn thành trong mục lục trang học.
- Loại hoạt động dùng `ActivityIcon`. Loại tệp có biểu tượng riêng nhưng **một màu** `--bravo-text-secondary`.
- Biểu tượng trang trí đứng cạnh chữ phải có `aria-hidden`.

---

## 9. Chuẩn trực quan hóa dữ liệu

| Câu hỏi | Dạng |
|---|---|
| Một con số bây giờ là bao nhiêu | Thẻ KPI |
| Thay đổi theo tháng | Cột nhóm; trên 12 mốc thì đường |
| So sánh giữa phòng ban, khóa | Bảng có thanh tỷ lệ (`RateBar`), sắp giảm dần |
| Cơ cấu trạng thái | Bảng có thanh tỷ lệ. Không dùng bánh, vành khuyên |

**Màu theo ý nghĩa trước:** ghi danh, đang học xanh dương; hoàn thành teal; chưa bắt đầu xám; chưa đạt đỏ (hằng `CHART` trong `charts.tsx`, truyền qua `color`). Chuỗi không thuộc các nghĩa đó thì lấy **màu chuỗi** dưới đây, đúng thứ tự, không xoay vòng:

| Khe | Token | Giá trị | Trên nền trắng |
|---|---|---|---|
| 1 | `--bravo-chart-1` | `#00897B` | 4,32:1 |
| 2 | `--bravo-chart-2` | `#D97706` | 3,19:1 |
| 3 | `--bravo-chart-3` | `#2563A6` | 6,15:1 |
| 4 | `--bravo-chart-4` | `#B84A62` | 5,01:1 |

Bốn màu này đã qua kiểm tra mù màu tự động cho các cặp cạnh nhau (ΔE thấp nhất 11,3; mức cần 8). Khe 1 sáng hơn màu nút vì `#00796B` không đạt mức đậm màu tối thiểu, ở dạng mảng lớn dễ ngả xám. Cam chỉ để tách chuỗi thứ hai, không dùng làm màu giao diện. Trên 4 chuỗi thì gộp "Khác" hoặc tách biểu đồ.

- Biểu đồ **theo trạng thái** dùng màu ngữ nghĩa ở mục 3.3, không dùng màu chuỗi.
- Một biểu đồ một trục tung, bắt đầu từ 0 với cột. Không trục kép.
- Đường lưới ngang 1px `--bravo-chart-grid`; không lưới dọc, không nền. Cột rộng tối đa 28, bo 4 ở đầu, cách nhau 2. Đường dày 2, điểm 8.
- Trục có đơn vị: "lượt", "%". Nhãn trục 11–12 màu chữ phụ, không dùng màu chuỗi cho chữ.
- Từ 2 chuỗi phải có chú giải phía trên. Rê chuột có tooltip đủ mọi chuỗi và đơn vị.
- **Luôn có nút chuyển "Biểu đồ / Bảng"** (đã có trong `GroupedBarChart`): đây là đường tiếp cận cho trình đọc màn hình.
- Không 3D, không dải chuyển màu, không bóng, không hiệu ứng vẽ dần.
- Chỉ vẽ số liệu API trả về. Không nội suy, không điền số mẫu.

---

## 10. Mẫu cho từng trang

### 10.1 Đăng nhập

Từ 992 chia hai nửa.

| Vùng | Quy định |
|---|---|
| Trái 42% | Nền `--bravo-brand` phẳng. Giữa khối: biểu tượng trong ô trắng 72 + "BRAVO LMS" 32/700 trắng + "Hệ thống đào tạo nội bộ" 14. Dưới, cách 24: hình `LoginArt` (SVG, rộng tối đa 440) vẽ bốn chặng tài liệu, video, kiểm tra, hoàn thành; ẩn với trình đọc màn hình |
| Phải 58% | Nền `--bravo-bg-app`. Biểu mẫu rộng 360 ở giữa, thẻ trắng viền 1px, lề 32. Tiêu đề `h1` "Đăng nhập" 24/600 |
| Trường | Tên đăng nhập, Mật khẩu: ô cao 40, cách nhau 20; tự focus ô đầu; có nút hiện mật khẩu |
| Nút | "Đăng nhập" teal, cao 40, hết bề ngang; Enter để gửi |
| Lỗi | `Alert` trên trường đầu, câu từ máy chủ, không tiết lộ tài khoản có tồn tại hay không |
| Dưới 992 | Bỏ nửa trái; logo cao 72 đặt trên biểu mẫu, trên nền sáng |

Không thêm "Quên mật khẩu", "Ghi nhớ" khi chưa có chức năng (QTH đặt lại mật khẩu). Không ảnh chụp, khẩu hiệu hay hiệu ứng nền.

### 10.2 Trang tổng quan theo vai trò

Chỉ dùng API **đã có**; hiện khối của vai trò đang chọn (chi tiết: `docs/dac-ta-dieu-huong.md`):

| Vai trò | Khối, theo thứ tự | Nguồn |
|---|---|---|
| NV | Khối "Học tiếp" (khóa gấp nhất, bài kế tiếp); chương trình gấp nhất dạng các bước; khóa khác đang học; buổi học kế tiếp; **Lịch học** đầy đủ | `useMyCourses`, `useMyTasks`, `useSchedule` |
| GV | Khối "Buổi dạy kế tiếp"; Bài chờ chấm; Lớp phụ trách; Phiên bản đang soạn; **Lịch giảng dạy** đầy đủ | `useSchedule`, `useGrading`, `useClasses`, `useCourses` |
| QLĐT | Lịch đào tạo (trái) và Công việc cần xử lý (phải); Chỉ số trong kỳ dạng dải; biểu đồ 6 tháng (trái) và Tình hình học tập (phải) | `useSchedule`, `useWorkQueue` và danh sách của từng hàng đợi, `useDashboard` |
| QTH | Ô số liệu (có lượt đăng nhập hôm nay); Tài khoản theo vai trò; Nhân sự theo phòng ban; Tài khoản bị khóa (chỉ khi có); Thao tác mới nhất, không kể đăng nhập | `useUsers`, `useDepartments`, `useAuditLogs` |

- `h1` của NV, GV là lời chào kèm số việc ("Chào Minh An, bạn có 2 khóa đang học"); QTH: "Tổng quan", QLĐT: "Tổng quan đào tạo".
- **Khối rỗng thì ẩn**, không để thẻ chỉ có câu "chưa có": "Bài chờ chấm" khi hết bài, "Tài khoản bị khóa" khi không có ai. Việc đã nằm ở khối nổi không lặp lại trong danh sách bên dưới.
- **Khối nổi** (`Hero`, và đầu trang học ở 10.8): nền trắng, viền `--bravo-focus-border`, vạch trái 5px teal; mỗi trang tối đa một, chỉ cho đúng một việc kế tiếp, nút nói rõ việc ("Vào bài kiểm tra", "Mở lớp"). GV không có buổi dạy thì khối này lấy lớp sắp tới, rồi phiên bản đang soạn; không có việc nào thì không dựng khối. Khóa mà chương trình ghi "học sau" khóa khác không được đưa lên đầu, trừ khi đã quá hạn.
- Không đặt hàng số đếm ở trang NV, GV. Lịch không có trang riêng; `/schedule` và liên kết cũ đưa tới `/#lich`.
- **Khối việc:** mỗi dòng có tên việc (liên kết), bối cảnh 12 ("ERP-101 · hạn 25/01/2027"), một nút nhỏ. Sắp theo mức gấp, tối đa 5 dòng rồi "Xem tất cả". Nút nói đúng việc kế tiếp: "Học tiếp", "Chấm bài", "Xem để duyệt".
- **Lưới trang QLĐT** (`.bravo-board`): từ 1200 mọi hàng chia cùng tỷ lệ 7/5, cách nhau 16, hai thẻ cùng hàng cao bằng nhau. Lịch quyết định chiều cao hàng đầu; danh sách việc và danh sách buổi học cuộn bên trong thẻ. Không thêm thẻ lệch khỏi lưới này.
- **Công việc cần xử lý** (`WorkChecklist`): năm hàng đợi dạng mở/gập; mặc định mở hàng đầu tiên có việc để cả năm hàng luôn thấy được. Ô số là số hệ thống đang đếm (0 xám, đang chờ vàng, quá hạn đỏ). Mỗi việc có liên kết, dòng phụ và nút "Hoàn thành"; bấm thì dòng xuống cuối nhóm, gạch ngang, ghi giờ, có "Hoàn tác". Việc đã xử lý thật trong hệ thống tự chuyển sang hoàn thành. Đánh dấu chỉ lưu trên trình duyệt trong ngày, **không** thay cho duyệt hay chốt, và thẻ phải nói rõ điều đó.
- Bố cục NV, GV, QTH từ 1200: việc cần làm 16 cột, lịch 8 cột. Một khối lỗi thì chỉ khối đó báo lỗi.

### 10.3 Danh sách (khóa, lớp, tài khoản, tài liệu, nhật ký)

`PageHeader` + nút tạo; bên dưới là **một** thẻ chứa bộ lọc, bảng, phân trang. Việc chờ xử lý (phiên bản chờ duyệt) đứng trên bảng chính, dạng khối có tiêu đề "Phiên bản chờ duyệt (3)", không viền vàng quanh thẻ.

### 10.4 Chi tiết (khóa, lớp, chương trình, tài liệu)

Breadcrumb, `h1` dạng `MÃ – Tên` + nhãn trạng thái + nút. Khối thông tin `Descriptions` 2–3 cột, nhãn chữ phụ; trường trống ghi `—`. Phần còn lại chia tab; tab đầu là việc hay làm nhất. Lịch sử thao tác luôn là tab hoặc khối cuối.

### 10.5 Soạn khóa đào tạo

Trái là cây chương/hoạt động, phải là nội dung đang soạn. Thanh trạng thái phiên bản + nút "Gửi duyệt" dính đầu. Danh sách lỗi cần sửa hiện trên cùng, mỗi lỗi bấm được để tới đúng hoạt động. Phiên bản đã xuất bản: `Alert` thông tin và ẩn mọi nút sửa.

### 10.6 Giao học (nhiều bước)

`Steps` 4 bước ngang; mỗi bước một quyết định; nút "Quay lại" và "Tiếp" cố định ở cuối. Bước học viên dùng `LearnerPicker`: bảng lọc bên trái, danh sách đã chọn bên phải (dưới 1200 thì xuống dòng). Bước xem trước dùng bảng nêu rõ T1–T4 bằng chữ và số người từng nhóm **trước** nút xác nhận. Quay lại không mất dữ liệu.

### 10.7 Nhiệm vụ, Khóa đào tạo của tôi, Khám phá

- **Nhiệm vụ, Chương trình đào tạo:** mỗi chương trình một thẻ chặng đường (`PathCard`), sắp quá hạn lên đầu. Mỗi khóa một mốc tròn 44 theo thứ tự học, cột chẵn thấp hơn 36 để đường uốn, hết hàng thì đường vòng ngược lại, đích ở cuối.
  - Số chặng mỗi hàng theo bề rộng thẻ: dưới 520 một cột dọc, dưới 760 hai, còn lại ba hoặc bốn.
  - Đã đạt: mốc xanh có dấu tích, đường liền. Đang ở đây: mốc teal có quầng, nhãn "Bạn đang ở đây", nút nền teal duy nhất trong thẻ. Bị khóa: hình ổ khóa. Chỉ khuyên học sau: giữ số thứ tự, thẻ viền đứt.
- **Khóa đào tạo của tôi:** thẻ có bìa như Khám phá: tên, mã, lớp, nguồn, tiến độ, hạn, nút "Học tiếp". Chỉ gắn nhãn trạng thái khi khác "Đang học", "Hoàn thành".
- **Khám phá:** thẻ có bìa (`CourseCover`, cao 112): nền đậm, chữ trắng, màu theo danh mục: ERP xanh dương, kỹ thuật teal, kỹ năng mềm cam, an toàn thông tin xanh ô liu (`--bravo-cover-0…3`); danh mục khác lấy theo `CategoryId % 5`. Thanh tiến độ trên thẻ cùng màu với bìa, khi hoàn thành vẫn là xanh success, biểu tượng, tên danh mục, hình thức và số giờ. Họa tiết SVG bên phải theo chủ đề danh mục (khối ERP, dòng mã, nhóm người, vòng bảo vệ), sắp xếp theo mã khóa nên mỗi khóa một hình và không đổi giữa các lần mở; trang trí nên ẩn với trình đọc màn hình. Dưới là tên khóa, mô tả 2 dòng, một dòng thông tin chữ phụ và **một** nhãn tình trạng (Mở đăng ký, Đang học, Đã hoàn thành, Chưa mở đăng ký). Thẻ cùng chiều cao, 3 cột; cả thẻ bấm được, chỉ một liên kết thật. Hai danh mục có thể trùng màu nên bìa luôn ghi tên danh mục.

### 10.8 Trang học và quiz

**Chế độ tập trung:** vào `/learn/…` thì menu trái tự thu gọn (mở lại được, rời trang thì về như cũ). Đầu trang là khối nổi (nền trắng, vạch teal): tên khóa, trạng thái, hạn, phần trăm, thanh tiến độ, số hoạt động bắt buộc đã xong.

Trái là mục lục 320 bám theo khi cuộn, có số bài đã xong từng chương (dưới 992 thu vào ngăn kéo), phải là nội dung. Hoạt động đang mở nền `--bravo-primary-subtle`; hoạt động bị khóa có biểu tượng ổ khóa và lý do bằng chữ. Dưới nội dung là hai nút ghi rõ tên bài: "Bài trước", "Bài tiếp theo" (bài cuối: "Xem kết quả khóa đào tạo"); nút tiếp chỉ là nút chính khi bài đang mở đã xong. Thông số quiz, bài tập nằm trong các ô nền nhạt (`bravo-facts`).

Quiz: đồng hồ luôn thấy, đổi warning khi còn 5 phút, danger khi còn 1 phút, kèm chữ. Tình trạng tự lưu hiện bằng chữ nhỏ. Nộp phải xác nhận, nêu số câu chưa trả lời.

### 10.9 Điểm danh, chấm bài, chốt kết quả

Ưu tiên nhập nhanh: bảng mỗi người một dòng, chọn bằng `Segmented` hoặc radio có chữ, có nút điền "Có mặt" cho tất cả. Nút lưu dính dưới. Rời trang khi chưa lưu thì hỏi. Chốt kết quả liệt kê người sẽ bị ghi "Không đạt" trước khi xác nhận.

### 10.10 Báo cáo

Bộ lọc chung, tab, 6 KPI, biểu đồ + bảng, mỗi bảng có "Xuất Excel". Ghi kỳ đang xem và cách đếm bằng một dòng chữ phụ. Dòng tổng đậm, nền `--bravo-bg-subtle`.

### 10.11 Diễn đàn

Danh sách chủ đề: tiêu đề, người đăng, số phản hồi, hoạt động cuối. Bài viết rộng tối đa 960. Câu trả lời được chọn: viền trái 3px success + chữ "Câu trả lời được chọn". Bài bị ẩn: nền neutral, ghi lý do, chỉ người điều hành thấy. Ghim dùng `PushpinOutlined` + chữ "Ghim".

---

## 11. Tương tác và phản hồi

| | |
|---|---|
| Thời lượng | 120ms đổi màu, 160ms mở danh sách/popover, 180ms hộp thoại, ngăn kéo |
| Đường cong | `cubic-bezier(0.2, 0, 0, 1)` |
| Giảm chuyển động | Tôn trọng `prefers-reduced-motion` (có trong `tokens.css`, mục 14) |

- Mọi thao tác ghi dữ liệu có phản hồi ngay (nút chuyển sang đang xử lý) và có kết quả rõ.
- **Giữ ngữ cảnh:** sau khi lưu vẫn ở trang cũ, giữ bộ lọc, trang, tab, vị trí cuộn. Chỉ chuyển trang khi vừa tạo mới một đối tượng có trang chi tiết.
- Việc lặp nhiều lần phải làm được bằng bàn phím: Enter để tìm và gửi, Tab theo thứ tự nhìn thấy, Esc để đóng.
- Không hiện kết quả trước khi máy chủ trả lời với việc có quy tắc nghiệp vụ (ghi danh, giao học, chốt kết quả).
- Cấm: nảy, rung, phóng to khi rê chuột, chuyển màu động, số chạy tăng dần, pháo giấy.

---

## 12. Tiếp cận và bản địa hóa

**Mục tiêu WCAG 2.2 AA.** Đây là mục tiêu thiết kế; chưa có đánh giá độc lập.

| Yêu cầu | Mức phải đạt |
|---|---|
| Tương phản chữ | ≥ 4,5:1; chữ từ 24, hoặc từ 18,7 và đậm, thì ≥ 3:1 |
| Viền ô nhập, biểu tượng mang nghĩa, vòng focus | ≥ 3:1 |
| Bàn phím | Làm được mọi việc, không bẫy focus, phần dính không che phần đang focus |
| Không chỉ dựa vào màu | Trạng thái có chữ; lỗi có chữ; mục chọn có vạch hoặc dấu |
| Cấu trúc | 1 `h1`, tiêu đề không nhảy cấp, `header`/`nav`/`main`; `<html lang="vi">` |
| Cập nhật động | Thông báo và đồng hồ quiz dùng vùng `aria-live="polite"`; đồng hồ chỉ đọc ở mốc 5 phút và 1 phút |
| Phóng to | Dùng được ở 200% |

**Định dạng tiếng Việt**

| Loại | Dạng | Hàm |
|---|---|---|
| Ngày | `12/12/2026` | `fmtDate` |
| Ngày giờ | `12/12/2026 09:55` | `fmtDateTime` (UTC sang giờ Việt Nam) |
| Khoảng | `11/01/2027 – 22/01/2027`, `08:30 – 11:30` | Gạch ngắn có khoảng trắng |
| Số | `1.234` | `toLocaleString('vi-VN')` |
| Phần trăm | `66,7%`, tối đa 1 số lẻ | `fmtRate`; `Progress` phải truyền `format` |
| Điểm | `82,5` (thang 0–100), tối đa 2 số lẻ | `fmtScore` |
| Tiền (nếu sau này có) | `1.234.000 ₫` | `Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' })` |
| Mã + tên | `ERP-101 – Tổng quan BRAVO ERP` | Gạch ngắn, không dùng `—` |
| Trống | `—` | |

**Từ dùng thống nhất**

| Dùng | Không dùng |
|---|---|
| Khóa đào tạo, lớp, buổi học, chương trình đào tạo | Course, session |
| Giao học, mở đăng ký, ghi danh | Assign, enroll |
| Gửi duyệt, yêu cầu sửa, xuất bản (khóa), công bố (tài liệu) | Submit, reject, publish |
| Hoàn thành (tiến độ), Đạt / Không đạt (kết quả) | Passed, fail, trượt |
| Nhân viên (người), học viên (người trong một lớp/khóa) | User, học sinh |
| Tự học trực tuyến, Học kết hợp (nhãn từ `deliveryMode` trong `lib/labels.ts`); tài liệu thiết kế vẫn dùng Self-paced, Blended | "Self-paced", "Blended" trên màn hình |
| Lớp hết lịch là "Đã kết thúc"; ghi danh chốt chưa đạt là "Đã chốt, chưa đạt" | "Hoàn thành" cho cả lớp và người học |
| Hủy (hành động nghiệp vụ), Đóng (tắt hộp thoại) | "Hủy" cho cả hai |

Chỉ viết hoa chữ cái đầu câu, không viết hoa từng từ. Câu lỗi nêu việc cần làm, không đổ lỗi.

---

## 13. Nên và không nên

| Nên | Không nên |
|---|---|
| Bảng cho danh sách quản lý; thẻ có bìa cho khóa đào tạo phía người học | Lưới thẻ lặp lại cho dữ liệu quản lý |
| Một nút teal mỗi vùng | Nhiều nút nền màu cạnh nhau |
| Nhãn cho trạng thái quy trình | Nhãn cho mọi giá trị |
| Viền 1px tách khối | Bóng nặng, kính mờ, khối nổi |
| Tiêu đề chữ thường, cỡ 24 | Tiêu đề quá khổ, dải chào mừng không kèm việc |
| Biểu tượng khi giúp nhận ra nhanh | Biểu tượng trước mọi tiêu đề |
| Số liệu từ API, có mẫu số | Số minh họa, mũi tên tăng giảm tự đặt |
| Một câu hướng dẫn khi thật cần | Đoạn giải thích dài trong giao diện |
| Bo góc 4–8 | Nút viên thuốc, thẻ bo 16 |
| Token | Mã màu, cỡ chữ lẻ viết trong trang |

Cấm hẳn: dải chuyển màu tím/xanh, màu chói, hình minh họa trang trí (ngoại lệ: trang đăng nhập, trạng thái rỗng, bìa khóa đào tạo), biểu tượng cảm xúc, khu vực kiểu trang quảng cáo, hiệu ứng không phục vụ thao tác.

**Câu hỏi kiểm tra:** "Bỏ phần tử này đi, người dùng có làm việc chậm hơn hay nhầm hơn không?" Nếu không thì bỏ.

---

## 14. Token CSS và cấu hình Ant Design

Nội dung dưới đây chép từ mã đang chạy. Giá trị trùng nhau ở cả hai tệp nên **phải sửa cùng lúc**: Ant Design cần mã màu thật để tính màu, không nhận `var(--…)`.

### 14.1 `frontend/src/theme/tokens.css`

```css
:root {
  /* Thương hiệu và màu chính */
  --bravo-brand: #0b5c53;
  --bravo-brand-hover: #0f6b61;
  --bravo-brand-active: #063f39;
  --bravo-on-brand: #ffffff;
  --bravo-on-brand-muted: #b7ddd7;
  --bravo-on-brand-accent: #f5b04c;
  --bravo-navy: #12213b;
  --bravo-primary: #00796b;
  --bravo-primary-hover: #00695c;
  --bravo-primary-active: #005b50;
  --bravo-primary-subtle: #e0f2ef;
  --bravo-primary-subtle-hover: #cde9e4;

  /* Nền và đường viền */
  --bravo-bg-app: #e6f0ef;
  --bravo-bg-surface: #ffffff;
  --bravo-bg-subtle: #f3f8f7;
  --bravo-bg-neutral: #eef1f5;
  --bravo-border: #e0e4e9;
  --bravo-border-strong: #cbd3dd;
  --bravo-border-control: #8592a3;
  --bravo-focus-border: #b5ddd6;

  /* Chữ */
  --bravo-text: #182230;
  --bravo-text-secondary: #566479;
  --bravo-text-placeholder: #64748b;
  --bravo-text-disabled: #94a3b8;

  /* Ngữ nghĩa: màu đặc / nền nhạt / viền / chữ trên nền nhạt */
  --bravo-success: #16835d;
  --bravo-success-bg: #e7f4ee;
  --bravo-success-border: #a9d8c3;
  --bravo-success-text: #12704f;
  --bravo-warning: #b7791f;
  --bravo-warning-bg: #fdf4e3;
  --bravo-warning-border: #ecd09a;
  --bravo-warning-text: #8a5a12;
  --bravo-danger: #c53d3d;
  --bravo-danger-hover: #a93232;
  --bravo-danger-active: #8e2929;
  --bravo-danger-bg: #fcebeb;
  --bravo-danger-border: #efb8b8;
  --bravo-danger-text: #a93232;
  --bravo-info: #2563a6;
  --bravo-info-bg: #e8f0f9;
  --bravo-info-border: #b0cbe8;
  --bravo-info-text: #1f5590;
  --bravo-neutral-text: #475569;

  /* Biểu đồ: dùng đúng thứ tự, không xoay vòng */
  --bravo-chart-1: #00897b;
  --bravo-chart-2: #d97706;
  --bravo-chart-3: #2563a6;
  --bravo-chart-4: #b84a62;
  --bravo-chart-grid: #e0e4e9;
  --bravo-chart-track: #e0e4e9;

  /* Màu theo ý nghĩa cho ô biểu tượng, lịch, thanh số: nền / chữ và hình. Đỏ chỉ dành cho quá hạn, lỗi, không đạt */
  --bravo-blue-tile: #dbe8f7;
  --bravo-blue-ink: #1f5590;
  --bravo-teal-tile: #d3eee9;
  --bravo-teal-ink: #005b50;
  --bravo-amber-tile: #fdebcf;
  --bravo-amber-ink: #8a5a12;
  --bravo-amber-line: #d97706;
  --bravo-red-tile: #fbdfdf;
  --bravo-red-ink: #a93232;

  /* Bìa khóa đào tạo theo danh mục: nền đậm, chữ trắng từ 5:1 trở lên */
  --bravo-cover-0: #1f5590;
  --bravo-cover-1: #00695c;
  --bravo-cover-2: #a8480c;
  --bravo-cover-3: #4f661c;
  --bravo-cover-4: #7c3350;

  /* Khoảng cách */
  --bravo-space-1: 4px;
  --bravo-space-2: 8px;
  --bravo-space-3: 12px;
  --bravo-space-4: 16px;
  --bravo-space-5: 20px;
  --bravo-space-6: 24px;
  --bravo-space-8: 32px;
  --bravo-space-10: 40px;
  --bravo-space-12: 48px;

  /* Kích thước khung */
  --bravo-header-height: 56px;
  --bravo-sidebar-width: 240px;
  --bravo-sidebar-collapsed: 64px;
  --bravo-control-height: 36px;

  /* Bo góc, đổ bóng */
  --bravo-radius-sm: 4px;
  --bravo-radius: 6px;
  --bravo-radius-lg: 10px;
  --bravo-shadow-card: 0 1px 2px rgb(18 33 59 / 6%), 0 2px 6px rgb(18 33 59 / 4%);
  --bravo-shadow-popup: 0 4px 12px rgb(18 33 59 / 12%);
  --bravo-shadow-modal: 0 8px 24px rgb(18 33 59 / 16%);

  /* Chữ */
  --bravo-font: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', Arial, 'Noto Sans', sans-serif;

  /* Chuyển động */
  --bravo-motion-fast: 120ms;
  --bravo-motion: 160ms;
  --bravo-ease: cubic-bezier(0.2, 0, 0, 1);
}

html, body, #root, .ant-app { height: 100%; margin: 0; }
body { background: var(--bravo-bg-app); color: var(--bravo-text); font-family: var(--bravo-font); }

/* Vòng focus bàn phím dùng chung, đủ 3:1 trên mọi nền sáng */
a:focus-visible,
[tabindex]:focus-visible,
.ant-btn:focus-visible,
.ant-menu-item:has(a:focus-visible) { outline: 2px solid var(--bravo-primary); outline-offset: 2px; }

/* Khung: menu trái dính và cuộn riêng, logo đứng yên; mục đang chọn có vạch để không chỉ dựa vào màu */
.bravo-sider.ant-layout-sider { background: var(--bravo-brand); }
.bravo-sider.ant-layout-sider { position: sticky; top: 0; height: 100vh; }
.bravo-sider > .ant-layout-sider-children { display: flex; flex-direction: column; }
.bravo-logo { flex: none; height: var(--bravo-header-height); display: flex; align-items: center; justify-content: center; }
.bravo-brand { display: flex; align-items: center; gap: var(--bravo-space-3); color: var(--bravo-on-brand); font-size: 18px; font-weight: 700; letter-spacing: 0.5px; white-space: nowrap; }
.bravo-brand:hover { color: var(--bravo-on-brand); }
.bravo-brand > span:first-child { display: grid; place-items: center; width: 40px; height: 40px; border-radius: var(--bravo-radius); background: var(--bravo-bg-surface); }
.bravo-sider a:focus-visible, .bravo-nav .ant-menu-item:has(a:focus-visible), .bravo-nav .ant-menu.ant-menu-root.ant-menu-light:focus-visible, .bravo-nav-drawer .ant-drawer-close:focus-visible { outline: 2px solid var(--bravo-on-brand); outline-offset: -2px; }
.bravo-nav-drawer.ant-drawer-content { background: var(--bravo-brand); }
.bravo-nav-drawer .ant-drawer-header { border-bottom-color: var(--bravo-brand-hover); }
.bravo-nav-drawer .ant-drawer-close { color: var(--bravo-on-brand-muted); }
.bravo-nav { flex: 1; min-height: 0; overflow: hidden auto; scrollbar-width: thin; scrollbar-color: rgb(255 255 255 / 30%) transparent; }
.bravo-nav .ant-menu.ant-menu-root.ant-menu-light:not(.ant-menu-horizontal) { border-inline-end: 0; }
.bravo-nav .ant-menu-inline-collapsed .ant-menu-item-group-title { height: 0; margin: var(--bravo-space-2) var(--bravo-space-4); padding: 0; border-top: 1px solid rgb(255 255 255 / 20%); font-size: 0; }
.bravo-nav .ant-menu-inline-collapsed .ant-menu-item-group:first-child > .ant-menu-item-group-title { display: none; }
.bravo-nav .ant-menu-item-selected { box-shadow: inset 3px 0 0 var(--bravo-on-brand-accent); font-weight: 600; }
.bravo-header { position: sticky; top: 0; z-index: 10; display: flex; align-items: center; gap: var(--bravo-space-2); border-bottom: 1px solid var(--bravo-border); }
.bravo-header-fill { flex: 1; min-width: 0; display: flex; }
.bravo-header .bravo-header-search { width: 100%; max-width: 360px; }
.bravo-avatar.ant-avatar { background: var(--bravo-primary-subtle); color: var(--bravo-primary-active); font-size: 12px; font-weight: 600; }
.bravo-header-muted { color: var(--bravo-text-secondary); font-size: 12px; font-weight: 400; }
.bravo-content { padding: var(--bravo-space-4); min-width: 0; outline: none; }
@media (min-width: 992px) { .bravo-content { padding: var(--bravo-space-6); } }

/* Lối tắt bỏ qua menu: chỉ hiện khi dùng phím Tab */
.bravo-skip { position: absolute; left: -9999px; z-index: 1100; padding: 8px 16px; background: var(--bravo-bg-surface); }
.bravo-skip:focus { left: 8px; top: 8px; }

/* Tiêu đề trang và bộ lọc */
.bravo-page-header { margin-bottom: var(--bravo-space-4); }
.bravo-page-header nav { margin-bottom: var(--bravo-space-1); }
.bravo-page-header-row { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: var(--bravo-space-2) var(--bravo-space-4); min-height: 36px; }
.bravo-page-header-title { display: flex; flex-wrap: wrap; align-items: center; gap: var(--bravo-space-1) var(--bravo-space-3); min-width: 0; }
.bravo-page-header-title h1.ant-typography { margin: 0; font-size: 24px; line-height: 32px; font-weight: 600; overflow-wrap: anywhere; }
.bravo-page-header-actions { display: flex; flex-wrap: wrap; gap: var(--bravo-space-2); }
.bravo-filter-bar { display: flex; flex-wrap: wrap; align-items: center; gap: var(--bravo-space-3); margin-bottom: var(--bravo-space-3); }
.bravo-filter-more { display: grid; gap: var(--bravo-space-3); width: min(280px, 80vw); }
.bravo-filter-more .ant-select, .bravo-filter-more .ant-picker { width: 100% !important; }
.bravo-filter-bar .ant-segmented { max-width: 100%; overflow-x: auto; }
@media (max-width: 575px) {
  .bravo-filter-bar > .ant-select, .bravo-filter-bar > .ant-picker, .bravo-filter-bar > .bravo-search { width: 100% !important; }
}

/* Chữ phụ và tiện ích nhỏ dùng trong ô bảng */
.bravo-sub { color: var(--bravo-text-secondary); font-size: 12px; line-height: 18px; }
.bravo-danger { color: var(--bravo-danger-text); }
/* Chữ có chú giải khi rê chuột hoặc chọn bằng bàn phím */
.bravo-hint { text-decoration: underline dotted; text-underline-offset: 3px; cursor: help; }
/* Nút mở ngăn kéo nằm trong dòng chữ: trông như liên kết nhưng vẫn là nút để dùng bàn phím */
.ant-btn.bravo-inline-link { height: auto; padding: 0; font-weight: 400; white-space: normal; text-align: start; }
.bravo-nowrap { white-space: nowrap; }
.bravo-clamp-2 { display: -webkit-box; -webkit-box-orient: vertical; -webkit-line-clamp: 2; overflow: hidden; }
.bravo-sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; }
.bravo-dot { flex: none; width: 8px; height: 8px; border-radius: 4px; margin-top: 7px; background: var(--bravo-primary); }
.ant-list .ant-list-item.bravo-notification { align-items: flex-start; justify-content: flex-start; gap: var(--bravo-space-3); padding: var(--bravo-space-2) var(--bravo-space-3); }
.bravo-notification:hover { background: var(--bravo-bg-subtle); }
.bravo-stack { display: flex; flex-direction: column; gap: var(--bravo-space-4); }
.bravo-stack > * { min-width: 0; }
.bravo-stack > .bravo-page-header { margin-bottom: 0; }

/* Cây chương – hoạt động: trình soạn khóa và trang học */
.bravo-outline-head { padding: 6px var(--bravo-space-2); border-radius: var(--bravo-radius); background: var(--bravo-bg-subtle); font-weight: 600; }
.bravo-outline-item { display: flex; align-items: center; gap: var(--bravo-space-1); padding: 6px var(--bravo-space-2); border-radius: var(--bravo-radius); }
.bravo-outline-item:hover { background: var(--bravo-bg-subtle); }
.bravo-outline-item.is-active { background: var(--bravo-primary-subtle); }
.bravo-outline-button { flex: 1; min-width: 0; display: flex; align-items: flex-start; gap: var(--bravo-space-2); padding: 0; border: 0; background: none; color: inherit; font: inherit; text-align: start; cursor: pointer; }
.bravo-outline-button > .anticon, .bravo-outline-button > .ant-progress { margin-top: 4px; line-height: 1; }
.bravo-outline-list { list-style: none; margin: 0 0 var(--bravo-space-2); padding: 0; }

/* Danh sách dọc thay bảng ở màn hình hẹp */
.bravo-plain-list { list-style: none; margin: 0; padding: 0; }
.bravo-plain-list > li { display: flex; flex-direction: column; align-items: stretch; gap: var(--bravo-space-1); padding-block: var(--bravo-space-3); border-top: 1px solid var(--bravo-border); }
.bravo-plain-list > li:first-child { border-top: 0; padding-top: 0; }
.bravo-plain-list > li:last-child { padding-bottom: 0; }
.bravo-list-line { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: var(--bravo-space-1) var(--bravo-space-2); }

/* Thẻ khóa đào tạo có bìa: Khám phá, Khóa đào tạo của tôi */
.ant-card-cover > .bravo-cover { position: relative; display: flex; flex-direction: column; justify-content: space-between; height: 112px; padding: var(--bravo-space-3) var(--bravo-space-4); color: #fff; font-size: 13px; line-height: 20px; font-weight: 600; overflow: hidden; }
.bravo-cover > svg { position: absolute; inset: 0; width: 100%; height: 100%; opacity: 0.7; }
.bravo-cover > :not(svg) { position: relative; }
.bravo-cover-icon { font-size: 24px; line-height: 1; }
.bravo-cover-meta { font-size: 12px; line-height: 18px; font-weight: 400; }
.bravo-cover.is-tone-0 { background: var(--bravo-cover-0); }
.bravo-cover.is-tone-1 { background: var(--bravo-cover-1); }
.bravo-cover.is-tone-2 { background: var(--bravo-cover-2); }
.bravo-cover.is-tone-3 { background: var(--bravo-cover-3); }
.bravo-cover.is-tone-4 { background: var(--bravo-cover-4); }
.bravo-course-card:has(.is-tone-0) .ant-progress-status-normal .ant-progress-bg { background: var(--bravo-cover-0); }
.bravo-course-card:has(.is-tone-1) .ant-progress-status-normal .ant-progress-bg { background: var(--bravo-cover-1); }
.bravo-course-card:has(.is-tone-2) .ant-progress-status-normal .ant-progress-bg { background: var(--bravo-cover-2); }
.bravo-course-card:has(.is-tone-3) .ant-progress-status-normal .ant-progress-bg { background: var(--bravo-cover-3); }
.bravo-course-card:has(.is-tone-4) .ant-progress-status-normal .ant-progress-bg { background: var(--bravo-cover-4); }
.bravo-course-card.ant-card { display: flex; flex-direction: column; overflow: hidden; }
.bravo-course-card .bravo-card-title a { color: var(--bravo-text); }
.bravo-course-card:hover .bravo-card-title a { color: var(--bravo-primary-hover); }
.bravo-card-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(min(280px, 100%), 1fr)); gap: var(--bravo-space-4); list-style: none; margin: 0; padding: 0; }
.bravo-course-card { height: 100%; }
.bravo-course-card:hover { border-color: var(--bravo-primary); }
.bravo-course-card > .ant-card-body { display: flex; flex-direction: column; gap: var(--bravo-space-2); flex: 1; }
.bravo-course-card > .ant-card-body > :last-child { margin-top: auto; }
h2.ant-typography.bravo-card-title, h3.ant-typography.bravo-card-title { margin: 0; font-size: 16px; line-height: 24px; font-weight: 600; }

/* Lựa chọn có viền: chọn lớp khi đăng ký */
.bravo-choice { font-size: 14px; line-height: 22px; padding: var(--bravo-space-3) var(--bravo-space-4); border: 1px solid var(--bravo-border); border-radius: var(--bravo-radius); }
.bravo-choice.is-selected { border-color: var(--bravo-primary); background: var(--bravo-primary-subtle); }

/* Trang làm quiz */
.bravo-timer { display: inline-flex; align-items: center; gap: var(--bravo-space-2); padding: 4px 12px; border: 1px solid var(--bravo-border-strong); border-radius: var(--bravo-radius); background: var(--bravo-bg-surface); font-size: 16px; font-weight: 600; font-variant-numeric: tabular-nums; }
.bravo-timer.is-warning { border-color: var(--bravo-warning-border); background: var(--bravo-warning-bg); color: var(--bravo-warning-text); }
.bravo-timer.is-danger { border-color: var(--bravo-danger-border); background: var(--bravo-danger-bg); color: var(--bravo-danger-text); }
.bravo-quiz-numbers { display: flex; flex-wrap: wrap; gap: var(--bravo-space-2); }
.bravo-quiz-numbers .ant-btn { width: 32px; height: 32px; padding: 0; }
.bravo-quiz-numbers .ant-btn.is-answered:not(.ant-btn-primary) { background: var(--bravo-primary-subtle); border-color: var(--bravo-primary); }

/* Tổng quan: khối nổi (nền trắng, vạch teal) cho đúng một việc kế tiếp, lộ trình, buổi học, lịch */
.bravo-hero { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: var(--bravo-space-4) var(--bravo-space-8); padding: var(--bravo-space-6); border: 1px solid var(--bravo-focus-border); border-radius: var(--bravo-radius-lg); background: var(--bravo-bg-surface); box-shadow: inset 5px 0 0 var(--bravo-primary), var(--bravo-shadow-card); }
.bravo-hero-main { flex: 1; min-width: min(280px, 100%); }
.bravo-hero-label { color: var(--bravo-text-secondary); font-size: 13px; line-height: 20px; }
.bravo-hero h2.ant-typography { margin: 2px 0 var(--bravo-space-1); color: var(--bravo-text); font-size: 22px; line-height: 30px; font-weight: 600; overflow-wrap: anywhere; }
.bravo-hero-bar { display: flex; align-items: center; gap: var(--bravo-space-3); max-width: 420px; margin-top: var(--bravo-space-3); font-size: 13px; }
.bravo-hero-bar > div { flex: 1; height: 6px; border-radius: 3px; background: var(--bravo-chart-track); overflow: hidden; }
.bravo-hero-bar > div > div { height: 100%; border-radius: 3px; background: var(--bravo-primary); }
.bravo-hero-side { display: flex; flex-direction: column; align-items: flex-start; gap: var(--bravo-space-2); }
.bravo-hero-late, .bravo-learn-head .bravo-danger { color: var(--bravo-danger-text); font-weight: 600; }

/* Trang học, chế độ tập trung: đầu trang có tiến độ, mục lục bám theo khi cuộn, nội dung chiếm phần còn lại */
.bravo-learn-head { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: var(--bravo-space-3) var(--bravo-space-8); padding: var(--bravo-space-4) var(--bravo-space-6); border: 1px solid var(--bravo-focus-border); border-radius: var(--bravo-radius-lg); background: var(--bravo-bg-surface); box-shadow: inset 5px 0 0 var(--bravo-primary), var(--bravo-shadow-card); }
.bravo-learn-head .bravo-page-header { flex: 1; min-width: min(320px, 100%); margin: 0; }
.bravo-learn-progress { flex: none; width: min(300px, 100%); }
.bravo-learn-progress .bravo-hero-bar { margin-block: var(--bravo-space-1); max-width: none; }
.bravo-learn-rate strong { font-size: 22px; line-height: 28px; font-weight: 600; font-variant-numeric: tabular-nums; }
.bravo-learn { display: flex; align-items: flex-start; gap: var(--bravo-space-4); }
.bravo-learn-main { flex: 1; min-width: 0; }
.bravo-learn-outline.ant-card { flex: none; width: 320px; position: sticky; top: calc(var(--bravo-header-height) + var(--bravo-space-4)); display: flex; flex-direction: column; max-height: calc(100vh - var(--bravo-header-height) - var(--bravo-space-8)); }
.bravo-learn-outline > .ant-card-body { min-height: 0; overflow-y: auto; padding: var(--bravo-space-2); scrollbar-width: thin; }
.bravo-learn-outline .bravo-outline-head, .ant-drawer .bravo-outline-head { display: flex; justify-content: space-between; align-items: baseline; gap: var(--bravo-space-2); }
.bravo-learn-panel > .ant-card-body { min-height: min(360px, 45vh); }
.bravo-learn-title { display: flex; align-items: center; gap: var(--bravo-space-3); padding-block: var(--bravo-space-1); overflow-wrap: anywhere; }
.bravo-learn-title > .ant-tag { margin-inline-start: auto; }
.bravo-learn-title .bravo-sub { font-weight: 400; }
.bravo-learn-type { flex: none; display: grid; place-items: center; width: 40px; height: 40px; border-radius: var(--bravo-radius); background: var(--bravo-primary-subtle); color: var(--bravo-primary-active); font-size: 20px; }
.bravo-learn-nav { display: flex; flex-wrap: wrap; justify-content: space-between; gap: var(--bravo-space-3); margin-top: var(--bravo-space-4); }
.bravo-learn-nav > .ant-btn { height: auto; max-width: 100%; padding: var(--bravo-space-2) var(--bravo-space-4); text-align: start; white-space: normal; }
.bravo-learn-nav > .ant-btn.is-next { text-align: end; margin-inline-start: auto; }
.bravo-learn-nav small { display: block; font-size: 12px; line-height: 18px; font-weight: 400; }
.bravo-facts { display: grid; grid-template-columns: repeat(auto-fit, minmax(132px, 1fr)); gap: var(--bravo-space-3); margin: 0; }
.bravo-facts > div { padding: var(--bravo-space-3) var(--bravo-space-4); border-radius: var(--bravo-radius); background: var(--bravo-bg-subtle); }
.bravo-facts dt { color: var(--bravo-text-secondary); font-size: 12px; line-height: 18px; }
.bravo-facts dd { display: flex; flex-wrap: wrap; align-items: center; gap: 0 var(--bravo-space-2); margin: 0; font-size: 18px; line-height: 26px; font-weight: 600; font-variant-numeric: tabular-nums; }
/* Chương trình đào tạo dạng chặng đường: --trail-cols chặng mỗi hàng, hàng chẵn vòng ngược, đường đi qua tâm mốc 44px */
.bravo-trail-summary { display: flex; align-items: center; gap: var(--bravo-space-4); margin-bottom: var(--bravo-space-6); }
.bravo-trail-summary .ant-progress-text { font-size: 13px; font-weight: 600; }
.bravo-trail { --trail-gap: var(--bravo-space-6); --trail-dip: 36px; display: grid; grid-template-columns: repeat(var(--trail-cols), minmax(0, 1fr)); gap: var(--trail-gap) var(--bravo-space-6); margin: 0; padding: 0 var(--bravo-space-8); list-style: none; }
.bravo-trail > li { position: relative; display: flex; flex-direction: column; align-items: center; gap: var(--bravo-space-3); min-width: 0; padding-bottom: var(--trail-dip); }
.bravo-trail > .is-low { padding-block: var(--trail-dip) 0; }
.bravo-trail > .is-low > .bravo-road { top: calc(19px + var(--trail-dip)); }
.bravo-trail-stop { position: relative; z-index: 1; flex: none; display: grid; place-items: center; width: 44px; height: 44px; border: 2px solid var(--bravo-border-control); border-radius: 50%; background: var(--bravo-bg-surface); color: var(--bravo-neutral-text); font-size: 16px; font-weight: 700; }
.is-done > .bravo-trail-stop { border-color: var(--bravo-success); background: var(--bravo-success); color: #fff; }
.is-current > .bravo-trail-stop { border-color: var(--bravo-primary); background: var(--bravo-primary); color: #fff; box-shadow: 0 0 0 6px var(--bravo-primary-subtle-hover); }
.is-waiting > .bravo-trail-stop { background: var(--bravo-bg-neutral); }
.bravo-trail-end > .bravo-trail-stop { border-radius: var(--bravo-radius-lg); }
.bravo-trail-end:not(.is-done) > .bravo-trail-stop { border-color: var(--bravo-amber-line); background: var(--bravo-amber-tile); color: var(--bravo-amber-ink); }
.bravo-trail-end > div { text-align: center; }
.bravo-road { position: absolute; top: 19px; border: 0 dashed var(--bravo-border-control); pointer-events: none; }
.is-done > .bravo-road { border-style: solid; border-color: var(--bravo-success); }
.bravo-road-curve { position: absolute; top: 22px; width: calc(100% + var(--bravo-space-6)); height: var(--trail-dip); overflow: visible; fill: none; stroke: var(--bravo-border-control); stroke-width: 6px; stroke-dasharray: 12 7; pointer-events: none; }
.bravo-road-curve > path { vector-effect: non-scaling-stroke; }
.is-done > .bravo-road-curve { stroke: var(--bravo-success); stroke-dasharray: none; }
.bravo-road-curve.is-right { left: 50%; }
.bravo-road-curve.is-left { right: 50%; }
.bravo-road.is-turn-right, .bravo-road.is-turn-left { height: calc(100% + var(--trail-gap) + 6px); border-block-width: 6px; }
.bravo-road.is-turn-right { left: 50%; right: -24px; border-right-width: 6px; border-radius: 0 36px 36px 0; }
.bravo-road.is-turn-left { right: 50%; left: -24px; border-left-width: 6px; border-radius: 36px 0 0 36px; }
.bravo-trail-card { position: relative; flex: 1; align-self: stretch; display: flex; flex-direction: column; gap: var(--bravo-space-2); min-width: 0; padding: var(--bravo-space-4); border: 1px solid var(--bravo-border); border-radius: var(--bravo-radius-lg); background: var(--bravo-bg-surface); box-shadow: var(--bravo-shadow-card); }
.is-current > .bravo-trail-card { border-color: var(--bravo-primary); box-shadow: inset 0 3px 0 var(--bravo-primary), var(--bravo-shadow-card); }
.is-waiting > .bravo-trail-card { border-style: dashed; border-color: var(--bravo-border-strong); background: var(--bravo-bg-subtle); box-shadow: none; }
.bravo-trail-here { align-self: flex-start; padding: 0 var(--bravo-space-2); border-radius: var(--bravo-radius-sm); background: var(--bravo-primary-subtle); color: var(--bravo-primary-active); font-size: 12px; line-height: 20px; font-weight: 600; }
.bravo-trail-name { font-weight: 600; overflow-wrap: anywhere; }
.bravo-trail-action { margin-top: auto; align-self: flex-start; }
.bravo-trail.is-single { --trail-gap: var(--bravo-space-4); --trail-dip: 0px; padding: 0; }
.bravo-trail.is-single > li { flex-direction: row; align-items: flex-start; }
.bravo-trail.is-single .bravo-trail-end > div { text-align: start; }
.bravo-road.is-down { top: 22px; left: 19px; height: calc(100% + var(--trail-gap)); border-left-width: 6px; }
.bravo-step { display: flex; align-items: flex-start; gap: var(--bravo-space-3); padding-block: 6px; }
.bravo-step > .anticon { font-size: 18px; margin-top: 2px; color: var(--bravo-border-control); }
.bravo-step.is-done > .anticon { color: var(--bravo-success); }
.bravo-step.is-active > .anticon { color: var(--bravo-primary); }
.bravo-step.is-active > :nth-child(2) { font-weight: 600; }
.bravo-step > :nth-child(2) { flex: 1; min-width: 0; overflow-wrap: anywhere; }
.bravo-date-row { display: flex; gap: var(--bravo-space-4); align-items: flex-start; }
.bravo-date-tile { flex: none; width: 56px; padding-block: var(--bravo-space-2); border-radius: var(--bravo-radius); background: var(--bravo-amber-tile); color: var(--bravo-amber-ink); text-align: center; font-size: 12px; line-height: 16px; }
.bravo-date-tile strong { display: block; font-size: 22px; line-height: 26px; }
.bravo-schedule { scroll-margin-top: calc(var(--bravo-header-height) + var(--bravo-space-4)); }
.bravo-schedule .bravo-filter-bar > .bravo-card-title { margin-inline-end: var(--bravo-space-3); }
h2.ant-typography.bravo-section-title { margin: var(--bravo-space-2) 0 0; font-size: 18px; line-height: 26px; font-weight: 600; }
.bravo-kpi { height: 100%; min-height: 104px; }
.bravo-kpi .ant-statistic-title { margin-bottom: 0; }
/* Ô biểu tượng có màu đứng trước con số; con số cùng màu với ô */
.bravo-tile { display: inline-grid; place-items: center; width: 32px; height: 32px; border-radius: 8px; background: var(--tile-bg); color: var(--tile-ink); font-size: 16px; vertical-align: 2px; }
.is-blue { --tile-bg: var(--bravo-blue-tile); --tile-ink: var(--bravo-blue-ink); }
.is-teal { --tile-bg: var(--bravo-teal-tile); --tile-ink: var(--bravo-teal-ink); }
.is-amber { --tile-bg: var(--bravo-amber-tile); --tile-ink: var(--bravo-amber-ink); }
.is-red { --tile-bg: var(--bravo-red-tile); --tile-ink: var(--bravo-red-ink); }
.is-neutral { --tile-bg: var(--bravo-bg-neutral); --tile-ink: var(--bravo-neutral-text); }
.bravo-tinted .ant-statistic-content { color: var(--tile-ink); }
.bravo-tinted .ant-statistic .ant-statistic-content .ant-statistic-content-prefix { margin-inline-end: var(--bravo-space-2); }
.bravo-plain-list > li.bravo-work-item { flex-direction: row; align-items: center; justify-content: space-between; gap: var(--bravo-space-3); padding-block: var(--bravo-space-2); }
.bravo-work-item > :first-child { flex: 1; min-width: 0; overflow-wrap: anywhere; }
.bravo-work-item > :not(:first-child) { flex: none; }

/* Lịch: buổi học, buổi dạy màu cam; hạn hoàn thành đỏ kèm chữ; không tô theo lớp */
.is-learn, .is-teach { --event-bg: var(--bravo-amber-tile); --event-line: var(--bravo-amber-line); --event-text: var(--bravo-amber-ink); }
.is-due { --event-bg: var(--bravo-danger-bg); --event-line: var(--bravo-danger); --event-text: var(--bravo-danger-text); }
.is-cancelled { --event-bg: var(--bravo-bg-neutral); --event-line: var(--bravo-text-disabled); --event-text: var(--bravo-neutral-text); }
.bravo-legend { display: flex; flex-wrap: wrap; gap: var(--bravo-space-1) var(--bravo-space-4); margin-bottom: var(--bravo-space-3); color: var(--bravo-text-secondary); font-size: 12px; }
.bravo-legend > span:not(.bravo-legend-note)::before { content: ''; display: inline-block; width: 12px; height: 12px; margin-inline-end: 6px; vertical-align: -2px; border-radius: 2px; background: var(--event-bg); border-inline-start: 3px solid var(--event-line); }
.bravo-event { display: block; width: 100%; height: 22px; padding: 0 var(--bravo-space-1); border: 0; border-inline-start: 3px solid var(--event-line); border-radius: var(--bravo-radius-sm); background: var(--event-bg); color: var(--event-text); font: inherit; font-size: 12px; line-height: 22px; text-align: start; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; cursor: pointer; }
.bravo-event.is-cancelled { text-decoration: line-through; }
.bravo-event:focus-visible, .bravo-outline-button:focus-visible { outline: 2px solid var(--bravo-primary); outline-offset: 1px; }
.bravo-plain-list > li.bravo-event-row { gap: 0; padding: 2px 0 2px var(--bravo-space-3); margin-block: var(--bravo-space-3); border-top: 0; box-shadow: inset 3px 0 0 var(--event-line); }
.bravo-calendar.ant-picker-calendar .ant-picker-content { table-layout: fixed; }
.bravo-calendar.ant-picker-calendar .ant-picker-panel { border-top: 0; }
.bravo-calendar.ant-picker-calendar .ant-picker-body { padding: 0; }
.bravo-calendar.ant-picker-calendar .ant-picker-content th { height: 32px; padding: 0 var(--bravo-space-2); line-height: 32px; text-align: end; color: var(--bravo-text-secondary); font-size: 12px; font-weight: 600; }
.bravo-calendar.ant-picker-calendar td.ant-picker-cell { padding: 0; border: 1px solid var(--bravo-border); vertical-align: top; }
.bravo-calendar.ant-picker-calendar td.ant-picker-cell::before { display: none; }
.bravo-cal-cell { display: flex; flex-direction: column; gap: 2px; min-height: 104px; padding: var(--bravo-space-1); text-align: start; }
.bravo-cal-cell:hover { background: var(--bravo-bg-subtle); }
.bravo-cal-cell.is-selected { background: var(--bravo-primary-subtle); }
.bravo-cal-day { align-self: flex-end; min-width: 24px; height: 24px; border-radius: var(--bravo-radius-sm); color: var(--bravo-text); font-size: 13px; line-height: 24px; text-align: center; }
.bravo-cal-cell.is-outside .bravo-cal-day { color: var(--bravo-text-disabled); }
.bravo-cal-cell.is-today .bravo-cal-day { background: var(--bravo-primary); color: #fff; font-weight: 600; }
.bravo-calendar.is-compact .bravo-cal-cell { min-height: 44px; align-items: center; padding: 2px; gap: 0; }
.bravo-calendar.is-compact .bravo-cal-day { align-self: center; }
.bravo-calendar.is-compact.ant-picker-calendar .ant-picker-content th { text-align: center; padding: 0; }
.bravo-cal-count { min-width: 16px; padding-inline: 4px; border-radius: var(--bravo-radius-sm); background: var(--bravo-amber-tile); color: var(--bravo-amber-ink); font-size: 11px; line-height: 14px; font-weight: 600; text-align: center; }

/* Bài viết diễn đàn */
.bravo-narrow { max-width: 960px; }
.bravo-post { padding: var(--bravo-space-3) var(--bravo-space-4); border-top: 1px solid var(--bravo-border); }
.bravo-post:first-child { border-top: 0; }
.bravo-post.is-accepted { box-shadow: inset 3px 0 0 var(--bravo-success); }
.bravo-post.is-hidden { background: var(--bravo-bg-neutral); }

/* Thanh lưu của bảng nhập liệu dài (điểm danh) */
/* Chọn học viên khi giao học: bảng lọc bên trái, danh sách đã chọn bên phải */
.bravo-picker { display: grid; gap: var(--bravo-space-4); }
.bravo-picker > * { min-width: 0; }
.bravo-picker-switch { display: inline-flex; align-items: center; gap: var(--bravo-space-2); cursor: pointer; }
.bravo-picker-chosen { align-self: start; padding: var(--bravo-space-3); border: 1px solid var(--bravo-border); border-radius: var(--bravo-radius); background: var(--bravo-bg-subtle); }
.bravo-picker-chosen ul { max-height: 420px; margin: var(--bravo-space-2) 0 0; padding: 0; overflow-y: auto; list-style: none; }
.bravo-picker-chosen li { display: flex; align-items: center; justify-content: space-between; gap: var(--bravo-space-2); padding-block: 2px; border-top: 1px solid var(--bravo-border); overflow-wrap: anywhere; }
.bravo-picker-chosen p { margin: var(--bravo-space-2) 0 0; }
@media (min-width: 1200px) { .bravo-picker { grid-template-columns: minmax(0, 1fr) 280px; } }
.bravo-save-bar { position: sticky; bottom: 0; z-index: 3; display: flex; flex-wrap: wrap; align-items: center; gap: var(--bravo-space-2) var(--bravo-space-3); padding-block: var(--bravo-space-3); background: var(--bravo-bg-surface); border-top: 1px solid var(--bravo-border); }
/* Đầu trang soạn khóa: trạng thái phiên bản và nút gửi duyệt luôn thấy khi cuộn */
@media (min-width: 992px) {
  .bravo-sticky-head { position: sticky; top: var(--bravo-header-height); z-index: 5; margin-block: calc(-1 * var(--bravo-space-2)); padding-block: var(--bravo-space-2); background: var(--bravo-bg-app); }
}
.bravo-row-link { position: relative; }
.bravo-row-link a.bravo-stretch::after { content: ''; position: absolute; inset: 0; }

/* Trang đăng nhập: nửa teal đậm từ 992px */
.bravo-login { min-height: 100%; display: grid; }
.bravo-login-brand { display: none; background: var(--bravo-brand); color: var(--bravo-on-brand); }
.bravo-login-form { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: var(--bravo-space-6); padding: var(--bravo-space-4); }
@media (min-width: 992px) {
  .bravo-login { grid-template-columns: 42% 58%; }
  .bravo-login-brand { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: var(--bravo-space-6); }
  .bravo-login-logo-sm { display: none; }
}

.bravo-login-logo { display: flex; align-items: center; gap: var(--bravo-space-4); }
.bravo-login-logo > span { display: grid; place-items: center; width: 72px; height: 72px; border-radius: var(--bravo-radius-lg); background: var(--bravo-bg-surface); }
.bravo-login-logo strong { display: block; font-size: 32px; line-height: 40px; font-weight: 700; letter-spacing: 1px; }
.bravo-login-logo small { display: block; color: var(--bravo-on-brand-muted); font-size: 14px; line-height: 20px; }
.bravo-login-art { width: min(440px, 84%); height: auto; }

/* Trạng thái rỗng có hình */
.bravo-empty.ant-empty { margin-block: var(--bravo-space-6); }
.bravo-empty .ant-empty-description { color: var(--bravo-text-secondary); }

/* Bảng thành thẻ trên điện thoại (DataTable) */
.bravo-cards { margin: 0; padding: 0; list-style: none; }
.bravo-cards > li { padding-block: var(--bravo-space-3); border-top: 1px solid var(--bravo-border); }
.bravo-cards > li:first-child { border-top: 0; padding-top: 0; }
.bravo-cards-head { display: flex; gap: var(--bravo-space-2); font-weight: 600; }
.bravo-cards-head > div { min-width: 0; overflow-wrap: anywhere; }
.bravo-cards-head > div:first-child:not(:last-child) { flex: none; color: var(--bravo-text-secondary); }
.bravo-cards-head .bravo-sub { font-weight: 400; }
.bravo-cards dl { margin: var(--bravo-space-2) 0 0; }
.bravo-cards dl > div { display: flex; justify-content: space-between; gap: var(--bravo-space-4); padding-block: 3px; }
.bravo-cards dt { flex: none; max-width: 45%; color: var(--bravo-text-secondary); font-size: 13px; }
.bravo-cards dd { margin: 0; min-width: 0; text-align: right; overflow-wrap: anywhere; }
.bravo-cards-actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: var(--bravo-space-2); margin-top: var(--bravo-space-2); }
.bravo-cards-empty { padding-block: var(--bravo-space-4); text-align: center; color: var(--bravo-text-secondary); }

/* Số trong bảng và KPI thẳng cột */
.ant-table, .ant-statistic-content { font-variant-numeric: tabular-nums; }
.ant-statistic .ant-statistic-content { font-weight: 600; }

/* Thẻ nhô nhẹ khỏi nền; lề tiêu đề bằng lề nội dung để chữ thẳng một hàng dọc */
.bravo-content .ant-card-bordered:not(.ant-card .ant-card) { box-shadow: var(--bravo-shadow-card); }
.ant-card.ant-card-small > .ant-card-head { padding-inline: var(--bravo-space-4); }
/* Tiêu đề thẻ dài thì xuống dòng, không cắt */
.ant-card .ant-card-head-title { white-space: normal; padding-block: var(--bravo-space-2); }

/* Giá trị của khối mô tả là dòng chữ thường (mặc định là flex nên mất khoảng trắng quanh liên kết) */
.ant-descriptions .ant-descriptions-item-container .ant-descriptions-item-content { display: block; min-width: 0; }
/* Phân trang nằm cuối thẻ: lề dưới đã có của thẻ */
.ant-table-wrapper .ant-table-pagination.ant-pagination { margin-bottom: 0; }

/* Hàng trên bảng báo cáo: cách đếm và nút xuất */
.bravo-report-head { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: var(--bravo-space-2) var(--bravo-space-4); margin-bottom: var(--bravo-space-3); }
.bravo-report-head > :first-child { flex: 1; min-width: 240px; }

/* Cơ cấu trạng thái: nhãn, thanh tỷ lệ, số lượt thẳng cột */
.bravo-breakdown { display: grid; grid-template-columns: max-content 1fr max-content; gap: var(--bravo-space-3) var(--bravo-space-4); align-items: center; margin: 0; padding: 0; list-style: none; }
.bravo-breakdown > li { display: contents; }
.bravo-breakdown > li > :last-child { text-align: right; }
@media (max-width: 575px) {
  .bravo-breakdown { grid-template-columns: max-content minmax(0, 1fr) max-content; column-gap: var(--bravo-space-2); }
  .bravo-breakdown > li > :nth-child(2) { width: 100% !important; min-width: 0; }
}
/* Lưới trang tổng quan QLĐT: mọi hàng chung một đường chia 7/5, thẻ cùng hàng cao bằng nhau */
.bravo-board { display: grid; grid-template-columns: minmax(0, 1fr); gap: var(--bravo-space-4); }
.bravo-board > div { min-width: 0; display: flex; }
.bravo-board > div > .ant-card { flex: 1; min-width: 0; }
@media (min-width: 1200px) {
  .bravo-board { grid-template-columns: repeat(12, minmax(0, 1fr)); }
  .bravo-board > .is-main { grid-column: span 7; }
  .bravo-board > .is-side { grid-column: span 5; }
  .bravo-board > .is-full { grid-column: span 12; }
  /* Nội dung dài cuộn bên trong, chiều cao hàng do thẻ bên cạnh quyết định */
  .bravo-fill-card { position: relative; display: flex; flex-direction: column; }
  .bravo-fill-card > .ant-card-body { flex: 1; min-height: 0; display: flex; flex-direction: column; }
  .bravo-fill-card .bravo-fill-scroll { flex: 1 1 0; min-height: 0; overflow-y: auto; scrollbar-width: thin; margin-inline-end: calc(-1 * var(--bravo-space-2)); padding-inline-end: var(--bravo-space-2); }
}
.bravo-fill-foot { padding-top: var(--bravo-space-3); margin-top: auto; border-top: 1px solid var(--bravo-border); }
.bravo-home-calendar { display: grid; gap: var(--bravo-space-4); }
@media (min-width: 768px) {
  .bravo-home-calendar { grid-template-columns: minmax(0, 1fr) minmax(200px, 38%); }
  .bravo-home-agenda { position: relative; border-inline-start: 1px solid var(--bravo-border); }
  .bravo-home-agenda > .bravo-fill-scroll { position: absolute; inset: 0 0 0 var(--bravo-space-4); overflow-y: auto; scrollbar-width: thin; }
}
.bravo-home-calendar .bravo-calendar.is-compact .bravo-cal-cell { min-height: 52px; padding-top: 4px; }
/* Việc cần xử lý: mỗi hàng đợi mở/gập được, mỗi việc có nút hoàn thành */
.bravo-work, .bravo-work-items { margin: 0; padding: 0; list-style: none; }
.bravo-work > li + li { border-top: 1px solid var(--bravo-border); }
.bravo-work-head { display: flex; align-items: center; gap: var(--bravo-space-3); min-height: 44px; }
.bravo-work-head > button { flex: 1; min-width: 0; display: flex; align-items: center; gap: var(--bravo-space-2); padding: var(--bravo-space-2) 0; border: 0; background: none; color: var(--bravo-text); font: inherit; font-weight: 600; text-align: start; cursor: pointer; }
.bravo-work-head > button:hover:not(:disabled) { color: var(--bravo-primary-hover); }
.bravo-work-head > button:focus-visible { outline: 2px solid var(--bravo-primary); outline-offset: -2px; border-radius: var(--bravo-radius-sm); }
.bravo-work-head > button:disabled { color: var(--bravo-text-secondary); font-weight: 400; cursor: default; }
.bravo-work-head > a { flex: none; font-size: 13px; }
.bravo-work-head > strong { flex: none; min-width: 28px; padding-inline: var(--bravo-space-2); border-radius: var(--bravo-radius-sm); background: var(--bravo-bg-neutral); color: var(--bravo-text-secondary); font-size: 13px; line-height: 24px; text-align: center; font-variant-numeric: tabular-nums; }
.bravo-work-head > strong.is-waiting { background: var(--bravo-warning-bg); color: var(--bravo-warning-text); }
.bravo-work-head > strong.is-late { background: var(--bravo-danger-bg); color: var(--bravo-danger-text); }
.bravo-work-caret { flex: none; width: 16px; font-size: 12px; color: var(--bravo-text-secondary); transition: transform var(--bravo-motion-fast); }
[aria-expanded='true'] > .bravo-work-caret { transform: rotate(90deg); }
.bravo-work-ok { flex: none; width: 16px; font-size: 16px; color: var(--bravo-success); }
.bravo-work-items { padding: 0 0 var(--bravo-space-2) var(--bravo-space-6); }
.bravo-work-items > li { display: flex; align-items: center; gap: var(--bravo-space-2) var(--bravo-space-3); padding-block: 6px; }
.bravo-work-items > li > div { flex: 1; min-width: 0; overflow-wrap: anywhere; }
.bravo-work-items > li > .ant-btn { flex: none; }
.bravo-work-items > .is-done a { color: var(--bravo-text-secondary); text-decoration: line-through; }
/* Chỉ số dạng dải: một thẻ chia cột, dùng ở trang tổng quan */
.bravo-kpi-strip { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--bravo-space-4) 0; margin: 0; padding: 0; list-style: none; }
.bravo-kpi-strip > li { display: flex; flex-direction: column; padding-inline: var(--bravo-space-4) var(--bravo-space-2); border-inline-start: 1px solid var(--bravo-border); }
.bravo-kpi-strip > li:nth-child(odd) { padding-inline-start: 0; border-inline-start: 0; }
/* Tên chỉ số dài xuống hai dòng: chừa sẵn chỗ để các con số thẳng hàng */
.bravo-kpi-strip .ant-statistic-title { display: flow-root; min-height: 44px; margin-bottom: 0; }
.bravo-kpi-strip .ant-statistic .ant-statistic-content { font-size: 24px; line-height: 32px; }
@media (min-width: 768px) {
  .bravo-kpi-strip { grid-template-columns: repeat(3, minmax(0, 1fr)); }
  .bravo-kpi-strip > li:nth-child(n) { padding-inline-start: var(--bravo-space-4); border-inline-start: 1px solid var(--bravo-border); }
  .bravo-kpi-strip > li:nth-child(3n + 1) { padding-inline-start: 0; border-inline-start: 0; }
}
@media (min-width: 1200px) {
  .bravo-kpi-strip { grid-template-columns: repeat(6, minmax(0, 1fr)); }
  .bravo-kpi-strip > li:nth-child(n + 2) { padding-inline-start: var(--bravo-space-4); border-inline-start: 1px solid var(--bravo-border); }
}
/* Thanh so số đếm theo nhóm */
.bravo-count-bars { display: grid; grid-template-columns: minmax(96px, max-content) 1fr max-content; gap: var(--bravo-space-3) var(--bravo-space-4); align-items: center; margin: 0; padding: 0; list-style: none; }
.bravo-count-bars > li { display: contents; }
.bravo-count-bars > li > span { height: 12px; border-radius: var(--bravo-radius-sm); background: var(--bravo-bg-neutral); overflow: hidden; }
.bravo-count-bars > li > span > span { display: block; height: 100%; border-radius: var(--bravo-radius-sm); background: var(--bravo-chart-1); }
.bravo-count-bars strong { text-align: right; font-variant-numeric: tabular-nums; }

/* Dòng tổng của bảng báo cáo */
.report-total-row > td { font-weight: 600; background: var(--bravo-bg-subtle); }

@media (prefers-reduced-motion: reduce) {
  *, *::before, *::after { animation-duration: 0.01ms !important; transition-duration: 0.01ms !important; }
}

/* Trang tổng quan: các thẻ số đếm chia đều, tự xuống hàng */
.bravo-stat-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: var(--bravo-space-4); }
/* Tab của các trang cùng mục menu, nằm giữa tiêu đề và thẻ nội dung */
.bravo-route-tabs > .ant-tabs-nav { margin-bottom: var(--bravo-space-4); }
```

### 14.2 `frontend/src/theme/theme.ts`

```ts
import type { ThemeConfig } from 'antd'

const font = "'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', Arial, 'Noto Sans', sans-serif"

// Ô nhập và ô chọn cần viền ≥ 3:1 (WCAG 1.4.11); nút, nhãn dùng viền nhạt chung
const control = { colorBorder: '#8592a3' }

/** Cấu hình Ant Design của BRAVO LMS. Giá trị phải khớp src/theme/tokens.css (design.md mục 14). */
export const bravoTheme: ThemeConfig = {
  token: {
    colorPrimary: '#00796b',
    colorPrimaryHover: '#00695c',
    colorPrimaryActive: '#005b50',
    colorPrimaryBg: '#e0f2ef',
    colorPrimaryBgHover: '#cde9e4',
    colorLink: '#00796b',
    colorLinkHover: '#00695c',
    colorLinkActive: '#005b50',

    // Nền/viền/chữ trạng thái khai báo thẳng: màu Ant Design tự sinh từ các mã này bị xỉn
    colorSuccess: '#16835d', colorSuccessBg: '#e7f4ee', colorSuccessBorder: '#a9d8c3', colorSuccessText: '#12704f',
    colorWarning: '#b7791f', colorWarningBg: '#fdf4e3', colorWarningBorder: '#ecd09a', colorWarningText: '#8a5a12',
    colorError: '#c53d3d', colorErrorBg: '#fcebeb', colorErrorBorder: '#efb8b8', colorErrorText: '#a93232',
    colorErrorHover: '#a93232', colorErrorActive: '#8e2929',
    colorInfo: '#2563a6', colorInfoBg: '#e8f0f9', colorInfoBorder: '#b0cbe8', colorInfoText: '#1f5590',

    // Không đặt colorTextBase: Ant Design pha nó vào mọi màu nền nhạt
    colorText: '#182230',
    colorTextSecondary: '#566479',
    colorTextDescription: '#566479',
    colorTextPlaceholder: '#64748b',
    colorTextDisabled: '#94a3b8',
    colorBgLayout: '#e6f0ef',
    colorBorder: '#cbd3dd',
    colorBorderSecondary: '#e0e4e9',
    colorSplit: '#e0e4e9',

    fontFamily: font,
    fontSize: 14,
    controlHeight: 36,
    controlHeightSM: 28,
    controlHeightLG: 40,
    borderRadius: 6,
    borderRadiusSM: 4,
    borderRadiusLG: 10,
    boxShadow: '0 8px 24px rgb(18 33 59 / 16%)',
    boxShadowSecondary: '0 4px 12px rgb(18 33 59 / 12%)',
    colorBgSpotlight: '#12213b',
    motionDurationFast: '0.12s',
    motionDurationMid: '0.16s',
    motionDurationSlow: '0.18s',
  },
  components: {
    Input: control, InputNumber: control, Select: control, DatePicker: control, Checkbox: control, Radio: control, Upload: control,
    Layout: { headerBg: '#ffffff', headerColor: '#182230', headerHeight: 56, headerPadding: '0 24px', bodyBg: '#e6f0ef', lightSiderBg: '#0b5c53' },
    // Chỉ menu trái dùng Menu: nền teal đậm
    Menu: {
      itemHeight: 36, itemMarginBlock: 2, itemBorderRadius: 6, iconSize: 16, groupTitleFontSize: 12,
      itemBg: 'transparent', itemColor: '#e0f2ef', itemHoverBg: '#0f6b61', itemHoverColor: '#ffffff', itemActiveBg: '#0f6b61',
      itemSelectedBg: '#063f39', itemSelectedColor: '#ffffff', groupTitleColor: '#a9d6cf',
    },
    Button: { fontWeight: 500, primaryShadow: 'none', defaultShadow: 'none', dangerShadow: 'none', contentFontSizeLG: 14 },
    Card: { headerFontSize: 16, headerFontSizeSM: 15, headerHeight: 48, headerHeightSM: 40, bodyPadding: 20, bodyPaddingSM: 16 },
    Table: {
      headerBg: '#f3f8f7', headerColor: '#182230', headerSplitColor: 'transparent', borderColor: '#e0e4e9', rowHoverBg: '#f3f8f7',
      rowSelectedBg: '#e0f2ef', rowSelectedHoverBg: '#cde9e4', cellFontSizeSM: 13, headerBorderRadius: 0,
    },
    Tabs: { itemColor: '#566479', itemSelectedColor: '#005b50', itemHoverColor: '#00695c', inkBarColor: '#00796b', horizontalItemGutter: 24 },
    Statistic: { titleFontSize: 13, contentFontSize: 28 },
    Form: { labelFontSize: 13, itemMarginBottom: 20, verticalLabelPadding: '0 0 4px' },
    Tag: { defaultBg: '#eef1f5', defaultColor: '#475569' },
    Progress: { defaultColor: '#00796b', remainingColor: '#e0e4e9' },
    Segmented: { trackBg: '#eef1f5', itemSelectedColor: '#005b50' },
    Modal: { titleFontSize: 18 },
    Dropdown: { paddingBlock: 7 },
    Breadcrumb: { fontSize: 13, itemColor: '#566479', linkColor: '#566479', linkHoverColor: '#00695c', lastItemColor: '#182230', separatorColor: '#566479' },
    Descriptions: { itemPaddingBottom: 12, labelColor: '#566479' },
  },
}

// Ô lọc và ô tìm nhanh: viền nhạt hơn ô nhập của biểu mẫu vì đã có chữ gợi ý và biểu tượng; rê chuột, focus vẫn đổi sang teal
const soft = { colorBorder: '#cbd3dd' }
export const filterTheme: ThemeConfig = { components: { Input: soft, InputNumber: soft, Select: soft, DatePicker: soft } }
```

### 14.3 Nối vào ứng dụng

```tsx
// src/main.tsx — thay cho import './index.css' và theme={{ token: … }}
import './theme/tokens.css'
import { bravoTheme } from './theme/theme'

<ConfigProvider locale={viVN} theme={bravoTheme}>
```

### 14.4 Lưu ý khi sửa

- **Không đặt `colorTextBase`.** Với giá trị `#182230`, Ant Design pha nó vào nền nhạt tự sinh: nền teal nhạt thành `#a5b8b2`, xỉn và sai hẳn.
- Nền và viền của success, warning, error, info phải khai báo thẳng. Nếu để tự sinh, nền success thành `#b6c2bc`.
- Trong thành phần React, dùng `theme.useToken()` hoặc `var(--bravo-…)`; không nhập mã màu.
- Màu đặt sẵn của `Tag` (`blue`, `cyan`…) không đi theo cấu hình này, nên phải bỏ ở từng chỗ dùng.

Đã kiểm trên ứng dụng thật ở 1366 × 768, 1920 × 1080 và 360 × 800: không trang nào tràn ngang, mỗi trang đúng một `h1`.

---

## 15. Hướng dẫn áp dụng

### 15.1 Nguyên tắc

- Không đổi nghiệp vụ, API, quyền, đường dẫn. Không bỏ chức năng vì lý do thẩm mỹ.
- Không thêm thư viện giao diện, font hay biểu tượng.
- Sửa thành phần dùng chung trước, trang sau. Không tạo bản riêng cho từng trang.
- Thứ tự chọn cách làm: token, cấu hình `components` trong `theme.ts`, prop của Ant Design, `style` dùng token, cuối cùng mới là CSS riêng. Không ghi đè lớp `.ant-*` trong trang.

### 15.2 Thành phần dùng chung

| Tệp | Việc |
|---|---|
| `components/PageHeader.tsx` | Breadcrumb, `h1`, trạng thái, nút (8.3, 8.4) |
| `components/FilterBar.tsx` | Hàng lọc, "Lọc thêm", "Xóa bộ lọc", chỗ cho nút xuất (8.13) |
| `components/HeaderActions.tsx` | Nút của trang chi tiết: 1 nút chính, 2 nút phụ, còn lại vào "Thao tác khác" (8.4) |
| `components/DueDate.tsx` | Hạn và chữ "quá hạn n ngày" (8.15) |
| `lib/listFilter.ts` | Bộ lọc, phân trang lưu trên URL (8.12, 8.13) |
| `pages/learning/scheduleEvents.tsx` | Lưới tháng, danh sách sự kiện, ngăn kéo chi tiết (8.18) |
| `components/ProgressCell.tsx` | Thanh tiến độ + `66,7%` đúng định dạng, thay các `Progress` viết rời |
| `components/KpiCard.tsx` | Tách từ `ReportsPage` để trang chủ dùng lại (8.16) |
| `components/TaskList.tsx` | Khối việc cần làm ở trang chủ (10.2) |

### 15.3 Trình tự

| Bước | Nội dung | Xong khi |
|---|---|---|
| 1 | `theme/`, `main.tsx`, khung `AppLayout` (navy, menu dính), đăng nhập | Không còn màu đỏ `#c8102e`; E2E đạt |
| 2 | `StatusTag` + `labels.ts` theo bảng 8.15; bỏ nhãn cho hình thức, vai trò, giảng viên | Không còn màu `Tag` đặt sẵn |
| 3 | `charts.tsx` sang màu mục 9; `ProgressCell` | Biểu đồ và phần trăm một kiểu |
| 4 | `PageHeader`, `FilterBar` cho các trang danh sách và chi tiết | Mỗi trang đúng 1 `h1` |
| 5 | Trang chủ theo vai trò | Đủ khối ở 10.2, không thêm API |
| 6 | Khóa đào tạo của tôi, Khám phá, trang học, lịch, diễn đàn | Đạt danh sách mục 16 |

Mỗi bước nên là một commit riêng, build và E2E đạt rồi mới sang bước sau.

### 15.4 Giữ cho E2E không hỏng

Bộ `frontend/e2e` tìm phần tử theo tên và vai trò. Khi đổi giao diện phải giữ, hoặc sửa kịch bản trong **cùng commit**:

- Nhãn ô nhập, chữ trên nút, tiêu đề hộp thoại, câu thông báo thành công.
- Menu trái nằm trong vùng `complementary`, mục có vai trò `menuitem`; nút "Thu gọn menu".
- Xác nhận bằng `modal.confirm`, thông báo bằng `message` của Ant Design.
- Những thay đổi trong tài liệu này có thể làm trượt kịch bản: nút đóng "Hủy" thành "Đóng", "Khóa đào tạo của tôi" từ thẻ sang bảng, chữ trạng thái ở 8.15.

### 15.5 Tìm chỗ còn sót

Chạy trong `frontend`. Kết quả ngoài `src/theme` là chỗ cần sửa; lệnh thứ hai có thể bắt nhầm vài chữ không phải màu.

```powershell
Get-ChildItem src -Recurse -Include *.tsx,*.css | Select-String -Pattern "#[0-9a-fA-F]{3,8}\b|rgba?\("
```

```powershell
Get-ChildItem src -Recurse -Include *.tsx,*.ts | Select-String -Pattern "['`"](blue|purple|cyan|gold|geekblue|magenta|orange|green|red)['`"]"
```

### 15.6 Mẫu trang danh sách

```tsx
<>
  <PageHeader title="Lớp Blended" actions={<Button type="primary" icon={<PlusOutlined />}>Mở lớp</Button>} />
  <Card>
    <FilterBar active={hasFilter} onClear={clear}>
      <Input.Search aria-label="Tìm lớp" placeholder="Mã hoặc tên lớp" allowClear style={{ width: 260 }} onSearch={search} />
      <Select aria-label="Trạng thái" placeholder="Trạng thái" allowClear style={{ width: 180 }} options={statusOptions} />
    </FilterBar>
    <Table size="middle" rowKey="classId" columns={columns} dataSource={data?.items} loading={isFetching}
      locale={{ emptyText: hasFilter ? 'Không có lớp phù hợp bộ lọc.' : 'Chưa có lớp nào.' }}
      pagination={{ current: page, pageSize: 20, total: data?.total, showTotal: (t) => `${t} lớp` }} />
  </Card>
</>
```

`PageHeader` và `FilterBar` là thành phần ở 15.2, **chưa có trong mã**.

---

## 16. Danh sách kiểm chất lượng

Dùng cho mỗi trang mới hoặc trang vừa sửa.

**Hình thức**
- [ ] Không có mã màu viết thẳng; không có màu `Tag` đặt sẵn
- [ ] Khoảng cách thuộc 4, 8, 12, 16, 20, 24, 32, 40, 48
- [ ] Cỡ chữ thuộc bảng mục 4; không nhỏ hơn 12
- [ ] Một nút chính mỗi vùng; không thẻ lồng thẻ; thẻ chỉ dùng bóng `--bravo-shadow-card`
- [ ] Logo nằm trên nền trắng hoặc nền rất nhạt

**Nội dung**
- [ ] Một `h1`, trùng tên mục menu; trang con có breadcrumb
- [ ] Trạng thái đúng chữ và màu bảng 8.15
- [ ] Ngày, giờ, số, phần trăm, mã – tên đúng mục 12
- [ ] Không có số liệu giả; tỷ lệ có mẫu số

**Bảng**
- [ ] Số căn phải; ô trống là `—`; mỗi dòng tối đa 2 nhãn
- [ ] Có tìm, lọc, phân trang, tổng số kèm đơn vị
- [ ] Sửa xong một dòng vẫn giữ bộ lọc và trang

**Trạng thái**
- [ ] Đã xem: đang tải, rỗng, lọc không ra, lỗi tải, lỗi nhập, không đủ quyền
- [ ] Nút gửi không bấm được hai lần; thao tác hủy có xác nhận nêu hậu quả
- [ ] Nút bị khóa có nói lý do

**Tiếp cận**
- [ ] Làm hết việc chính chỉ bằng bàn phím, luôn thấy vòng focus
- [ ] Nút biểu tượng có `aria-label`; nhãn gắn đúng ô
- [ ] Chữ ≥ 4,5:1; ô nhập và biểu tượng ≥ 3:1
- [ ] Phóng to 200% vẫn dùng được

**Cỡ màn hình**
- [ ] 1366 × 768 và 1920 × 1080: bảng không cuộn ngang ngoài ý muốn
- [ ] Trang của nhân viên: 360 × 800, không tràn, không che nút

**Kỹ thuật**
- [ ] `npx tsc -b`, `npx eslint .`, `npm run build` đạt; console không có lỗi
- [ ] `npm run e2e` đạt; kịch bản đã sửa nếu đổi chữ hoặc cấu trúc
- [ ] Nếu đổi token: đã sửa cả `tokens.css`, `theme.ts` và mục 3, 14 của tài liệu này
