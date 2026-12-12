import { useLayoutEffect } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { App, Spin } from 'antd'
import { useMe } from '../api/auth'
import { useActiveRole } from './activeRole'
import { ROLES, hasAnyRole, type RoleCode } from './roles'
import { useSwitchRole } from './useSwitchRole'

/**
 * Chặn trang khi chưa đăng nhập hoặc thiếu vai trò. Đây chỉ là trải nghiệm; quyền thật kiểm tra ở máy chủ (NFR-S03).
 * Mở liên kết thuộc vai trò khác mà tài khoản cũng được cấp (vd. từ thông báo): chuyển sang vai trò đó và báo cho người dùng.
 */
export default function RequireAuth({ roles }: { roles?: RoleCode[] }) {
  const { data: me, isLoading } = useMe()
  const location = useLocation()
  const active = useActiveRole()
  const switchRole = useSwitchRole()
  const { message } = App.useApp()
  const needed = me && roles && active && !roles.includes(active) ? roles.find((r) => me.roles.includes(r)) : undefined
  useLayoutEffect(() => {
    if (!needed) return
    switchRole(needed)
    message.info(`Đã chuyển sang vai trò ${ROLES[needed]}`)
  }, [needed, switchRole, message])
  if (isLoading) return <Spin fullscreen />
  if (!me) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (!hasAnyRole(me.roles, roles)) return <Navigate to="/403" replace />
  if (needed) return null
  return <Outlet />
}
