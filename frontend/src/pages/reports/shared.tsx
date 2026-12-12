import type { ReactNode } from 'react'
import { Tooltip } from 'antd'
import type { DashboardView } from '../../api/types'
import { LabelTag } from '../../components/StatusTag'
import { CHART, RateBar } from '../../components/charts'
import { fmtNumber } from '../../lib/format'
import { ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtDate } from '../../lib/time'

/** Kỳ báo cáo viết bằng chữ. */
export const periodText = (f: { from?: string; to?: string }) =>
  (f.from && f.to ? `Kỳ ${fmtDate(f.from)} – ${fmtDate(f.to)}` : f.from ? `Từ ${fmtDate(f.from)}` : f.to ? `Đến ${fmtDate(f.to)}` : 'Toàn bộ thời gian')

/** Bỏ nhãn "Kỳ:", "Phạm vi:" đứng đầu dòng thông tin của bản xuất khi chỗ hiển thị đã có nhãn. */
export const withoutLabel = (line: string) => line.replace(/^(Kỳ|Phạm vi): ?/, '').replace(/^./, (c) => c.toUpperCase())

/** Ô lọc không áp dụng cho báo cáo đang xem: khóa lại và nói rõ lý do, không bỏ qua ngầm. */
export function MaybeOff({ reason, children }: { reason?: string; children: ReactNode }) {
  return reason ? <Tooltip title={reason}><span>{children}</span></Tooltip> : <>{children}</>
}

const STATUS_COLOR: Record<string, string> = { NOT_STARTED: CHART.waiting, IN_PROGRESS: CHART.enrolled, COMPLETED: CHART.done, CLOSED: CHART.failed }

/**
 * Tình hình học tập: mỗi lượt thuộc đúng một trạng thái; kết quả đạt/không đạt và quá hạn ghi riêng bên dưới vì không cộng vào tổng.
 */
export function StatusBreakdown({ data }: { data: DashboardView }) {
  const total = data.enrollments
  const kpi = (code: string) => data.kpis.find((k) => k.code === code)
  const result = kpi('KPI-03'), overdue = kpi('KPI-04')
  if (!total) return <div className="bravo-sub" style={{ paddingBlock: 12 }}>Chưa có ghi danh trong phạm vi đã chọn.</div>
  return (
    <>
      <ul className="bravo-breakdown">
        {data.statuses.map((s) => (
          <li key={s.status}>
            <LabelTag map={ENROLLMENT_STATUS} code={s.status} />
            <RateBar value={Math.round((s.count * 1000) / total) / 10} width={140} color={STATUS_COLOR[s.status]} />
            <span className="bravo-nowrap">{fmtNumber(s.count)} lượt</span>
          </li>
        ))}
      </ul>
      <div className="bravo-sub" style={{ marginTop: 12 }}>
        {result && (result.denominator ? `Kết quả: ${fmtNumber(result.numerator)} đạt, ${fmtNumber(result.denominator - result.numerator)} không đạt trên ${fmtNumber(result.denominator)} lượt đã có kết quả. ` : 'Chưa có lượt nào có kết quả. ')}
        {!!overdue?.numerator && `${fmtNumber(overdue.numerator)} lượt quá hạn nằm trong nhóm chưa bắt đầu và đang học.`}
      </div>
    </>
  )
}

/** Dòng tổng ở cuối bảng: in đậm. */
export const totalRowClass = (isTotal: boolean) => (isTotal ? 'report-total-row' : '')
