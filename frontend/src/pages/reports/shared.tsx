import { useState } from 'react'
import { App, Button, DatePicker, Select } from 'antd'
import { DownloadOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import dayjs from '../../lib/time'
import { useCourses } from '../../api/courses'
import { downloadReport, type ReportFilter } from '../../api/reports'
import FilterBar from '../../components/FilterBar'
import { DepartmentSelect } from '../../components/OrgSelects'
import { DELIVERY_OPTIONS } from '../../lib/labels'

/** Nút xuất XLSX theo đúng bộ lọc đang hiển thị (FR06-06). */
export function ExportButton({ path, params, label = 'Xuất Excel' }: { path: string; params?: object; label?: string }) {
  const { message } = App.useApp()
  const [busy, setBusy] = useState(false)
  return (
    <Button icon={<DownloadOutlined />} loading={busy}
      onClick={async () => {
        setBusy(true)
        try {
          await downloadReport(path, params)
        } catch (e) {
          message.error((e as Error).message)
        } finally {
          setBusy(false)
        }
      }}>
      {label}
    </Button>
  )
}

const PRESETS: { label: string; value: [Dayjs, Dayjs] }[] = [
  { label: 'Tháng này', value: [dayjs().startOf('month'), dayjs().endOf('month')] },
  { label: 'Tháng trước', value: [dayjs().subtract(1, 'month').startOf('month'), dayjs().subtract(1, 'month').endOf('month')] },
  { label: 'Quý này', value: [dayjs().startOf('month').subtract(dayjs().month() % 3, 'month'), dayjs().endOf('month')] },
  { label: 'Năm nay', value: [dayjs().startOf('year'), dayjs().endOf('year')] },
  { label: '12 tháng gần nhất', value: [dayjs().subtract(11, 'month').startOf('month'), dayjs()] },
]

/** Bộ lọc chung một hàng phía trên báo cáo: kỳ, phòng ban (gồm phòng con), khóa học, hình thức. */
export function ReportFilterBar({ value, onChange, course = true, mode = true }: {
  value: ReportFilter
  onChange: (f: ReportFilter) => void
  course?: boolean
  mode?: boolean
}) {
  const { data: courses } = useCourses({ page: 1, pageSize: 200 })
  const set = (p: Partial<ReportFilter>) => onChange({ ...value, ...p })
  return (
    <FilterBar active={Object.values(value).some((v) => v != null)} onClear={() => onChange({})}>
      <DatePicker.RangePicker
        format="DD/MM/YYYY"
        presets={PRESETS}
        placeholder={['Từ ngày', 'Đến ngày']}
        value={value.from && value.to ? [dayjs(value.from), dayjs(value.to)] : null}
        onChange={(r) => set({ from: r?.[0]?.format('YYYY-MM-DD'), to: r?.[1]?.format('YYYY-MM-DD') })}
      />
      <DepartmentSelect style={{ width: 240 }} placeholder="Mọi phòng ban" aria-label="Phòng ban" value={value.departmentId}
        onChange={(v) => set({ departmentId: v as number | undefined })} />
      {course && (
        <Select allowClear showSearch optionFilterProp="label" style={{ width: 260 }} placeholder="Mọi khóa học" aria-label="Khóa học" value={value.courseId}
          onChange={(v) => set({ courseId: v })}
          options={(courses?.items ?? []).map((c) => ({ value: c.courseId, label: `${c.code} – ${c.name}` }))} />
      )}
      {mode && (
        <Select allowClear style={{ width: 170 }} placeholder="Mọi hình thức" aria-label="Hình thức" value={value.deliveryMode}
          onChange={(v) => set({ deliveryMode: v })}
          options={DELIVERY_OPTIONS} />
      )}
    </FilterBar>
  )
}

/** Dòng tổng ở cuối bảng: in đậm. */
export const totalRowClass = (isTotal: boolean) => (isTotal ? 'report-total-row' : '')
