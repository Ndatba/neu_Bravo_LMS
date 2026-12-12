import { useState } from 'react'
import { DatePicker, Select } from 'antd'
import dayjs, { APP_TZ } from '../lib/time'

const iso = 'YYYY-MM-DD'

/** Các kỳ chọn nhanh theo giờ Việt Nam, dạng "YYYY-MM-DD". */
export function periods() {
  const now = dayjs().tz(APP_TZ)
  const month = now.startOf('month')
  const quarter = month.subtract(now.month() % 3, 'month')
  const of = (from: dayjs.Dayjs, to: dayjs.Dayjs) => ({ from: from.format(iso), to: to.format(iso) })
  return {
    month: of(month, month.endOf('month')),
    lastMonth: of(month.subtract(1, 'month'), month.subtract(1, 'day')),
    quarter: of(quarter, quarter.add(2, 'month').endOf('month')),
    year: of(now.startOf('year'), now.endOf('year')),
  }
}

const LABELS: Record<string, string> = {
  all: 'Toàn bộ thời gian', month: 'Tháng này', lastMonth: 'Tháng trước', quarter: 'Quý này', year: 'Năm nay', custom: 'Tùy chọn…',
}

/** Kỳ dữ liệu: chọn nhanh, hoặc "Tùy chọn" để nhập khoảng ngày. Không có ngày = toàn bộ thời gian. */
export default function PeriodSelect({ from, to, onChange }: {
  from?: string
  to?: string
  onChange: (from?: string, to?: string) => void
}) {
  const [custom, setCustom] = useState(false)
  const all = periods()
  const match = !from && !to ? 'all' : Object.entries(all).find(([, p]) => p.from === from && p.to === to)?.[0] ?? 'custom'
  const value = custom ? 'custom' : match
  return (
    <>
      <Select aria-label="Kỳ dữ liệu" style={{ width: 180 }} value={value}
        options={Object.entries(LABELS).map(([v, label]) => ({ value: v, label }))}
        onChange={(v) => {
          setCustom(v === 'custom')
          if (v === 'custom') return
          const p = v === 'all' ? undefined : all[v as keyof typeof all]
          onChange(p?.from, p?.to)
        }} />
      {value === 'custom' && (
        <DatePicker.RangePicker aria-label="Khoảng ngày" format="DD/MM/YYYY" placeholder={['Từ ngày', 'Đến ngày']} style={{ width: 250 }}
          value={from && to ? [dayjs(from), dayjs(to)] : null}
          onChange={(r) => onChange(r?.[0]?.format(iso), r?.[1]?.format(iso))} />
      )}
    </>
  )
}
