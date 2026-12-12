import { Button, Space } from 'antd'
import { useMe } from '../api/auth'
import { useActiveRole } from '../auth/activeRole'
import { ROLES, type RoleCode } from '../auth/roles'
import { useSwitchRole } from '../auth/useSwitchRole'

/** Khi bị từ chối ở trang dùng chung (tài liệu, diễn đàn): nội dung có thể thuộc vai trò khác của chính người dùng. */
export default function RoleHint() {
  const { data: me } = useMe()
  const active = useActiveRole()
  const switchRole = useSwitchRole()
  const others = (me?.roles ?? []).filter((r) => r !== active && r !== 'ADM') as RoleCode[]
  if (others.length === 0) return null
  return (
    <div style={{ marginBottom: 16 }}>
      <p>Bạn đang dùng vai trò {active && ROLES[active]}. Nội dung này có thể mở được ở vai trò khác:</p>
      <Space wrap>{others.map((r) => <Button key={r} onClick={() => switchRole(r)}>Chuyển sang {ROLES[r]}</Button>)}</Space>
    </div>
  )
}
