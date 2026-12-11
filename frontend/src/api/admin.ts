import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type {
  AuditFacets, AuditLogItem, CreateUserRequest, DepartmentDto, Paged, PositionDto, SaveDepartmentRequest,
  SavePositionRequest, UpdateUserRequest, UserListItem,
} from './types'

// ───── Tổ chức (đọc: mọi người dùng; ghi: QTH) ─────

export function useDepartments(includeInactive = false) {
  return useQuery({
    queryKey: ['org', 'departments', includeInactive],
    queryFn: () => api<DepartmentDto[]>(`/api/org/departments${qs({ includeInactive })}`),
    staleTime: 5 * 60_000,
  })
}

export function usePositions(includeInactive = false) {
  return useQuery({
    queryKey: ['org', 'positions', includeInactive],
    queryFn: () => api<PositionDto[]>(`/api/org/positions${qs({ includeInactive })}`),
    staleTime: 5 * 60_000,
  })
}

export function useSaveDepartment() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, ...body }: SaveDepartmentRequest & { id?: number }) =>
      api<DepartmentDto>(id ? `/api/org/departments/${id}` : '/api/org/departments', { method: id ? 'PUT' : 'POST', json: body }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['org'] }),
  })
}

export function useSavePosition() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, ...body }: SavePositionRequest & { id?: number }) =>
      api<PositionDto>(id ? `/api/org/positions/${id}` : '/api/org/positions', { method: id ? 'PUT' : 'POST', json: body }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['org'] }),
  })
}

// ───── Tài khoản (QTH) ─────

export interface UserFilter {
  page: number
  pageSize: number
  q?: string
  departmentId?: number
  role?: string
  status?: string
}

export function useUsers(f: UserFilter) {
  return useQuery({
    queryKey: ['admin', 'users', f],
    queryFn: () => api<Paged<UserListItem>>(`/api/admin/users${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

function useUserMutation<T>(fn: (v: T) => Promise<unknown>) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['admin'] })
      qc.invalidateQueries({ queryKey: ['org'] })
    },
  })
}

export const useCreateUser = () =>
  useUserMutation((v: CreateUserRequest) => api<UserListItem>('/api/admin/users', { method: 'POST', json: v }))
export const useUpdateUser = () =>
  useUserMutation(({ id, ...v }: UpdateUserRequest & { id: number }) =>
    api<UserListItem>(`/api/admin/users/${id}`, { method: 'PUT', json: v }))
export const useSetRoles = () =>
  useUserMutation(({ id, roles }: { id: number; roles: string[] }) =>
    api<UserListItem>(`/api/admin/users/${id}/roles`, { method: 'PUT', json: { roles } }))
export const useLockUser = () =>
  useUserMutation(({ id, reason }: { id: number; reason?: string }) =>
    api<UserListItem>(`/api/admin/users/${id}/lock`, { method: 'POST', json: { reason } }))
export const useUnlockUser = () =>
  useUserMutation((id: number) => api<UserListItem>(`/api/admin/users/${id}/unlock`, { method: 'POST' }))
export const useResetPassword = () =>
  useUserMutation(({ id, newPassword }: { id: number; newPassword: string }) =>
    api<void>(`/api/admin/users/${id}/reset-password`, { method: 'POST', json: { newPassword } }))

// ───── Nhật ký ─────

export interface AuditFilter {
  page: number
  pageSize: number
  from?: string
  to?: string
  action?: string
  entityType?: string
  entityId?: number
  userId?: number
}

export function useAuditLogs(f: AuditFilter) {
  return useQuery({
    queryKey: ['admin', 'audit', f],
    queryFn: () => api<Paged<AuditLogItem>>(`/api/admin/audit-logs${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function useAuditFacets() {
  return useQuery({ queryKey: ['admin', 'audit-facets'], queryFn: () => api<AuditFacets>('/api/admin/audit-logs/facets') })
}
