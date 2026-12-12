import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

/** Tệp tải lên phải có nội dung đúng định dạng: máy chủ kiểm tra chữ ký tệp, không chỉ đuôi tệp. */
export interface Tep { name: string; mimeType: string; buffer: Buffer }

/** PDF một trang, đủ để trình duyệt mở xem. */
export function pdf(name: string): Tep {
  const body = [
    '1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n',
    '2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n',
    '3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 200] >>\nendobj\n',
  ]
  let text = '%PDF-1.4\n'
  const offsets = body.map((o) => { const at = text.length; text += o; return at })
  const xref = text.length
  text += `xref\n0 4\n0000000000 65535 f \n${offsets.map((o) => `${String(o).padStart(10, '0')} 00000 n \n`).join('')}`
  text += `trailer\n<< /Size 4 /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF\n`
  return { name, mimeType: 'application/pdf', buffer: Buffer.from(text, 'latin1') }
}

/** Video H.264 dài 6 giây, 5 KB (tạo bằng MediaRecorder của Chrome) — xem hết được trong lúc chạy kịch bản. */
export const VIDEO_SECONDS = 6
export function video(): Tep {
  const file = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../fixtures/video-6-giay.mp4')
  return { name: 'bai-giang.mp4', mimeType: 'video/mp4', buffer: fs.readFileSync(file) }
}
