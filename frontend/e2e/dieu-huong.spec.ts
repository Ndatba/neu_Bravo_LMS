import { cuoi, expect, menu, test } from './support/test'

// Điều hướng theo vai trò (docs/dac-ta-dieu-huong.md mục 9)
test('Điều hướng – chuyển vai trò và các màn của QLĐT', async ({ dangNhap }) => {
  const page = await dangNhap('qldt')
  const nav = page.getByRole('complementary')

  await test.step('Menu đúng vai trò Quản lý đào tạo', async () => {
    await expect(nav.getByRole('menuitem')).toHaveCount(11)
    await expect(page.getByRole('heading', { level: 1, name: 'Tổng quan đào tạo' })).toBeVisible()
    for (const name of ['Kiểm duyệt nội dung', 'Quản lý ghi danh', 'Hồ sơ đào tạo', 'Báo cáo thống kê']) {
      await menu(page, name)
      await expect(page.getByRole('heading', { level: 1, name })).toBeVisible()
      await expect(nav.locator('.ant-menu-item-selected')).toHaveText(name)
    }
  })

  await test.step('Danh mục là tab của mục Khóa đào tạo', async () => {
    await menu(page, 'Khóa đào tạo')
    await page.getByRole('tab', { name: 'Danh mục khóa đào tạo' }).click()
    await expect(page.getByRole('heading', { level: 1, name: 'Danh mục khóa đào tạo' })).toBeVisible()
    await expect(nav.locator('.ant-menu-item-selected')).toHaveText('Khóa đào tạo')
  })

  await test.step('Chuyển sang Nhân viên: menu và quyền đổi theo', async () => {
    await page.getByRole('button', { name: 'Chuyển vai trò, đang dùng Quản lý đào tạo' }).click()
    await page.getByRole('menuitem', { name: cuoi('Nhân viên') }).click()
    await expect(nav.getByRole('menuitem')).toHaveCount(7)
    const tra = page.waitForResponse((r) => r.url().includes('/api/my/courses'))
    await menu(page, 'Khóa đào tạo của tôi')
    expect((await tra).request().headers()['x-active-role']).toBe('EMP')
  })

  await test.step('Lịch học nằm ở Tổng quan; liên kết /schedule trong thông báo đưa tới đó', async () => {
    await page.goto('/schedule')
    await expect(page).toHaveURL(/\/#lich$/)
    await expect(page.getByRole('heading', { level: 2, name: 'Lịch học' })).toBeInViewport()
  })

  await test.step('Ô tìm ở thanh trên mở danh sách với từ khóa', async () => {
    await page.getByRole('combobox', { name: 'Tìm nhanh' }).fill('khoa-khong-co')
    await page.getByText('trong Kho tài liệu').click()
    await expect(page).toHaveURL(/\/documents\?q=khoa-khong-co$/)
    await expect(page.getByLabel('Tìm tài liệu')).toHaveValue('khoa-khong-co')
  })

  await test.step('Mở liên kết của vai trò khác: tự chuyển lại và báo', async () => {
    await page.goto('/manage/enrollments')
    await expect(page.getByText('Đã chuyển sang vai trò Quản lý đào tạo')).toBeVisible()
    await expect(page.getByRole('heading', { level: 1, name: 'Quản lý ghi danh' })).toBeVisible()
    await expect(nav.getByRole('menuitem')).toHaveCount(11)
    await page.goto('/admin/users')
    await expect(page.getByRole('heading', { level: 1, name: 'Không có quyền truy cập' })).toBeVisible()
  })
})
