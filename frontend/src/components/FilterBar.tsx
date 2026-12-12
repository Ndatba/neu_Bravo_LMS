import { useState, type ReactNode } from 'react'
import { Button, ConfigProvider, Input, Popover } from 'antd'
import { FilterOutlined } from '@ant-design/icons'
import { filterTheme } from '../theme/theme'

/**
 * Hàng bộ lọc phía trên bảng (design.md 8.13): 2–4 điều kiện hay dùng hiện sẵn, phần còn lại trong "Lọc thêm" (nút ghi số điều kiện
 * đang bật). Có hiệu lực ngay; "Xóa bộ lọc" chỉ hiện khi đang lọc.
 */
export default function FilterBar({ active, onClear, more, moreCount = 0, extra, children }: {
  active?: boolean
  onClear?: () => void
  /** Điều kiện ít dùng: các `FilterField`. */
  more?: ReactNode
  /** Số điều kiện trong `more` đang có giá trị. */
  moreCount?: number
  extra?: ReactNode
  children: ReactNode
}) {
  return (
    <div className="bravo-filter-bar" role="search">
      <ConfigProvider theme={filterTheme}>{children}</ConfigProvider>
      {more && (
        <Popover trigger="click" placement="bottomRight" content={<div className="bravo-filter-more">{more}</div>}>
          <Button icon={<FilterOutlined />}>Lọc thêm{moreCount > 0 && ` (${moreCount})`}</Button>
        </Popover>
      )}
      {active && onClear && <Button type="text" onClick={onClear}>Xóa bộ lọc</Button>}
      {extra && <div style={{ marginInlineStart: 'auto' }}>{extra}</div>}
    </div>
  )
}

/** Một điều kiện trong "Lọc thêm": nhãn nằm trên ô nhập. */
export function FilterField({ label, children }: { label: string; children: ReactNode }) {
  return <div><div className="bravo-sub">{label}</div>{children}</div>
}

/** Đếm số điều kiện đang có giá trị. */
export const countSet = (...values: unknown[]) => values.filter((v) => v != null && v !== '' && v !== false).length

/** Ô tìm kiếm của bộ lọc (design.md 8.9): tìm khi Enter hoặc bấm nút; giá trị đi theo bộ lọc để "Xóa bộ lọc" xóa được cả ô. */
export function SearchBox({ value = '', onSearch, placeholder, label, width = 260 }: {
  value?: string
  onSearch: (q?: string) => void
  placeholder: string
  label: string
  width?: number
}) {
  const [text, setText] = useState(value)
  const [applied, setApplied] = useState(value)
  if (applied !== value) {
    setApplied(value)
    setText(value)
  }
  return (
    <Input.Search className="bravo-search" style={{ width }} allowClear placeholder={placeholder} aria-label={label}
      value={text} onChange={(e) => setText(e.target.value)} onSearch={(q) => onSearch(q.trim() || undefined)} />
  )
}
