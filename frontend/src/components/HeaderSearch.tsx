import { useState } from 'react'
import { AutoComplete, ConfigProvider, Input } from 'antd'
import { SearchOutlined } from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'
import type { RoleCode } from '../auth/roles'
import { filterTheme } from '../theme/theme'

// Danh sách tìm được theo vai trò. QTH không có: ô tìm người không được đưa lên URL (useListFilter)
const TARGETS: Partial<Record<RoleCode, [label: string, path: string][]>> = {
  EMP: [['Khóa đào tạo', '/explore'], ['Kho tài liệu', '/documents']],
  INS: [['Khóa đào tạo phụ trách', '/teach/courses'], ['Lớp phụ trách', '/teach/classes'], ['Kho tài liệu', '/documents']],
  TM: [['Khóa đào tạo', '/manage/courses'], ['Lớp đào tạo', '/manage/classes'], ['Kho tài liệu', '/manage/documents']],
}

/** Ô tìm ở thanh trên: gõ rồi chọn nơi tìm (Enter = nơi đầu tiên), mở danh sách đó với từ khóa. Không có API tìm chung. */
export default function HeaderSearch({ role }: { role?: RoleCode }) {
  const [text, setText] = useState('')
  const navigate = useNavigate()
  const targets = role && TARGETS[role]
  if (!targets) return null
  const q = text.trim()
  return (
    <ConfigProvider theme={filterTheme}><AutoComplete className="bravo-header-search" value={text} onSearch={setText} defaultActiveFirstOption
      options={q ? targets.map(([label, path]) => ({ value: path, label: <>Tìm “{q}” trong <strong>{label}</strong></> })) : []}
      onSelect={(path: string) => { setText(''); navigate(`${path}?${new URLSearchParams({ q })}`) }}>
      <Input prefix={<SearchOutlined />} aria-label="Tìm nhanh" placeholder={role === 'EMP' ? 'Tìm khóa đào tạo, tài liệu' : 'Tìm khóa đào tạo, lớp, tài liệu'} />
    </AutoComplete></ConfigProvider>
  )
}
