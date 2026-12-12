import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { syncActiveRole } from '../auth/activeRole'
import { api, ApiError, ensureCsrf } from './http'
import type { components } from './schema'
import type { ChangePasswordRequest, UpdateProfileRequest } from './types'

export type Me = components['schemas']['MeResponse']
export type LoginRequest = components['schemas']['LoginRequest']

export const ME_KEY = ['auth', 'me'] as const

/** Người dùng hiện tại; trả null nếu chưa đăng nhập (401). */
export function useMe() {
  return useQuery({
    queryKey: ME_KEY,
    queryFn: async () => {
      try {
        const me = await api<Me>('/api/auth/me')
        syncActiveRole(me)
        return me
      } catch (e) {
        if (e instanceof ApiError && e.status === 401) return null
        throw e
      }
    },
    staleTime: 5 * 60_000,
    retry: false,
  })
}

export function useLogin() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (req: LoginRequest) => api<Me>('/api/auth/login', { method: 'POST', json: req }),
    meta: { silent: true }, // trang đăng nhập tự hiện lỗi
    onSuccess: (me) => {
      syncActiveRole(me)
      qc.setQueryData(ME_KEY, me)
    },
  })
}

export function useLogout() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: () => api<void>('/api/auth/logout', { method: 'POST' }),
    onSettled: async () => {
      qc.clear()
      syncActiveRole(null)
      qc.setQueryData(ME_KEY, null)
      await ensureCsrf(true)
    },
  })
}

export function useUpdateProfile() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (req: UpdateProfileRequest) => api<Me>('/api/account/profile', { method: 'PUT', json: req }),
    onSuccess: (me) => qc.setQueryData(ME_KEY, me),
  })
}

export function useChangePassword() {
  return useMutation({
    mutationFn: (req: ChangePasswordRequest) => api<void>('/api/account/change-password', { method: 'POST', json: req }),
  })
}
