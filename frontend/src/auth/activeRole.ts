import { useSyncExternalStore } from 'react'
import type { RoleCode } from './roles'

/**
 * Vai trò đang sử dụng. Mỗi yêu cầu API gửi kèm header X-Active-Role để máy chủ chỉ xét quyền của vai trò này.
 * Nhớ theo từng thẻ trình duyệt (sessionStorage); thẻ mới lấy lựa chọn gần nhất của chính tài khoản đó.
 */
// Vai trò mặc định khi chưa chọn lần nào: quản lý trước, học viên sau
const DEFAULT_ORDER: RoleCode[] = ['TM', 'ADM', 'INS', 'EMP']

let userId: number | undefined
let role: RoleCode | undefined
const listeners = new Set<() => void>()
const key = () => `bravo.vai-tro.${userId}`

export const getActiveRole = () => role

/** Gọi khi có thông tin người dùng (đăng nhập, tải trang) hoặc khi đăng xuất (`null`). */
export function syncActiveRole(me: { userId: number; roles: string[] } | null) {
  userId = me?.userId
  const saved = me && (sessionStorage.getItem(key()) ?? localStorage.getItem(key()))
  role = me ? (me.roles.includes(saved ?? '') ? saved as RoleCode : DEFAULT_ORDER.find((r) => me.roles.includes(r))) : undefined
  listeners.forEach((l) => l())
}

/** Chỉ đổi vai trò; nơi gọi phải xóa dữ liệu đã tải của vai trò trước (dùng `useSwitchRole`). */
export function setActiveRole(next: RoleCode) {
  role = next
  sessionStorage.setItem(key(), next)
  localStorage.setItem(key(), next)
  listeners.forEach((l) => l())
}

const subscribe = (l: () => void) => {
  listeners.add(l)
  return () => { listeners.delete(l) }
}
export const useActiveRole = () => useSyncExternalStore(subscribe, getActiveRole)
