import { Button, Dropdown, Tooltip } from 'antd'
import { MoreOutlined } from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'

export interface RowAction {
  label: string
  /** Mở trang; nếu không có thì chạy `onClick`. */
  to?: string
  /** Dữ liệu kèm khi mở trang, vd. hộp thoại cần mở sẵn. */
  state?: unknown
  onClick?: () => void
  danger?: boolean
  disabled?: boolean
}

/**
 * Menu "⋯" ở cột Thao tác (design.md 8.11): gom thao tác phụ và đường dẫn liên quan của một dòng. Thao tác nguy hiểm nằm cuối, sau vạch ngăn.
 * `name` là tên dòng, để trình đọc màn hình phân biệt các nút.
 */
export default function RowActions({ name, actions }: { name: string; actions: (RowAction | false | null | undefined)[] }) {
  const navigate = useNavigate()
  const list = actions.filter((a): a is RowAction => !!a)
  if (!list.length) return null
  const item = (a: RowAction) => ({ key: a.label, label: a.label, danger: a.danger, disabled: a.disabled })
  const safe = list.filter((a) => !a.danger).map(item)
  const danger = list.filter((a) => a.danger).map(item)
  return (
    <Dropdown trigger={['click']} placement="bottomRight" menu={{
      items: safe.length && danger.length ? [...safe, { type: 'divider' as const }, ...danger] : [...safe, ...danger],
      onClick: ({ key }) => {
        const a = list.find((x) => x.label === key)
        if (a?.to) navigate(a.to, { state: a.state })
        else a?.onClick?.()
      },
    }}>
      <Tooltip title="Thao tác"><Button type="text" size="small" icon={<MoreOutlined />} aria-label={`Thao tác: ${name}`} /></Tooltip>
    </Dropdown>
  )
}
