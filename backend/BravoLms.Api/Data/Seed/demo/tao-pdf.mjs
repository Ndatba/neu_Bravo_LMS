// Sinh lại các tệp PDF của dữ liệu trình diễn từ noi-dung.json (chỉ cần khi sửa nội dung).
// Chạy ở thư mục gốc dự án: node backend/BravoLms.Api/Data/Seed/demo/tao-pdf.mjs — dùng Chrome cài sẵn qua Playwright của frontend.
import { readFile } from 'node:fs/promises'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'
import path from 'node:path'

const here = path.dirname(fileURLToPath(import.meta.url))
const { chromium } = createRequire(path.resolve(here, '../../../../../frontend/package.json'))('@playwright/test')
const { documents } = JSON.parse(await readFile(path.join(here, 'noi-dung.json'), 'utf8'))
const browser = await chromium.launch({ channel: 'chrome' })
const page = await browser.newPage()
for (const d of documents) {
  await page.setContent(`<html lang="vi"><head><title>${d.title}</title><style>
    body { font: 12pt/1.6 'Segoe UI', sans-serif; color: #182230 }
    header { padding: 22px 26px; border-radius: 8px; background: #12213b; color: #fff; margin-bottom: 28px }
    header p { margin: 0; color: #b8c4d6; font-size: 10pt } h1 { margin: 4px 0 0; font-size: 22pt; line-height: 1.3 }
    h2 { font-size: 14pt; color: #005b50; margin: 24px 0 6px; break-after: avoid } li { margin: 5px 0 }
  </style></head><body><header><p>BRAVO LMS · Tài liệu đào tạo nội bộ (dữ liệu trình diễn)</p><h1>${d.title}</h1></header>
  ${d.sections.map(([h, items]) => `<h2>${h}</h2><ul>${items.map((i) => `<li>${i}</li>`).join('')}</ul>`).join('')}</body></html>`)
  await page.pdf({ path: path.join(here, `${d.file}.pdf`), format: 'A4', printBackground: true, margin: { top: '18mm', bottom: '18mm', left: '18mm', right: '18mm' } })
}
await browser.close()
console.log(`Đã tạo ${documents.length} tệp PDF.`)
