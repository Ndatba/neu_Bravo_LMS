import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type {
  AssignOptions, AssignPreview, AssignRequest, AssignResult, BatchDetail, BatchListItem, EnrollmentDetail, EnrollmentListItem, LearnerList, OpenRequest,
  ClassDetail, ClassHistoryItem, ClassListItem, ClassSource, CreateClassRequest, CreatePathRequest, InstructorAssignmentItem,
  Paged, PathCourseItem, PathDetail, PathListItem, SessionRequest, UpdateClassRequest, UpdatePathRequest,
} from './types'

// ───── Chương trình đào tạo (FR03-01) ─────

export interface PathFilter {
  page: number
  pageSize: number
  q?: string
  status?: string
  /** Đã / chưa giao cho nhân viên nào. */
  deployed?: boolean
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
  instructorId?: number
  /** AVAILABLE còn chỗ, FULL đã đầy, UNLIMITED không giới hạn. */
  seats?: string
  from?: string
  to?: string
  /** Lớp đã hết lịch mà chưa chốt kết quả. */
  needsFinalize?: boolean
}

export function useClasses(f: ClassFilter, enabled = true) {
  return useQuery({
    queryKey: ['classes', 'list', f],
    queryFn: () => api<Paged<ClassListItem>>(`/api/classes${qs(f)}`),
    placeholderData: keepPreviousData,
    enabled,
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
    // Điều kiện chốt kết quả và điểm danh phụ thuộc trạng thái lớp, buổi học
    qc.invalidateQueries({ queryKey: ['classes', 'tracking', id] })
    qc.invalidateQueries({ queryKey: ['classes', 'attendance', id] })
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

// ───── Giao học, mở đăng ký (FR03-02, FR03-05, FR03-09) ─────

export function useAssignOptions() {
  return useQuery({ queryKey: ['assign', 'options'], queryFn: () => api<AssignOptions>('/api/assignments/options') })
}

export interface LearnerFilter {
  q?: string
  departmentIds?: number[]
  positionIds?: number[]
  hiredWithinDays?: number
  courseId?: number
  classId?: number
  learningPathId?: number
  withoutContent?: boolean
}

export function useLearners({ departmentIds, positionIds, ...f }: LearnerFilter) {
  const many = [...(departmentIds ?? []).map((id) => `departmentIds=${id}`), ...(positionIds ?? []).map((id) => `positionIds=${id}`)].join('&')
  const one = qs({ ...f })
  return useQuery({
    queryKey: ['assign', 'learners', f, departmentIds, positionIds],
    queryFn: () => api<LearnerList>(`/api/assignments/learners${one}${many && (one ? '&' : '?') + many}`),
    placeholderData: keepPreviousData,
  })
}

/** Xem trước không phải thao tác ghi: lỗi chọn nội dung hiện ngay trên bước, không bật thông báo chung. */
export function usePreviewAssign() {
  return useMutation({
    mutationFn: (v: AssignRequest) => api<AssignPreview>('/api/assignments/preview', { method: 'POST', json: v }),
    meta: { silent: true },
  })
}

export function useAssign() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: AssignRequest) => api<AssignResult>('/api/assignments', { method: 'POST', json: v }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['assign'] })
      qc.invalidateQueries({ queryKey: ['enrollments'] })
      qc.invalidateQueries({ queryKey: ['classes'] })
      qc.invalidateQueries({ queryKey: ['paths'] })
    },
  })
}

export function useOpenRegistration() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: OpenRequest) => api<BatchListItem>('/api/assignments/open', { method: 'POST', json: v }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['assign'] }),
  })
}

export interface BatchFilter {
  page: number
  pageSize: number
  mode?: string
  q?: string
  /** COURSE, CLASS, PATH. */
  contentType?: string
  /** ACTIVE, UPCOMING, OPEN, CLOSED, CANCELLED. */
  state?: string
  from?: string
  to?: string
}

export function useBatches(f: BatchFilter) {
  return useQuery({
    queryKey: ['assign', 'batches', f],
    queryFn: () => api<Paged<BatchListItem>>(`/api/assignments${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function useBatch(batchId?: string) {
  return useQuery({
    queryKey: ['assign', 'batch', batchId],
    queryFn: () => api<BatchDetail>(`/api/assignments/batches/${batchId}`),
    enabled: !!batchId,
  })
}

export function useCancelBatch() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ batchId, reason }: { batchId: string; reason: string }) =>
      api<void>(`/api/assignments/batches/${batchId}/cancel`, { method: 'POST', json: { reason } }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['assign'] })
      qc.invalidateQueries({ queryKey: ['enrollments'] })
      qc.invalidateQueries({ queryKey: ['classes'] })
    },
  })
}

// ───── Danh sách ghi danh (FR03-10) ─────

export interface EnrollmentFilter {
  page: number
  pageSize: number
  q?: string
  courseId?: number
  classId?: number
  status?: string
  source?: string
  overdue?: boolean
  result?: string
  deliveryMode?: string
  departmentId?: number
  enrolledFrom?: string
  enrolledTo?: string
  dueFrom?: string
  dueTo?: string
  /** Ghi danh do một đợt giao tạo. */
  batchId?: string
  /** Ghi danh của nhân viên được giao một chương trình, thuộc các khóa của chương trình. */
  learningPathId?: number
}

export function useEnrollment(id?: number) {
  return useQuery({ queryKey: ['enrollments', 'detail', id], queryFn: () => api<EnrollmentDetail>(`/api/enrollments/${id}`), enabled: !!id })
}

export function useEnrollments(f: EnrollmentFilter, enabled = true) {
  return useQuery({
    queryKey: ['enrollments', f],
    queryFn: () => api<Paged<EnrollmentListItem>>(`/api/enrollments${qs(f)}`),
    placeholderData: keepPreviousData,
    enabled,
  })
}

export function useEnrollmentActions() {
  const qc = useQueryClient()
  const done = () => {
    qc.invalidateQueries({ queryKey: ['enrollments'] })
    qc.invalidateQueries({ queryKey: ['classes'] })
    qc.invalidateQueries({ queryKey: ['assign', 'batch'] })
  }
  return {
    cancel: useMutation({
      mutationFn: ({ id, status, reason }: { id: number; status: string; reason: string }) =>
        api<void>(`/api/enrollments/${id}/cancel`, { method: 'POST', json: { status, reason } }),
      onSuccess: done,
    }),
    setDueDate: useMutation({
      mutationFn: ({ id, dueDate }: { id: number; dueDate: string | null }) =>
        api<void>(`/api/enrollments/${id}/due-date`, { method: 'PUT', json: { dueDate } }),
      onSuccess: done,
    }),
  }
}
