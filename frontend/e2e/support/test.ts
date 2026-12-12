import { test as base, expect, type Browser, type Locator, type Page } from '@playwright/test'
import { Api, DuLieu, PASSWORD, type TaiKhoan } from './api'

export { expect }

interface Fixtures {
  /** Mở phiên trình duyệt riêng và đăng nhập qua màn hình đăng nhập. */
  dangNhap: (u: TaiKhoan | string) => Promise<Page>
}

export const test = base.extend<Fixtures, { duLieu: DuLieu }>({
  duLieu: [async ({}, chay, info) => { // eslint-disable-line no-empty-pattern
    const baseURL = info.project.use.baseURL!
    const admin = await Api.login(baseURL, 'admin')
    const qldt = await Api.login(baseURL, 'qldt')
    await chay(new DuLieu(admin, qldt))
    await admin.dispose()
    await qldt.dispose()
  }, { scope: 'worker' }],

  dangNhap: async ({ browser }, chay) => {
    const errors: string[] = []
    await chay(async (u) => {
      const page = await moTrang(browser)
      // Lỗi JavaScript chưa bắt trên bất kỳ màn hình nào cũng làm kịch bản trượt
      page.on('pageerror', (e) => errors.push(`${page.url()}: ${e.message}`))
      const username = typeof u === 'string' ? u : u.username
      await page.goto('/login')
      await page.getByLabel('Tên đăng nhập').fill(username)
      await page.getByLabel('Mật khẩu', { exact: true }).fill(PASSWORD)
      await page.getByRole('button', { name: 'Đăng nhập' }).click()
      await expect(page.getByRole('button', { name: 'Thu gọn menu' })).toBeVisible()
      return page
    })
    expect(errors, 'lỗi JavaScript trên trang').toEqual([])
  },
})

const moTrang = async (browser: Browser) => (await browser.newContext()).newPage()

/** Tên đọc được của nút/mục menu có biểu tượng là "plus Tạo khóa đào tạo" → so phần cuối, phân biệt hoa thường. */
export const cuoi = (label: string) => new RegExp(`(^|\\s)${label.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}$`)

/** Bấm mục menu bên trái. */
export const menu = (page: Page, label: string) =>
  page.getByRole('complementary').getByRole('menuitem', { name: cuoi(label) }).click()

/** Hộp thoại đang mở theo tiêu đề. */
export const hopThoai = (page: Page, title: string | RegExp) => page.getByRole('dialog', { name: title })

/** Hộp xác nhận (Modal.confirm): bấm nút trong đó. */
export const xacNhan = (page: Page, title: string | RegExp, button: string) =>
  page.locator('.ant-modal-confirm').filter({ hasText: title }).getByRole('button', { name: button }).click()

/** Chọn một mục trong Select/TreeSelect của Ant Design; `tim` dùng cho danh sách dài có ô tìm kiếm. */
export async function chon(combobox: Locator, option: string, tim = false) {
  await combobox.click()
  if (tim) await combobox.fill(option)
  await combobox.page().locator('.ant-select-dropdown:visible')
    .locator('.ant-select-item-option, .ant-select-tree-node-content-wrapper').filter({ hasText: option }).first().click()
  await combobox.blur() // ô chọn nhiều mục giữ danh sách mở, che nút bên dưới
}

/** Nhập một ô ngày/giờ của Ant Design rồi Enter để nhận giá trị. */
export async function nhapNgay(input: Locator, value: string) {
  await input.click()
  await input.fill(value)
  await input.press('Enter')
}

/** Thông báo nổi ở đầu trang. */
export const thongBao = (page: Page, text: string | RegExp) =>
  expect(page.locator('.ant-message-notice').filter({ hasText: text }).first()).toBeVisible()
