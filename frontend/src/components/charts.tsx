import { useCallback, useState } from 'react'
import { Segmented, Skeleton, Table, Typography } from 'antd'
import { Link } from 'react-router-dom'
import { fmtNumber, fmtRate } from '../lib/format'

// Biểu đồ nhẹ bằng SVG (không thêm thư viện), theo design.md mục 9: một trục, đầu cột bo 4px nằm trên đường gốc,
// khoảng hở 2px giữa các cột, có chú giải khi ≥ 2 chuỗi, chữ dùng màu chữ (không dùng màu chuỗi), có tooltip khi rê chuột
// và luôn có chế độ xem dạng bảng (đường tiếp cận cho trình đọc màn hình).

const SERIES = ['var(--bravo-chart-1)', 'var(--bravo-chart-2)', 'var(--bravo-chart-3)', 'var(--bravo-chart-4)']
const TEXT2 = 'var(--bravo-text-secondary)'
const GRID = 'var(--bravo-chart-grid)'

/** Màu theo ý nghĩa, không theo thứ tự: ghi danh, đang học xanh dương; hoàn thành teal; chưa đạt đỏ. */
export const CHART = { enrolled: 'var(--bravo-chart-3)', done: 'var(--bravo-chart-1)', waiting: 'var(--bravo-border-control)', failed: 'var(--bravo-danger)' }

export interface BarSeries {
  name: string
  color?: string
  values: number[]
}

/** Cột nhóm theo nhãn (vd. tháng): mỗi nhãn một nhóm, mỗi chuỗi một cột. Có nút chuyển sang bảng. */
export function GroupedBarChart({ labels, series, height = 240, unit = '' }: {
  labels: string[]
  series: BarSeries[]
  height?: number
  unit?: string
}) {
  const [view, setView] = useState<'chart' | 'table'>('chart')
  const [hover, setHover] = useState<number | null>(null)
  const max = Math.max(1, ...series.flatMap((s) => s.values))
  const step = niceStep(max)
  const top = Math.ceil(max / step) * step
  // Vẽ theo bề rộng thật để chữ và chiều cao không phóng to theo màn hình
  const [W, setW] = useState(640)
  const measure = useCallback((el: HTMLDivElement | null) => {
    if (!el) return
    const ro = new ResizeObserver(([e]) => setW(Math.max(320, Math.round(e.contentRect.width))))
    ro.observe(el)
  }, [])
  const H = height, padL = 36, padB = 24, padT = 8
  const plotW = W - padL - 8, plotH = H - padB - padT
  const groupW = plotW / Math.max(1, labels.length)
  const barW = Math.min(28, (groupW - 12) / series.length - 2)
  const y = (v: number) => padT + plotH - (v / top) * plotH
  const ticks = Array.from({ length: Math.round(top / step) + 1 }, (_, i) => i * step)

  if (series.every((s) => s.values.every((v) => !v))) return <div className="bravo-sub" style={{ minHeight: 120 }}>Chưa có dữ liệu trong kỳ</div>

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8, flexWrap: 'wrap', gap: 8 }}>
        <div style={{ display: 'flex', gap: 16 }}>
          {series.length > 1 && series.map((s, i) => (
            <span key={s.name} style={{ fontSize: 12, color: TEXT2 }}>
              <span style={{ display: 'inline-block', width: 10, height: 10, borderRadius: 2, background: s.color ?? SERIES[i], marginRight: 8 }} />
              {s.name}
            </span>
          ))}
          {unit && <span style={{ fontSize: 12, color: TEXT2 }}>Đơn vị: {unit}</span>}
        </div>
        <Segmented size="small" value={view} onChange={(v) => setView(v as 'chart' | 'table')}
          options={[{ label: 'Biểu đồ', value: 'chart' }, { label: 'Bảng', value: 'table' }]} />
      </div>
      {view === 'table' ? (
        <Table size="small" pagination={false} rowKey="label"
          dataSource={labels.map((label, i) => ({ label, ...Object.fromEntries(series.map((s) => [s.name, s.values[i]])) }))}
          columns={[{ title: 'Tháng', dataIndex: 'label' }, ...series.map((s) => ({ title: s.name, dataIndex: s.name, align: 'right' as const }))]} />
      ) : (
        <div ref={measure} style={{ position: 'relative' }}>
          <svg viewBox={`0 0 ${W} ${H}`} width="100%" role="img" aria-label={series.map((s) => s.name).join(', ')}>
            {ticks.map((t) => (
              <g key={t}>
                <line x1={padL} x2={W - 8} y1={y(t)} y2={y(t)} stroke={GRID} />
                <text x={padL - 6} y={y(t) + 4} textAnchor="end" fontSize={12} fill={TEXT2}>{fmtNumber(t)}</text>
              </g>
            ))}
            {labels.map((label, gi) => {
              const gx = padL + gi * groupW
              const inner = series.length * (barW + 2) - 2
              return (
                <g key={label} onMouseEnter={() => setHover(gi)} onMouseLeave={() => setHover(null)}>
                  <rect x={gx} y={padT} width={groupW} height={plotH} fill={hover === gi ? 'var(--bravo-bg-app)' : 'transparent'} />
                  {series.map((s, si) => {
                    const v = s.values[gi] ?? 0
                    const x = gx + (groupW - inner) / 2 + si * (barW + 2)
                    return v > 0 ? <path key={s.name} d={topRounded(x, y(v), barW, y(0) - y(v), 4)} fill={s.color ?? SERIES[si]} /> : null
                  })}
                  <text x={gx + groupW / 2} y={H - 6} textAnchor="middle" fontSize={12} fill={TEXT2}>{label}</text>
                </g>
              )
            })}
          </svg>
          {hover !== null && (
            <div style={{
              position: 'absolute', top: 4, left: `${((padL + (hover + 0.5) * groupW) / W) * 100}%`, transform: 'translateX(-50%)',
              background: 'var(--bravo-bg-surface)', borderRadius: 'var(--bravo-radius)', padding: '8px 12px', fontSize: 12,
              boxShadow: 'var(--bravo-shadow-popup)', pointerEvents: 'none', whiteSpace: 'nowrap',
            }}>
              <Typography.Text strong style={{ fontSize: 12 }}>{labels[hover]}</Typography.Text>
              {series.map((s, i) => (
                <div key={s.name}>
                  <span style={{ display: 'inline-block', width: 8, height: 8, borderRadius: 2, background: s.color ?? SERIES[i], marginRight: 6 }} />
                  {s.name}: <b>{fmtNumber(s.values[hover])}{unit && ` ${unit}`}</b>
                </div>
              ))}
            </div>
          )}
        </div>
      )}
    </div>
  )
}

/** Thanh tỷ lệ ngang một chuỗi (0–100%) kèm số — dùng trong bảng phòng ban/khóa. Không có tỷ lệ → gạch ngang. */
export function RateBar({ value, width = 120, color = SERIES[0] }: { value?: number | null; width?: number; color?: string }) {
  if (value == null) return <Typography.Text type="secondary">—</Typography.Text>
  return (
    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }} title={fmtRate(value)}>
      <span style={{ width, height: 8, background: 'var(--bravo-chart-track)', borderRadius: 4, overflow: 'hidden', display: 'inline-block' }}>
        <span style={{ display: 'block', height: 8, width: `${Math.min(100, value)}%`, background: color, borderRadius: 4 }} />
      </span>
      <span style={{ minWidth: 44, textAlign: 'right' }}>{fmtRate(value)}</span>
    </span>
  )
}

/** Thanh ngang so số đếm giữa vài nhóm (một chuỗi): tên nhóm, thanh theo nhóm lớn nhất, số. Chưa tải xong thì hiện khung chờ. */
export function CountBars({ rows }: { rows: { key: string | number; label: string; value?: number; to: string }[] }) {
  if (!rows.length || rows.some((r) => r.value == null)) return <Skeleton active title={false} paragraph={{ rows: 4 }} />
  const max = Math.max(1, ...rows.map((r) => r.value!))
  return (
    <ul className="bravo-count-bars">
      {rows.map((r) => (
        <li key={r.key}>
          <Link to={r.to}>{r.label}</Link>
          <span aria-hidden><span style={{ width: `${(r.value! * 100) / max}%` }} /></span>
          <strong>{fmtNumber(r.value)}</strong>
        </li>
      ))}
    </ul>
  )
}

function niceStep(max: number) {
  const raw = max / 4
  const mag = 10 ** Math.floor(Math.log10(raw))
  const n = raw / mag
  return Math.max(1, (n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10) * mag)
}

/** Cột có hai góc trên bo tròn, đáy phẳng trên đường gốc. */
function topRounded(x: number, y: number, w: number, h: number, r: number) {
  const rr = Math.min(r, w / 2, h)
  return `M${x},${y + h} V${y + rr} Q${x},${y} ${x + rr},${y} H${x + w - rr} Q${x + w},${y} ${x + w},${y + rr} V${y + h} Z`
}
