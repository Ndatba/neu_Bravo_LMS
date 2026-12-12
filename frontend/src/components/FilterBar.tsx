import { useState, type ReactNode } from 'react'
import { Button, Input } from 'antd'

/** Hàng bộ lọc phía trên bảng (design.md 8.13): có hiệu lực ngay, "Xóa lọc" chỉ hiện khi đang lọc, nút xuất ở cuối hàng. */
export default function FilterBar({ active, onClear, extra, children }: {
  active?: boolean
  onClear?: () => void
  extra?: ReactNode
  children: ReactNode
}) {
  return (
    <div className="bravo-filter-bar">
      {children}
      {active && onClear && <Button type="text" onClick={onClear}>Xóa lọc</Button>}
      {extra && <div style={{ marginInlineStart: 'auto' }}>{extra}</div>}
    </div>
  )
}

/** Ô tìm kiếm của bộ lọc (design.md 8.9): tìm khi Enter hoặc bấm nút; giá trị đi theo bộ lọc để "Xóa lọc" xóa được cả ô. */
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
