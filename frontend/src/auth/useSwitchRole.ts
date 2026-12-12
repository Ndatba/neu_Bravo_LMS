import { useCallback } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { setActiveRole } from './activeRole'
import type { RoleCode } from './roles'

/** Đổi vai trò và bỏ mọi dữ liệu đã tải của vai trò trước, trừ thông tin tài khoản và thông báo (thuộc về người dùng). */
export function useSwitchRole() {
  const qc = useQueryClient()
  return useCallback((role: RoleCode) => {
    setActiveRole(role)
    qc.removeQueries({ predicate: (q) => !['auth', 'notifications'].includes(String(q.queryKey[0])) })
  }, [qc])
}
