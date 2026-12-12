import { uid } from './support/api'
import { pdf } from './support/tep'
import { chon, cuoi, expect, hopThoai, menu, test, thongBao, xacNhan } from './support/test'

// AD01: QLĐT tạo khóa, phân công GV → GV soạn, gửi duyệt → QLĐT trả về → GV sửa, gửi lại → QLĐT xuất bản.
test('AD01 – xây dựng, kiểm duyệt và xuất bản khóa đào tạo', async ({ duLieu, dangNhap }) => {
  const gv = await duLieu.taiKhoan('INS', 'GV Soạn')
  const code = `AD01-${uid()}`
  const name = `Quy trình nhập kho ${code}`
  const qldt = await dangNhap('qldt')
  const teacher = await dangNhap(gv)

  await test.step('QLĐT tạo khóa và phân công giảng viên', async () => {
    await menu(qldt, 'Khóa đào tạo')
    await qldt.getByRole('button', { name: 'Tạo khóa đào tạo' }).click()
    const form = hopThoai(qldt, 'Tạo khóa đào tạo')
    await form.getByLabel('Mã khóa').fill(code)
    await form.getByLabel('Tên khóa đào tạo').fill(name)
    await chon(form.getByLabel('Danh mục'), 'Nghiệp vụ ERP')
    await form.getByRole('button', { name: 'Tạo khóa đào tạo' }).click()
    await thongBao(qldt, `Đã tạo khóa ${code}`)

    await qldt.getByRole('button', { name: 'Phân công' }).click()
    const assign = hopThoai(qldt, 'Phân công giảng viên nội dung')
    await chon(assign.getByRole('combobox'), gv.username, true)
    await assign.getByRole('radio', { name: gv.fullName }).check()
    await assign.getByRole('button', { name: 'Lưu' }).click()
    await thongBao(qldt, 'Đã cập nhật phân công')
  })

  await test.step('GV soạn chương, tài liệu và bài kiểm tra', async () => {
    await menu(teacher, 'Khóa đào tạo phụ trách')
    await teacher.getByText(name).click()
    await teacher.getByRole('button', { name: 'Soạn nội dung v1' }).click()
    await teacher.getByRole('button', { name: 'Thêm chương' }).click()
    const chapter = hopThoai(teacher, 'Thêm chương')
    await chapter.getByLabel('Tên chương').fill('Tổng quan')
    await chapter.getByRole('button', { name: 'Lưu' }).click()
    await expect(teacher.getByText('Chương 1. Tổng quan')).toBeVisible()

    await teacher.getByRole('button', { name: cuoi('Hoạt động') }).click()
    await teacher.getByRole('menuitem', { name: cuoi('Tài liệu') }).click()
    await teacher.locator('input[type=file]').setInputFiles(pdf('quy-trinh-nhap-kho.pdf'))
    await expect(teacher.getByText('Đã tải: quy-trinh-nhap-kho.pdf')).toBeVisible()
    await teacher.getByLabel('Tiêu đề').fill('Đọc quy trình nhập kho')
    await teacher.getByLabel('Yêu cầu người học xác nhận đã đọc').check()
    await teacher.getByRole('button', { name: 'Thêm hoạt động' }).click()
    await thongBao(teacher, 'Đã thêm hoạt động')

    await teacher.getByRole('button', { name: cuoi('Hoạt động') }).click()
    await teacher.getByRole('menuitem', { name: 'Bài kiểm tra (quiz)' }).click()
    await teacher.getByLabel('Tiêu đề').fill('Kiểm tra cuối khóa')
    await teacher.getByLabel('Điểm đạt (0–100)').fill('80')
    await teacher.getByRole('button', { name: 'Thêm hoạt động' }).click()
    await expect(teacher.getByRole('button', { name: 'Thêm câu hỏi' })).toBeVisible()
  })

  await test.step('Thiếu thời lượng và câu hỏi thì không gửi duyệt được', async () => {
    await teacher.getByRole('button', { name: 'Gửi duyệt' }).click()
    await xacNhan(teacher, 'Gửi phiên bản này để kiểm duyệt?', 'Gửi duyệt')
    await expect(teacher.getByText('Chưa đủ điều kiện gửi duyệt – 2 lỗi cần sửa')).toBeVisible()
  })

  await test.step('GV khai báo thời lượng, thêm câu hỏi rồi gửi duyệt', async () => {
    await teacher.getByLabel('Thời lượng (giờ)').fill('2')
    await teacher.getByRole('button', { name: 'Lưu' }).first().click()
    await thongBao(teacher, 'Đã lưu thông tin phiên bản')
    await teacher.getByRole('button', { name: 'Thêm câu hỏi' }).click()
    const q = hopThoai(teacher, 'Thêm câu hỏi')
    await q.getByLabel('Nội dung câu hỏi').fill('Ai lập phiếu nhập kho?')
    await q.getByPlaceholder('Phương án A').fill('Bảo vệ')
    await q.getByPlaceholder('Phương án B').fill('Thủ kho')
    await q.getByRole('radio', { name: 'Đáp án 2 đúng' }).check()
    await q.getByRole('button', { name: 'Lưu' }).click()
    await expect(teacher.getByText('Ai lập phiếu nhập kho?')).toBeVisible()
    await teacher.getByRole('button', { name: 'Gửi duyệt' }).click()
    await xacNhan(teacher, 'Gửi phiên bản này để kiểm duyệt?', 'Gửi duyệt')
    await thongBao(teacher, 'Đã gửi duyệt')
    await expect(teacher.getByText('Đang chờ Quản lý đào tạo duyệt')).toBeVisible()
    await expect(teacher.getByRole('button', { name: 'Thêm chương' })).toHaveCount(0)
  })

  await test.step('QLĐT yêu cầu chỉnh sửa, bắt buộc ghi nội dung', async () => {
    await menu(qldt, 'Kiểm duyệt nội dung')
    await qldt.getByText(`${code} – ${name}`).click()
    await qldt.getByRole('button', { name: 'Yêu cầu chỉnh sửa' }).click()
    const back = hopThoai(qldt, 'Yêu cầu giảng viên chỉnh sửa')
    await back.getByRole('button', { name: 'Trả về' }).click()
    await expect(back.getByText('Nhập nội dung cần chỉnh sửa')).toBeVisible()
    await back.getByRole('textbox').fill('Đổi tên chương cho rõ nghĩa.')
    await back.getByRole('button', { name: 'Trả về' }).click()
    await thongBao(qldt, 'Đã trả về giảng viên')
  })

  await test.step('GV thấy phản hồi, sửa và gửi lại', async () => {
    await teacher.reload()
    await expect(teacher.getByText('Đổi tên chương cho rõ nghĩa.')).toBeVisible()
    await teacher.getByRole('button', { name: 'Đổi tên Tổng quan' }).click()
    const rename = hopThoai(teacher, 'Đổi tên chương')
    await rename.getByLabel('Tên chương').fill('Tổng quan nghiệp vụ kho')
    await rename.getByRole('button', { name: 'Lưu' }).click()
    await expect(teacher.getByText('Chương 1. Tổng quan nghiệp vụ kho')).toBeVisible()
    await teacher.getByRole('button', { name: 'Gửi duyệt' }).click()
    await xacNhan(teacher, 'Gửi phiên bản này để kiểm duyệt?', 'Gửi duyệt')
    await thongBao(teacher, 'Đã gửi duyệt')
  })

  await test.step('QLĐT xuất bản, phiên bản không sửa được nữa', async () => {
    await menu(qldt, 'Kiểm duyệt nội dung')
    await qldt.getByText(`${code} – ${name}`).click()
    await expect(qldt.getByText('Chương 1. Tổng quan nghiệp vụ kho')).toBeVisible()
    await qldt.getByRole('button', { name: 'Xuất bản' }).click()
    await hopThoai(qldt, 'Xác nhận xuất bản').getByRole('button', { name: 'Xuất bản' }).click()
    await thongBao(qldt, 'Đã xuất bản phiên bản')
    await expect(qldt.getByText('Đã xuất bản', { exact: true })).toBeVisible()
    await teacher.reload()
    await expect(teacher.getByText('Đã xuất bản', { exact: true })).toBeVisible()
    await expect(teacher.getByRole('button', { name: 'Thêm chương' })).toHaveCount(0)
  })

  await test.step('QLĐT tự tạo bản 2 và đăng ngay, không qua gửi duyệt', async () => {
    await menu(qldt, 'Khóa đào tạo')
    await qldt.getByLabel('Tìm khóa đào tạo').fill(code)
    await qldt.getByLabel('Tìm khóa đào tạo').press('Enter')
    await qldt.getByRole('link', { name: code }).first().click()
    await qldt.getByRole('button', { name: 'Tạo phiên bản mới' }).click()
    await qldt.getByRole('dialog').getByRole('button', { name: /^Tạo/ }).click()
    await expect(qldt.getByRole('button', { name: 'Gửi duyệt' })).toBeVisible()
    await qldt.getByRole('button', { name: 'Đăng ngay' }).click()
    await xacNhan(qldt, 'Đăng ngay phiên bản này?', 'Đăng ngay')
    await thongBao(qldt, 'Đã xuất bản phiên bản')
    await expect(qldt.getByText('Đã xuất bản', { exact: true })).toBeVisible()
  })
})
