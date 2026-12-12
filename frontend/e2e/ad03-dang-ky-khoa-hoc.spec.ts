import type { Page } from '@playwright/test'
import { BUOI_HOC, ngayVN, TAI_LIEU, type Khoa } from './support/api'
import { chon, expect, hopThoai, menu, test, thongBao, xacNhan } from './support/test'

// AD03: QLĐT mở đăng ký → nhân viên khám phá, đăng ký khóa Self-paced và chọn lớp Blended; lớp hết chỗ thì không đăng ký được.
test('AD03 – mở đăng ký và tự đăng ký khóa đào tạo', async ({ duLieu, dangNhap }) => {
  const gv = await duLieu.taiKhoan('INS', 'GV Lớp')
  const an = await duLieu.taiKhoan('EMP', 'NV An')
  const binh = await duLieu.taiKhoan('EMP', 'NV Bình')
  const selfPaced = await duLieu.khoaXuatBan('SELF_PACED', 'An toàn thông tin', gv, [TAI_LIEU('Đọc quy định')])
  const blended = await duLieu.khoaXuatBan('BLENDED', 'Kỹ năng tư vấn', gv, [TAI_LIEU('Đọc trước'), BUOI_HOC('Buổi đóng vai')])
  const lop = await duLieu.lop(blended, gv, 'Buổi đóng vai', { ngay: ngayVN(10), tu: '14:00', den: '17:00', capacity: 1 })

  const moKhoa = async (page: Page, khoa: Khoa) => {
    await menu(page, 'Khám phá khóa đào tạo')
    await page.getByPlaceholder('Tìm theo mã, tên, mô tả').fill(khoa.code)
    await page.getByPlaceholder('Tìm theo mã, tên, mô tả').press('Enter')
    await page.getByRole('heading', { name: khoa.name }).click()
    await expect(page.getByText('Nội dung khóa đào tạo')).toBeVisible()
  }

  const learner = await dangNhap(an)
  await test.step('Khóa chưa mở đăng ký thì không có nút Đăng ký', async () => {
    await moKhoa(learner, selfPaced)
    await expect(learner.getByText('Khóa chưa mở đăng ký cho bạn.')).toBeVisible()
    await expect(learner.getByRole('button', { name: 'Đăng ký' })).toHaveCount(0)
  })

  await test.step('QLĐT mở đăng ký khóa và lớp cho toàn công ty', async () => {
    const qldt = await dangNhap('qldt')
    await menu(qldt, 'Triển khai đào tạo')
    const mo = async (chonNoiDung: (form: ReturnType<typeof hopThoai>) => Promise<void>) => {
      await qldt.getByRole('button', { name: 'Mở đăng ký' }).click()
      const form = hopThoai(qldt, 'Mở tự đăng ký')
      await chonNoiDung(form)
      await form.getByRole('button', { name: 'Mở đăng ký' }).click()
      await expect(form).toBeHidden()
    }
    await mo((form) => chon(form.getByLabel('Khóa đào tạo'), selfPaced.code, true))
    await expect(qldt.getByText(selfPaced.name)).toBeVisible()
    await mo(async (form) => {
      await form.getByRole('radio', { name: 'Lớp học' }).check()
      await chon(form.getByRole('combobox', { name: 'Lớp' }), lop.code, true)
    })
    await expect(qldt.getByText(lop.code)).toBeVisible()
  })

  await test.step('Nhân viên đăng ký khóa Self-paced và vào học ngay', async () => {
    await learner.reload()
    await learner.getByRole('button', { name: 'Đăng ký' }).click()
    await xacNhan(learner, 'Xác nhận đăng ký', 'Đăng ký')
    await thongBao(learner, `Đã đăng ký ${selfPaced.code}`)
    await expect(learner).toHaveURL(/\/learn\/\d+/)
    await moKhoa(learner, selfPaced)
    await expect(learner.getByText('Bạn đang học khóa này')).toBeVisible()
  })

  await test.step('Nhân viên chọn lớp Blended để đăng ký', async () => {
    await moKhoa(learner, blended)
    await expect(learner.getByRole('button', { name: 'Chọn lớp để đăng ký' })).toBeDisabled()
    await expect(learner.getByText('Còn 1/1 chỗ')).toBeVisible()
    await learner.getByRole('radio', { name: new RegExp(lop.code) }).check()
    await learner.getByRole('button', { name: 'Đăng ký' }).click()
    await xacNhan(learner, 'Xác nhận đăng ký', 'Đăng ký')
    await thongBao(learner, `Đã đăng ký ${blended.code}, lớp ${lop.code}`)
  })

  await test.step('Lớp hết chỗ: người sau không chọn được', async () => {
    const other = await dangNhap(binh)
    await moKhoa(other, blended)
    await expect(other.getByText('Hết chỗ')).toBeVisible()
    await expect(other.getByRole('radio', { name: new RegExp(lop.code) })).toBeDisabled()
  })

  await test.step('Khóa của tôi ghi nguồn "Tự đăng ký"', async () => {
    await menu(learner, 'Khóa đào tạo của tôi')
    await expect(learner.getByText(selfPaced.name)).toBeVisible()
    await expect(learner.getByText(blended.name)).toBeVisible()
    await expect(learner.getByText('Tự đăng ký', { exact: true })).toHaveCount(2)
  })
})
