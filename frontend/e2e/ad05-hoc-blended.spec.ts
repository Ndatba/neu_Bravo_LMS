import { BAI_TAP, BUOI_HOC, ngayVN } from './support/api'
import { pdf } from './support/tep'
import { expect, hopThoai, menu, test, thongBao, xacNhan } from './support/test'

// AD05: buổi học trên lớp → GV điểm danh → học viên nộp bài → GV chấm → QLĐT kết thúc lớp và chốt kết quả.
test('AD05 – học Blended, điểm danh, chấm bài và chốt kết quả', async ({ duLieu, dangNhap }) => {
  const gv = await duLieu.taiKhoan('INS', 'GV Lớp')
  const an = await duLieu.taiKhoan('EMP', 'NV An')
  const binh = await duLieu.taiKhoan('EMP', 'NV Bình')
  const khoa = await duLieu.khoaXuatBan('BLENDED', 'Cấu hình kho', gv, [BUOI_HOC('Buổi thực hành'), BAI_TAP('Bài tập cấu hình')])
  // Điểm danh chỉ mở từ 30 phút trước giờ học → buổi kéo dài cả ngày hôm nay để chạy được ở mọi giờ
  const lop = await duLieu.lop(khoa, gv, 'Buổi thực hành', { ngay: ngayVN(), tu: '00:00', den: '23:45' })
  await duLieu.giao({ classId: lop.classId }, [an, binh])

  const teacher = await dangNhap(gv)
  await test.step('GV điểm danh: An có mặt, Bình vắng có phép phải kèm lý do', async () => {
    await menu(teacher, 'Lớp đào tạo phụ trách')
    await teacher.getByText(lop.code, { exact: true }).click()
    await teacher.getByRole('tab', { name: 'Điểm danh' }).click()
    const dong = (name: string) => teacher.getByRole('row').filter({ hasText: name })
    await dong(an.fullName).getByText('Có mặt', { exact: true }).click()
    await dong(binh.fullName).getByText('Vắng có phép', { exact: true }).click()
    await expect(teacher.getByText('Nhập lý do cho 1 người vắng có phép để lưu.')).toBeVisible()
    await expect(teacher.getByRole('button', { name: 'Lưu điểm danh (2)' })).toBeDisabled()
    await teacher.getByLabel(`Lý do, ghi chú cho ${binh.fullName}`).fill('Nghỉ ốm')
    await teacher.getByRole('button', { name: 'Lưu điểm danh (2)' }).click()
    await thongBao(teacher, 'Đã lưu điểm danh')
    await expect(teacher.getByText('Tham dự: 1/2')).toBeVisible()
  })

  const learner = await dangNhap(an)
  await test.step('Học viên thấy điểm danh và nộp bài tập', async () => {
    await menu(learner, 'Khóa đào tạo của tôi')
    await learner.getByRole('button', { name: /Bắt đầu học|Học tiếp/ }).click()
    await expect(learner.getByText('1/2 hoạt động bắt buộc đã hoàn thành')).toBeVisible()
    await learner.getByRole('listitem').filter({ hasText: 'Bài tập cấu hình' }).first().click()
    await learner.locator('input[type=file]').setInputFiles(pdf('bai-lam.pdf'))
    await thongBao(learner, 'Đã nộp bài')
    await expect(learner.getByText('bai-lam.pdf')).toBeVisible()
    await learner.getByRole('tab', { name: 'Lịch học' }).click()
    await expect(learner.getByRole('tabpanel').getByText('Có mặt')).toBeVisible()
    await learner.getByRole('tab', { name: 'Đánh giá' }).click()
    await expect(learner.getByRole('row').filter({ hasText: 'Bài tập cấu hình' })).toContainText('Chờ chấm')
    await learner.getByRole('tab', { name: 'Nội dung học' }).click()
  })

  const qldt = await dangNhap('qldt')
  await test.step('Còn bài chờ chấm thì chưa chốt được kết quả', async () => {
    await qldt.goto(`/classes/${lop.classId}`)
    await qldt.getByRole('tab', { name: 'Theo dõi và kết quả' }).click()
    await expect(qldt.getByText('Chưa chốt được kết quả')).toBeVisible()
    await expect(qldt.getByRole('button', { name: 'Chốt kết quả' })).toBeDisabled()
  })

  await test.step('GV chấm bài', async () => {
    await menu(teacher, 'Chấm bài')
    await teacher.getByRole('row').filter({ hasText: an.fullName }).getByRole('button', { name: 'Chấm' }).click()
    const form = hopThoai(teacher, `Chấm bài của ${an.fullName}`)
    await form.getByLabel('Điểm (0–100)').fill('85')
    await form.getByLabel('Nhận xét').fill('Cấu hình đúng, cần ghi chú rõ hơn.')
    await form.getByRole('button', { name: 'Lưu điểm' }).click()
    await thongBao(teacher, 'Đã lưu điểm')
  })

  await test.step('QLĐT kết thúc lớp và chốt: An hoàn thành, Bình không đạt', async () => {
    await qldt.reload()
    await qldt.getByRole('button', { name: 'Kết thúc lớp' }).click()
    await xacNhan(qldt, `Kết thúc lớp ${lop.code}?`, 'Kết thúc lớp')
    await thongBao(qldt, 'Đã kết thúc lớp')
    await qldt.getByRole('tab', { name: 'Theo dõi và kết quả' }).click()
    await qldt.getByRole('button', { name: 'Chốt kết quả' }).click()
    await expect(qldt.locator('.ant-modal-confirm').getByText(binh.fullName)).toBeVisible()
    await xacNhan(qldt, `Chốt kết quả lớp ${lop.code}?`, 'Chốt kết quả')
    await thongBao(qldt, 'Đã chốt: 1 đạt, 1 không đạt')
    await expect(qldt.getByText(/^Đã chốt kết quả bởi/)).toBeVisible()
  })

  await test.step('Học viên thấy điểm, nhận xét và kết quả', async () => {
    await learner.reload()
    await expect(learner.getByText('Bạn đã hoàn thành khóa đào tạo.')).toBeVisible()
    await expect(learner.getByText('85 điểm')).toBeVisible()
    await expect(learner.getByText(/Cấu hình đúng, cần ghi chú rõ hơn/)).toBeVisible()
    const other = await dangNhap(binh)
    await menu(other, 'Khóa đào tạo của tôi')
    await other.getByText('Đã kết thúc', { exact: true }).click()
    await expect(other.getByRole('main').getByRole('listitem').filter({ hasText: khoa.code })).toContainText('Đã chốt, chưa đạt')
  })
})
