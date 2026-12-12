import type { Page } from '@playwright/test'
import { CAU_HOI, QUIZ, TAI_LIEU, VIDEO } from './support/api'
import { expect, menu, test, thongBao, xacNhan } from './support/test'

/** Làm hết các câu (đề luôn bị xáo nên chọn theo nội dung câu) rồi nộp bài. */
async function lamBai(page: Page, dung: boolean) {
  for (let i = 1; i <= CAU_HOI.length; i++) {
    await expect(page.getByText(`Câu ${i}/${CAU_HOI.length}`)).toBeVisible()
    const texts = await page.locator('main').innerText()
    const q = CAU_HOI.find((x) => texts.includes(x.content))!
    const role = q.questionType === 'MULTIPLE' ? 'checkbox' as const : 'radio' as const
    for (const o of q.options.filter((o) => o.isCorrect === dung))
      await page.getByRole(role, { name: new RegExp(`^[a-h]\\. ${o.text}$`) }).check()
    if (i < CAU_HOI.length) await page.getByRole('button', { name: 'Câu sau' }).click()
  }
  await expect(page.getByText(`Đã trả lời ${CAU_HOI.length}/${CAU_HOI.length}`)).toBeVisible()
  await page.getByRole('button', { name: 'Nộp bài' }).first().click()
  await xacNhan(page, 'Nộp bài?', 'Nộp bài')
}

// AD04: học khóa được giao: xem video, đọc tài liệu, làm bài kiểm tra → tự công nhận hoàn thành.
test('AD04 – học Self-paced đến khi hoàn thành', async ({ duLieu, dangNhap }) => {
  const gv = await duLieu.taiKhoan('INS', 'GV Nội dung')
  const an = await duLieu.taiKhoan('EMP', 'NV An')
  const khoa = await duLieu.khoaXuatBan('SELF_PACED', 'Tổng quan ERP', gv, [
    VIDEO('Video giới thiệu'), TAI_LIEU('Quy trình triển khai'), QUIZ('Kiểm tra cuối khóa', 'Video giới thiệu'),
  ])
  await duLieu.giao({ courseId: khoa.courseId }, [an])
  const page = await dangNhap(an)
  const mucLuc = (title: string) => page.getByRole('listitem').filter({ hasText: title }).first()

  await test.step('Mở khóa được giao; bài kiểm tra còn khóa vì chưa xem video', async () => {
    await menu(page, 'Khóa đào tạo của tôi')
    await page.getByRole('button', { name: 'Bắt đầu học' }).click()
    await expect(page.getByText('0/3 hoạt động bắt buộc đã hoàn thành')).toBeVisible()
    await mucLuc('Kiểm tra cuối khóa').click()
    await expect(page.getByText('Hoạt động đang bị khóa')).toBeVisible()
  })

  await test.step('Tua tới cuối video không được tính là đã xem', async () => {
    await mucLuc('Video giới thiệu').click()
    const video = page.locator('video')
    await video.evaluate(async (v: HTMLVideoElement) => {
      if (v.readyState < 1) await new Promise((r) => v.addEventListener('loadedmetadata', r, { once: true }))
      const saved = new Promise((r) => v.addEventListener('seeked', r, { once: true }))
      v.currentTime = v.duration - 0.5
      await saved
    })
    await expect(page.getByText(/Đã xem liên tục 0%/)).toBeVisible()
    await expect(page.getByText('0/3 hoạt động bắt buộc đã hoàn thành')).toBeVisible()
  })

  await test.step('Đổi tab khi đang phát: đoạn vừa xem vẫn được lưu', async () => {
    await page.locator('video').evaluate(async (v: HTMLVideoElement) => { v.muted = true; v.currentTime = 0; await v.play() })
    await expect.poll(() => page.locator('video').evaluate((v: HTMLVideoElement) => v.currentTime)).toBeGreaterThan(1)
    const saved = page.waitForResponse((r) => r.url().endsWith('/heartbeat') && JSON.parse(r.request().postData()!).to > 1)
    await page.getByRole('tab', { name: 'Tổng quan' }).click()
    expect((await saved).ok()).toBe(true)
    await expect(page.locator('video')).toHaveCount(0)
    await page.getByRole('button', { name: 'Video giới thiệu' }).click()
  })

  await test.step('Xem hết video → hoàn thành hoạt động', async () => {
    await page.locator('video').evaluate(async (v: HTMLVideoElement) => {
      v.muted = true
      v.currentTime = 0
      await v.play()
    })
    await expect(page.getByText('1/3 hoạt động bắt buộc đã hoàn thành')).toBeVisible({ timeout: 25_000 })
  })

  await test.step('Đọc tài liệu và xác nhận', async () => {
    await mucLuc('Quy trình triển khai').click()
    await page.getByRole('button', { name: 'Tôi đã đọc xong' }).click()
    await thongBao(page, 'Đã ghi nhận bạn đọc xong tài liệu')
    await expect(page.getByText('2/3 hoạt động bắt buộc đã hoàn thành')).toBeVisible()
  })

  await test.step('Làm sai: chưa đạt, đáp án đúng chưa hiện (PL-02)', async () => {
    await mucLuc('Kiểm tra cuối khóa').click()
    await page.getByRole('button', { name: 'Bắt đầu làm bài' }).click()
    await expect(page.getByRole('timer')).toBeVisible()
    await lamBai(page, false)
    await expect(page.getByText('Chưa đạt điểm yêu cầu')).toBeVisible()
    await expect(page.getByText('Đáp án đúng', { exact: true })).toHaveCount(0)
    await page.getByRole('button', { name: 'Về trang học' }).click()
  })

  await test.step('Làm lại đúng hết → đạt và hoàn thành khóa', async () => {
    await page.getByRole('button', { name: 'Làm lại (còn 2 lần)' }).click()
    await lamBai(page, true)
    await expect(page.getByText('Bạn đã đạt bài kiểm tra')).toBeVisible()
    await page.getByRole('button', { name: 'Về trang học' }).click()
    await expect(page.getByText('Bạn đã hoàn thành khóa đào tạo.')).toBeVisible()
    await expect(page.getByText('3/3 hoạt động bắt buộc đã hoàn thành')).toBeVisible()
  })

  await test.step('Các tab: không có lịch học ở khóa Self-paced, đánh giá và kết quả đúng', async () => {
    await expect(page.getByRole('tab', { name: 'Lịch học' })).toHaveCount(0)
    await page.getByRole('tab', { name: 'Đánh giá' }).click()
    await expect(page.getByRole('row').filter({ hasText: 'Kiểm tra cuối khóa' })).toContainText(/2\/3 lần.*100.*Đạt/)
    await page.getByRole('tab', { name: 'Kết quả' }).click()
    await expect(page.getByText('Điều kiện đạt (3/3)')).toBeVisible()
    await page.getByRole('tab', { name: 'Tổng quan' }).click()
    await expect(page.getByText('Bạn đã xong mọi hoạt động bắt buộc.')).toBeVisible()
  })

  await test.step('Hồ sơ đào tạo ghi nhận kết quả', async () => {
    await menu(page, 'Hồ sơ đào tạo')
    await expect(page.getByRole('row').filter({ hasText: khoa.code })).toContainText('Hoàn thành')
  })

  await test.step('Giảng viên phụ trách thấy học viên và báo cáo khóa', async () => {
    const teacher = await dangNhap(gv)
    await menu(teacher, 'Báo cáo')
    await teacher.getByRole('tab', { name: 'Khóa tự học' }).click()
    await teacher.getByRole('link', { name: `Học viên khóa ${khoa.code}` }).click()
    const row = teacher.getByRole('row').filter({ hasText: an.fullName })
    await expect(row).toContainText('Đạt')
    await expect(teacher.getByRole('button', { name: /Thao tác.*ghi danh/ })).toHaveCount(0)
    await row.getByRole('button', { name: an.fullName }).click()
    await expect(teacher.getByRole('dialog').getByText(/Lần 2:.*100 điểm/)).toBeVisible()
  })
})
