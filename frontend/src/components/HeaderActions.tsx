import type { ReactNode } from 'react'
import { Button, Dropdown } from 'antd'
import { EllipsisOutlined } from '@ant-design/icons'

export interface HeaderAction {
  label: string
  icon?: ReactNode
  onClick: () => void
  primary?: boolean
  danger?: boolean
  disabled?: boolean
  loading?: boolean
}

/**
 * Nút ở đầu trang chi tiết (design.md 8.4): nhiều nhất 1 nút chính và 2 nút phụ, phần còn lại vào menu "Thao tác khác".
 * Thứ tự trong danh sách là thứ tự ưu tiên; nút chính luôn đứng cuối hàng.
 */
export default function HeaderActions({ actions }: { actions: (HeaderAction | false | null | undefined)[] }) {
  const list = actions.filter((a): a is HeaderAction => !!a)
  const main = list.find((a) => a.primary)
  const others = list.filter((a) => a !== main)
  const shown = others.length > 2 ? others.slice(0, 2) : others
  const more = others.slice(shown.length)
  const render = (a: HeaderAction) => (
    <Button key={a.label} type={a.primary ? 'primary' : 'default'} danger={a.danger} icon={a.icon} disabled={a.disabled} loading={a.loading}
      onClick={a.onClick}>{a.label}</Button>
  )
  return (
    <>
      {more.length > 0 && (
        <Dropdown trigger={['click']} menu={{
          items: more.map((a) => ({ key: a.label, label: a.label, icon: a.icon, danger: a.danger, disabled: a.disabled })),
          onClick: ({ key }) => more.find((a) => a.label === key)?.onClick(),
        }}>
          <Button icon={<EllipsisOutlined />}>Thao tác khác</Button>
        </Dropdown>
      )}
      {shown.map(render)}
      {main && render(main)}
    </>
  )
}
