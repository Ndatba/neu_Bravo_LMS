import { useState, type CSSProperties } from 'react'
import { DatePicker, Select } from 'antd'
import { useCourses, useInstructorCandidates } from '../api/courses'
import { usePaths } from '../api/training'
import dayjs from '../lib/time'

interface Props { value?: number; onChange: (v?: number) => void; style?: CSSProperties }

/** Chọn khóa đào tạo theo mã hoặc tên (tìm trên máy chủ). */
export function CourseSelect({ value, onChange, style, deliveryMode, disabled }: Props & { deliveryMode?: string; disabled?: boolean }) {
  const [q, setQ] = useState('')
  const { data, isFetching } = useCourses({ page: 1, pageSize: 50, q, deliveryMode })
  return (
    <Select showSearch allowClear disabled={disabled} filterOption={false} loading={isFetching} placeholder="Khóa đào tạo" aria-label="Khóa đào tạo" style={{ width: 220, ...style }}
      popupMatchSelectWidth={false} value={value} onSearch={setQ} onChange={onChange}
      options={data?.items.map((c) => ({ value: c.courseId, label: `${c.code} – ${c.name}` }))} />
  )
}

/** Chọn giảng viên (chỉ QLĐT có quyền đọc danh sách). `none`: thêm lựa chọn "Chưa phân công" (mã 0). */
export function InstructorSelect({ value, onChange, style, none }: Props & { none?: boolean }) {
  const { data = [], isLoading } = useInstructorCandidates()
  return (
    <Select showSearch allowClear optionFilterProp="label" loading={isLoading} placeholder="Giảng viên" aria-label="Giảng viên" style={{ width: 200, ...style }}
      value={value} onChange={onChange}
      options={[...(none ? [{ value: 0, label: 'Chưa phân công' }] : []), ...data.map((i) => ({ value: i.userId, label: i.fullName }))]} />
  )
}

/** Chọn chương trình đào tạo. */
export function PathSelect({ value, onChange, style }: Props) {
  const { data, isFetching } = usePaths({ page: 1, pageSize: 100 })
  return (
    <Select showSearch allowClear optionFilterProp="label" loading={isFetching} placeholder="Chương trình" aria-label="Chương trình" style={{ width: 260, ...style }}
      popupMatchSelectWidth={false} value={value} onChange={onChange}
      options={data?.items.map((p) => ({ value: p.learningPathId, label: `${p.code} – ${p.name}` }))} />
  )
}

/** Khoảng ngày của bộ lọc, giá trị "YYYY-MM-DD"; cho phép bỏ trống một đầu. */
export function DateRange({ from, to, onChange, label, style }: {
  from?: string
  to?: string
  onChange: (from?: string, to?: string) => void
  label: string
  style?: CSSProperties
}) {
  return (
    <DatePicker.RangePicker aria-label={label} format="DD/MM/YYYY" allowEmpty={[true, true]} placeholder={['Từ ngày', 'Đến ngày']} style={{ width: 250, ...style }}
      value={[from ? dayjs(from) : null, to ? dayjs(to) : null]}
      onChange={(v) => onChange(v?.[0]?.format('YYYY-MM-DD'), v?.[1]?.format('YYYY-MM-DD'))} />
  )
}
