import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type {
  ClassDetail, ClassHistoryItem, ClassListItem, ClassSource, CreateClassRequest, CreatePathRequest, InstructorAssignmentItem,
  Paged, PathCourseItem, PathDetail, PathListItem, SessionRequest, UpdateClassRequest, UpdatePathRequest,
} from './types'

// ───── Chương trình đào tạo (FR03-01) ─────

export interface PathFilter {
  page: number
  pageSize: number
  q?: string
  status?: string
}

export function usePaths(f: PathFilter) {
  return useQuery({
    queryKey: ['paths', 'list', f],
    queryFn: () => api<Paged<PathListItem>>(`/api/learning-paths${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function usePath(id: number) {
  return useQuery({ queryKey: ['paths', 'detail', id], queryFn: () => api<PathDetail>(`/api/learning-paths/${id}`), retry: false })
}

export function useCreatePath() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: CreatePathRequest) => api<PathDetail>('/api/learning-paths', { method: 'POST', json: v }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['paths'] }),
  })
}

export function usePathActions(id: number) {
  const qc = useQueryClient()
  const done = (d: PathDetail) => {
    qc.setQueryData(['paths', 'detail', id], d)
    qc.invalidateQueries({ queryKey: ['paths', 'list'] })
  }
  const useM = <T,>(fn: (v: T) => Promise<PathDetail>, silent = false) =>
    useMutation({ mutationFn: fn, onSuccess: done, meta: silent ? { silent: true } : undefined })
  return {
    update: useM((v: UpdatePathRequest) => api<PathDetail>(`/api/learning-paths/${id}`, { method: 'PUT', json: v })),
    setCourses: useM((courses: PathCourseItem[]) =>
      api<PathDetail>(`/api/learning-paths/${id}/courses`, { method: 'PUT', json: { courses } })),
    // Lỗi 422 (chưa đủ điều kiện) hiển thị ngay trên trang nên không cần thông báo chung
    activate: useM(() => api<PathDetail>(`/api/learning-paths/${id}/activate`, { method: 'POST' }), true),
    archive: useM(() => api<PathDetail>(`/api/learning-paths/${id}/archive`, { method: 'POST' })),
  }
}

// ───── Lớp Blended và buổi học (FR03-03, FR03-04, FR03-11) ─────

export interface ClassFilter {
  page: number
  pageSize: number
  q?: string
  courseId?: number
  status?: string
}

export function useClasses(f: ClassFilter) {
  return useQuery({
    queryKey: ['classes', 'list', f],
    queryFn: () => api<Paged<ClassListItem>>(`/api/classes${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function useClassSources(enabled = true) {
  return useQuery({ queryKey: ['classes', 'sources'], queryFn: () => api<ClassSource[]>('/api/classes/sources'), enabled })
}

export function useClass(id: number) {
  return useQuery({ queryKey: ['classes', 'detail', id], queryFn: () => api<ClassDetail>(`/api/classes/${id}`), retry: false })
}

export function useClassHistory(id: number, enabled: boolean) {
  return useQuery({
    queryKey: ['classes', 'history', id],
    queryFn: () => api<ClassHistoryItem[]>(`/api/classes/${id}/history`),
    enabled,
  })
}

export function useCreateClass() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: CreateClassRequest) => api<ClassDetail>('/api/classes', { method: 'POST', json: v }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['classes'] }),
  })
}

export function useClassActions(id: number) {
  const qc = useQueryClient()
  const done = (d: ClassDetail) => {
    qc.setQueryData(['classes', 'detail', id], d)
    qc.invalidateQueries({ queryKey: ['classes', 'list'] })
    qc.invalidateQueries({ queryKey: ['classes', 'history', id] })
  }
  const useM = <T,>(fn: (v: T) => Promise<ClassDetail>) => useMutation({ mutationFn: fn, onSuccess: done })
  const base = `/api/classes/${id}`
  return {
    update: useM((v: UpdateClassRequest) => api<ClassDetail>(base, { method: 'PUT', json: v })),
    setInstructors: useM((instructors: InstructorAssignmentItem[]) =>
      api<ClassDetail>(`${base}/instructors`, { method: 'PUT', json: { instructors } })),
    saveSession: useM(({ sessionId, ...v }: SessionRequest & { sessionId?: number }) =>
      api<ClassDetail>(sessionId ? `${base}/sessions/${sessionId}` : `${base}/sessions`, { method: sessionId ? 'PUT' : 'POST', json: v })),
    cancelSession: useM(({ sessionId, reason }: { sessionId: number; reason: string }) =>
      api<ClassDetail>(`${base}/sessions/${sessionId}/cancel`, { method: 'POST', json: { reason } })),
    deleteSession: useM((sessionId: number) => api<ClassDetail>(`${base}/sessions/${sessionId}`, { method: 'DELETE' })),
    complete: useM(() => api<ClassDetail>(`${base}/complete`, { method: 'POST' })),
    cancel: useM((reason: string) => api<ClassDetail>(`${base}/cancel`, { method: 'POST', json: { reason } })),
  }
}
