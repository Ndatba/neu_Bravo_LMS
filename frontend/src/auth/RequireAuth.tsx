import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { Spin } from 'antd'
import { useMe } from '../api/auth'
import { hasAnyRole, type RoleCode } from './roles'

/** Chặn trang khi chưa đăng nhập hoặc thiếu vai trò. Đây chỉ là trải nghiệm; quyền thật kiểm tra ở máy chủ (NFR-S03). */
export default function RequireAuth({ roles }: { roles?: RoleCode[] }) {
  const { data: me, isLoading } = useMe()
  const location = useLocation()
  if (isLoading) return <Spin fullscreen />
  if (!me) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (!hasAnyRole(me.roles, roles)) return <Navigate to="/403" replace />
  return <Outlet />
}
