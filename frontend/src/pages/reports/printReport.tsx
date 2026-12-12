import { Fragment } from 'react'
import { createRoot } from 'react-dom/client'
import { flushSync } from 'react-dom'
import type { PrintReport } from '../../api/types'
import logo from '../../assets/logo.webp'
import { fmtNumber } from '../../lib/format'
import { fmtDateTime } from '../../lib/time'
import { withoutLabel } from './shared'
import './print.css'

/**
 * Xuất PDF bằng hộp thoại in của trình duyệt ("Lưu dưới dạng PDF"): dựng riêng tài liệu khổ A4 từ dữ liệu báo cáo, không chụp màn hình web.
 * Chữ giữ nguyên dạng chữ (chọn, tìm được), tiêu đề bảng lặp lại mỗi trang, chân trang có số trang. Tên tệp gợi ý lấy từ tiêu đề trang.
 */
export async function printReport(report: PrintReport) {
  const host = document.createElement('div')
  host.className = 'bravo-print-root'
  document.body.appendChild(host)
  const root = createRoot(host)
  flushSync(() => root.render(<ReportDocument r={report} />))
  await Promise.all([...host.querySelectorAll('img')].map((i) => i.decode().catch(() => undefined)))
  const title = document.title
  document.title = report.fileName
  const done = () => {
    document.title = title
    root.unmount()
    host.remove()
  }
  window.addEventListener('afterprint', done, { once: true })
  window.print()
}

// Ngày, giờ và từ thường không bị ngắt giữa chừng; chỉ mã dài mới được ngắt để bảng nhiều cột vừa khổ giấy
const cell = (v: string) => v.split(' ').map((p, i) => (
  <Fragment key={i}>{i > 0 && ' '}{/^\d\d\/\d\d\/\d{4}$/.test(p) ? <span className="print-date">{p}</span> : p.length > 10 ? <span className="print-code">{p}</span> : p}</Fragment>
))

const css = (s: string) => s.replace(/["\\\n]/g, ' ')

function ReportDocument({ r }: { r: PrintReport }) {
  const code = [r.code, r.appendix].filter(Boolean).join(' – ')
  const footer = `@bottom-left { content: "BRAVO LMS · ${css(code)}"; font: 8pt Arial, sans-serif; color: #475467; }
    @bottom-right { content: "Trang " counter(page) "/" counter(pages); font: 8pt Arial, sans-serif; color: #475467; }`
  return (
    <article lang="vi">
      <style>{`@page { size: A4 portrait; margin: 15mm 12mm 16mm; ${footer} }
        @page wide { size: A4 landscape; margin: 12mm 12mm 15mm; ${footer} }`}</style>
      {r.sections.map((s, i) => (
        <section key={s.name} className={s.landscape ? 'is-wide' : undefined}>
          {i === 0 && <Head r={r} code={code} />}
          {i > 0 && <h2>{s.name}</h2>}
          {s.tables.map((t, ti) => (
            <div key={ti}>
              {t.title && <h3>{t.title}</h3>}
              <table className={t.columns.length > 16 ? 'is-dense' : undefined}>
                <thead><tr>{t.columns.map((c, ci) => <th key={ci} className={c.numeric ? 'is-num' : undefined}>{c.header}</th>)}</tr></thead>
                <tbody>
                  {t.rows.length === 0 && <tr><td colSpan={t.columns.length}>Chưa có dữ liệu trong phạm vi đã chọn.</td></tr>}
                  {t.rows.map((row, ri) => (
                    <tr key={ri} className={t.hasTotal && ri === t.rows.length - 1 ? 'is-total' : undefined}>
                      {row.map((v, ci) => <td key={ci} className={t.columns[ci].numeric ? 'is-num' : undefined}>{cell(v)}</td>)}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ))}
          {i === r.sections.length - 1 && <Foot r={r} />}
        </section>
      ))}
    </article>
  )
}

function Head({ r, code }: { r: PrintReport; code: string }) {
  return (
    <>
      <header>
        <div><img src={logo} alt="BRAVO" /><div>Công ty Cổ phần Phần mềm BRAVO</div></div>
        <div><strong>BÁO CÁO NỘI BỘ</strong><div>Mã biểu mẫu: {code}</div><div>Ngày: {fmtDateTime(r.extractedAt).slice(0, 10)}</div></div>
      </header>
      <h1>{r.title}</h1>
      <p className="print-period">{r.period}</p>
      <dl>
        <div><dt>Người lập</dt><dd>{r.preparedBy}</dd></div>
        <div><dt>Trích xuất lúc</dt><dd>{fmtDateTime(r.extractedAt)}</dd></div>
        <div><dt>Phạm vi</dt><dd>{r.scope.map(withoutLabel).join('; ') || 'Toàn bộ dữ liệu được phép xem'}</dd></div>
        <div><dt>Số dòng dữ liệu</dt><dd>{fmtNumber(r.rowCount)}</dd></div>
      </dl>
    </>
  )
}

function Foot({ r }: { r: PrintReport }) {
  return (
    <footer>
      {r.notes.length > 0 && <div className="print-notes"><strong>Ghi chú cách tính</strong><ul>{r.notes.map((x) => <li key={x}>{x}</li>)}</ul></div>}
      <div className="print-sign">
        {['Người lập báo cáo', 'Người phụ trách đào tạo'].map((x) => <div key={x}><strong>{x}</strong><span>(Ký, ghi rõ họ tên)</span></div>)}
      </div>
    </footer>
  )
}
