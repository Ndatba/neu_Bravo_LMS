import { BUOI_HOC, ngayVN, TAI_LIEU, uid } from './support/api'
import { chon, expect, hopThoai, menu, nhapNgay, test, thongBao } from './support/test'

const ddmmyyyy = (iso: string) => iso.split('-').reverse().join('/')

// AD02: QLĐT mở lớp từ khóa Blended, phân công GV, lập lịch → giao lớp và khóa Self-paced cho nhân viên.
test('AD02 – mở lớp, lập lịch và giao học', async ({ duLieu, dangNhap }) => {
  const gv = await duLieu.taiKhoan('INS', 'GV Lớp')
  const an = await duLieu.taiKhoan('EMP', 'NV An')
  const binh = await duLieu.taiKhoan('EMP', 'NV Bình')
  const blended = await duLieu.khoaXuatBan('BLENDED', 'Triển khai', gv, [TAI_LIEU('Đọc trước'), BUOI_HOC('Buổi thực hành')])
  const selfPaced = await duLieu.khoaXuatBan('SELF_PACED', 'Nội quy', gv, [TAI_LIEU('Đọc nội quy')])
  const classCode = `AD02-${uid()}`
  const start = ngayVN(7)
  const qldt = await dangNhap('qldt')

  await test.step('Tạo lớp', async () => {
    await menu(qldt, 'Lớp đào tạo')
    await qldt.getByRole('button', { name: 'Tạo lớp' }).click()
    const form = hopThoai(qldt, 'Tạo lớp')
    await chon(form.getByLabel('Khóa đào tạo'), blended.code, true)
    await form.getByLabel('Mã lớp').fill(classCode)
    await nhapNgay(form.getByPlaceholder('Ngày bắt đầu'), ddmmyyyy(start))
    await nhapNgay(form.getByPlaceholder('Ngày kết thúc'), ddmmyyyy(ngayVN(14)))
    await form.getByLabel('Sức chứa').fill('10')
    await form.getByRole('button', { name: 'Tạo lớp' }).click()
    await expect(qldt).toHaveURL(/\/classes\/\d+$/)
    await expect(qldt.getByText('Nháp – chưa đủ lịch')).toBeVisible()
  })

  await test.step('Phân công giảng viên và thêm buổi học → lớp tự chuyển "Đã lập lịch"', async () => {
    await expect(qldt.getByRole('button', { name: 'Thêm buổi học' })).toBeDisabled()
    await qldt.getByRole('tab', { name: /^Giảng viên/ }).click()
    await qldt.getByRole('button', { name: 'Phân công giảng viên lớp' }).click()
    const teachers = hopThoai(qldt, 'Phân công giảng viên lớp')
    await chon(teachers.getByRole('combobox'), gv.username, true)
    await teachers.getByRole('button', { name: 'Lưu' }).click()
    await expect(qldt.getByRole('tab', { name: 'Giảng viên (1)' })).toBeVisible()

    await qldt.getByRole('tab', { name: /^Lịch buổi học/ }).click()
    await qldt.getByRole('button', { name: 'Thêm buổi học' }).click()
    const session = hopThoai(qldt, 'Thêm buổi học')
    await nhapNgay(session.getByLabel('Ngày'), ddmmyyyy(start))
    await nhapNgay(session.getByLabel('Giờ (giờ Việt Nam)'), '08:30')
    await nhapNgay(session.getByPlaceholder('Kết thúc'), '11:30')
    await session.getByLabel('Phòng học').fill('Phòng 301')
    await session.getByRole('button', { name: 'Lưu' }).click()
    await thongBao(qldt, 'Đã lưu buổi học')
    await expect(qldt.getByText('08:30 – 11:30')).toBeVisible()
    await expect(qldt.getByText('Đã lập lịch', { exact: true })).toBeVisible()
  })

  /** Trình giao học từ đầu tới bước xem trước. */
  const giao = async (loai: string, o: string, ma: string, nguoi: string[]) => {
    await menu(qldt, 'Triển khai đào tạo')
    await qldt.getByRole('button', { name: 'Giao học' }).click()
    await qldt.locator('#kind').getByText(loai, { exact: true }).click()
    await chon(qldt.getByLabel(o), ma, true)
    await qldt.getByRole('button', { name: 'Tiếp' }).click()
    for (const u of nguoi) {
      const tim = qldt.getByLabel('Tìm nhân viên')
      await tim.fill(u)
      await tim.press('Enter')
      await qldt.getByRole('row').filter({ hasText: u }).getByRole('checkbox').check()
    }
    await expect(qldt.getByText(`Đã chọn ${nguoi.length} người`)).toBeVisible()
    await qldt.getByRole('button', { name: 'Tiếp' }).click()
    await qldt.getByRole('button', { name: 'Xem trước' }).click()
  }

  await test.step('Giao lớp Blended cho hai nhân viên', async () => {
    await giao('Lớp học', 'Lớp đang nhận học viên', classCode, [an.username, binh.username])
    await expect(qldt.getByText('Tạo mới: 2')).toBeVisible()
    await expect(qldt.getByText(`Lớp ${classCode}: cần 2 chỗ, còn 10`)).toBeVisible()
    await qldt.getByRole('button', { name: 'Xác nhận giao cho 2 nhân viên' }).click()
    await thongBao(qldt, 'Đã giao cho 2 nhân viên: 2 ghi danh mới')
  })

  await test.step('Giao khóa Self-paced; giao lần hai thì dùng chung ghi danh (BR-15)', async () => {
    const confirm = async (nguoi: string[], summary: string) => {
      await giao('Khóa tự học', 'Khóa tự học đã xuất bản', selfPaced.code, nguoi)
      await qldt.getByRole('button', { name: /^Xác nhận giao cho/ }).click()
      await thongBao(qldt, summary)
    }
    await confirm([an.username], 'Đã giao cho 1 nhân viên: 1 ghi danh mới')
    await confirm([an.username, binh.username], 'Đã giao cho 2 nhân viên: 1 ghi danh mới, 1 dùng chung')
  })

  await test.step('Nhân viên thấy khóa được giao, giảng viên thấy lớp', async () => {
    const learner = await dangNhap(an)
    await menu(learner, 'Khóa đào tạo của tôi')
    await expect(learner.getByText(`Lớp ${classCode}`)).toBeVisible()
    await expect(learner.getByText(selfPaced.name)).toHaveCount(1)
    const teacher = await dangNhap(gv)
    await menu(teacher, 'Lớp đào tạo phụ trách')
    await expect(teacher.getByText(classCode, { exact: true })).toBeVisible()
  })
})
