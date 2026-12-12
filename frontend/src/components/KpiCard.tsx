import { Alert, Button, Card, Col, Row, Skeleton, Statistic, Tooltip } from 'antd'
import { InfoCircleOutlined } from '@ant-design/icons'
import type { KpiValue } from '../api/types'
import { fmtNumber, fmtRate } from '../lib/format'

const UNIT: Record<string, string> = {
  'KPI-01': 'lượt trong kỳ',
  'KPI-02': 'lượt ghi danh',
  'KPI-03': 'lượt có kết quả',
  'KPI-04': 'lượt có hạn',
  'KPI-05': 'lượt tham dự',
  'KPI-06': 'lượt giao chương trình',
}

/** Thẻ KPI (design.md 8.16): tỷ lệ luôn kèm tử số / mẫu số; chỉ KPI-04 (quá hạn) lớn hơn 0 mới tô màu. */
export default function KpiCard({ k, strip }: { k: KpiValue; strip?: boolean }) {
  const isCount = k.code === 'KPI-01'
  const empty = !isCount && k.denominator === 0
  const alarming = k.code === 'KPI-04' && k.numerator > 0
  const body = (
    <>
      <Statistic
        title={<>{k.name} <Tooltip trigger={['hover', 'focus']} title={`${k.code}: ${k.definition}`}>
          <InfoCircleOutlined tabIndex={0} role="img" aria-label={`Cách tính ${k.name}: ${k.definition}`} />
        </Tooltip></>}
        value={isCount ? fmtNumber(k.numerator) : empty ? '—' : fmtRate(k.rate)}
        valueStyle={alarming ? { color: 'var(--bravo-danger-text)' } : undefined}
      />
      <div className="bravo-sub">
        {empty ? 'Chưa có dữ liệu trong kỳ' : isCount ? UNIT[k.code] : `${fmtNumber(k.numerator)} / ${fmtNumber(k.denominator)} ${UNIT[k.code] ?? ''}`}
      </div>
    </>
  )
  return strip ? <li>{body}</li> : <Card size="small" className="bravo-kpi">{body}</Card>
}

/**
 * Hàng KPI, tự xử lý đang tải và lỗi. Trang báo cáo: 6 thẻ từ 1600, 3 ở 1366, 2 ở sm, 1 ở xs.
 * `strip` (trang tổng quan): một thẻ chia cột, thấp hơn để việc cần xử lý vẫn là khối nổi nhất.
 */
export function KpiRow({ kpis, error, onRetry, strip }: {
  kpis?: KpiValue[]
  error?: Error | null
  onRetry: () => void
  strip?: boolean
}) {
  const size = { xs: 24, sm: 12, xl: 8, xxl: 4 }
  if (error) return <Alert type="error" showIcon message={`Không tải được chỉ số: ${error.message}`} action={<Button size="small" onClick={onRetry}>Thử lại</Button>} />
  if (strip)
    return kpis ? <ul className="bravo-kpi-strip">{kpis.map((k) => <KpiCard key={k.code} k={k} strip />)}</ul>
      : <Skeleton active title={false} paragraph={{ rows: 3 }} />
  return (
    <Row gutter={[16, 16]}>
      {kpis
        ? kpis.map((k) => <Col key={k.code} {...size}><KpiCard k={k} /></Col>)
        : Array.from({ length: 6 }, (_, i) => (
          <Col key={i} {...size}><Card size="small" className="bravo-kpi"><Skeleton active title={false} paragraph={{ rows: 2 }} /></Card></Col>
        ))}
    </Row>
  )
}
