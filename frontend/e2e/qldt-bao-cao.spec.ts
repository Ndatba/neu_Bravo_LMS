import { readFile } from 'node:fs/promises'
import { expect, hopThoai, menu, test } from './support/test'

// Các màn của QLĐT: số việc ở Tổng quan khớp danh sách mở ra; bộ lọc báo cáo theo tab; xuất Excel và PDF đúng phạm vi (FR06-06)
test('QLĐT – tổng quan, bộ lọc báo cáo và xuất báo cáo', async ({ dangNhap }, info) => {
  const page = await dangNhap('qldt')

  await test.step('Mỗi dòng "Công việc cần xử lý" mở danh sách có đúng số đó', async () => {
    const viec = [
      ['Lượt ghi danh quá hạn chưa hoàn thành', /\/manage\/enrollments\?overdue=true$/, 'Không có ghi danh phù hợp bộ lọc.'],
      ['Lớp nháp, chưa công bố lịch', /\/manage\/classes\?status=DRAFT$/, 'Không có lớp phù hợp bộ lọc.'],
    ] as const
    for (const [ten, url, rong] of viec) {
      await menu(page, 'Tổng quan đào tạo')
      const dong = page.getByRole('listitem').filter({ hasText: ten })
      const so = Number((await dong.locator('strong').innerText()).replace(/\D/g, ''))
      await dong.getByRole('link', { name: `Xem tất cả: ${ten}` }).click()
      await expect(page).toHaveURL(url)
      await expect(page.getByText(so ? new RegExp(`^Hiển thị 1–\\d+ trên ${so} `) : rong)).toBeVisible()
    }
  })

  await test.step('Tab Chương trình khóa bộ lọc không áp dụng; đổi tab giữ bộ lọc chung', async () => {
    await page.goto('/manage/reports?deliveryMode=BLENDED')
    await expect(page.getByText(/lượt ghi danh hợp lệ/)).toBeVisible()
    await page.getByRole('tab', { name: 'Chương trình đào tạo' }).click()
    await expect(page.getByRole('combobox', { name: 'Hình thức học' })).toBeDisabled()
    await page.getByRole('tab', { name: 'Kết quả học tập' }).click()
    await expect(page.getByRole('combobox', { name: 'Hình thức học' })).toBeEnabled()
    await expect(page).toHaveURL(/deliveryMode=BLENDED/)
    await expect(page).toHaveURL(/tab=results/)
    await page.getByRole('button', { name: 'Xóa bộ lọc' }).click()
    await expect(page).not.toHaveURL(/deliveryMode/)
  })

  await test.step('Xuất Excel: hộp thoại nêu mã biểu mẫu, kỳ, phạm vi rồi tải tệp', async () => {
    await page.getByRole('button', { name: 'Xuất Excel' }).click()
    const form = hopThoai(page, 'Xuất báo cáo')
    await expect(form.getByText('BC-DT02', { exact: true })).toBeVisible()
    await expect(form.getByText('Toàn bộ thời gian').first()).toBeVisible()
    const tai = page.waitForEvent('download')
    await form.getByRole('button', { name: 'Tải Excel' }).click()
    const tep = await tai
    expect(tep.suggestedFilename()).toMatch(/^BRAVO_BC-DT02_.*\.xlsx$/)
    const luu = info.outputPath(tep.suggestedFilename())
    await tep.saveAs(luu)
    expect((await readFile(luu)).subarray(0, 2).toString()).toBe('PK')
  })

  for (const [tab, ma] of [['', 'BC-DT01'], ['?tab=deployment', 'BC-DT01'], ['?tab=classes', 'BC-DT05']]) {
    await test.step(`Xuất PDF ${ma} ${tab}: bản in A4 riêng, đóng hộp thoại in thì trả lại trang`, async () => {
      await page.goto(`/manage/reports${tab}`)
      // Thay hộp thoại in của trình duyệt để kịch bản tự tạo PDF
      await page.evaluate(() => { window.print = () => undefined })
      await page.getByRole('button', { name: 'Xuất PDF' }).click()
      const form = hopThoai(page, 'Xuất báo cáo')
      await form.getByRole('radio', { name: /Tổng hợp và/ }).check()
      await form.getByRole('button', { name: 'Mở bản in PDF' }).click()
      const ban = page.locator('.bravo-print-root')
      await expect(ban).toBeAttached()
      await expect(page).toHaveTitle(new RegExp(`^BRAVO_${ma}`))
      // A4 trừ lề 12mm mỗi bên: dọc 186mm, ngang 273mm — bảng rộng hơn sẽ bị cắt khi in
      await page.emulateMedia({ media: 'print' })
      const tran = await ban.evaluate((root) => Array.from(root.querySelectorAll('section')).flatMap((s) => {
        s.style.width = s.classList.contains('is-wide') ? '273mm' : '186mm'
        const over = Array.from(s.querySelectorAll('table')).filter((t) => t.offsetWidth > s.offsetWidth + 1).map((t) => t.offsetWidth - s.offsetWidth)
        s.style.width = ''
        return over
      }))
      expect(tran, 'bảng rộng hơn khổ giấy').toEqual([])
      await page.emulateMedia({ media: null })
      const pdf = await page.pdf({ path: info.outputPath(`${ma}${tab.replace(/\W/g, '-')}.pdf`), preferCSSPageSize: true, printBackground: true })
      expect(pdf.length).toBeGreaterThan(10_000)
      await page.evaluate(() => window.dispatchEvent(new Event('afterprint')))
      await expect(ban).toHaveCount(0)
      await expect(page).toHaveTitle(/Báo cáo thống kê/)
    })
  }

  await test.step('Diễn đàn: lọc theo loại, hồ sơ: nhóm cột trạng thái và kết quả', async () => {
    await page.goto('/forum?kind=CLASS')
    await expect(page.getByRole('cell', { name: 'Chung khóa đào tạo' })).toHaveCount(0)
    await menu(page, 'Hồ sơ đào tạo')
    await expect(page.getByRole('columnheader', { name: 'Chưa bắt đầu' })).toBeVisible()
    await expect(page.getByRole('columnheader', { name: 'Kết quả', exact: true })).toBeVisible()
  })
})
