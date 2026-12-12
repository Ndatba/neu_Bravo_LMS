import type { ReactNode } from 'react'
import { Card, Statistic } from 'antd'
import { Link } from 'react-router-dom'

export interface Stat { label: string; icon: ReactNode; /** Màu theo ý nghĩa, design.md 3.5. */ tone: 'blue' | 'teal' | 'amber' | 'neutral'; value?: number; to?: string; /** Tô màu khi lớn hơn 0 (quá hạn, bị khóa). */ alarm?: boolean; note?: ReactNode }

/** Hàng số đếm ở trang tổng quan; mỗi số dẫn tới danh sách tương ứng. Chưa tải xong hiện "…", không hiện số 0 giả. */
export default function StatRow({ stats }: { stats: Stat[] }) {
  return (
    <div className="bravo-stat-row">
      {stats.map((s) => (
        <Card key={s.label} size="small" className={`bravo-kpi bravo-tinted is-${s.alarm && s.value ? 'red' : s.tone}`}>
          <Statistic title={s.to ? <Link to={s.to}>{s.label}</Link> : s.label} value={s.value ?? '…'}
            prefix={<span className="bravo-tile" aria-hidden>{s.icon}</span>} />
          {s.note && <div className="bravo-sub">{s.note}</div>}
        </Card>
      ))}
    </div>
  )
}
