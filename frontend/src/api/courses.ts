import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type {
  ActivityDto, CategoryDto, CourseDetail, CourseListItem, CreateCourseRequest, InstructorDto, LibraryDocumentOption,
  ModuleDto, Paged, SaveActivityRequest, SaveCategoryRequest, UpdateCourseRequest, UpdateVersionRequest, VersionOutline,
  CheckResult, HistoryItem, PendingReview, QuestionDto, QuizSource, SaveQuestionRequest, VersionSummary,
} from './types'

// ───── Danh mục (FR02-01) ─────

export function useCategories(type: 'COURSE' | 'DOCUMENT' = 'COURSE', includeInactive = false) {
  return useQuery({
    queryKey: ['categories', type, includeInactive],
    queryFn: () => api<CategoryDto[]>(`/api/categories${qs({ type, includeInactive })}`),
    staleTime: 5 * 60_000,
  })
}

export function useSaveCategory() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, ...body }: SaveCategoryRequest & { id?: number }) =>
      api<CategoryDto>(id ? `/api/categories/${id}` : '/api/categories', { method: id ? 'PUT' : 'POST', json: body }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['categories'] }),
  })
}

// ───── Khóa đào tạo (FR02-02, FR02-03) ─────

export interface CourseFilter {
  page: number
  pageSize: number
  q?: string
  categoryId?: number
  deliveryMode?: string
  status?: string
  /** Trạng thái phiên bản mới nhất. */
  latestStatus?: string
  hasPublished?: boolean
  /** 0 = khóa chưa phân công giảng viên. */
  instructorId?: number
}

export function useCourses(f: CourseFilter) {
  return useQuery({
    queryKey: ['courses', 'list', f],
    queryFn: () => api<Paged<CourseListItem>>(`/api/courses${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function useCourse(id: number) {
  return useQuery({ queryKey: ['courses', 'detail', id], queryFn: () => api<CourseDetail>(`/api/courses/${id}`) })
}

export function useCreateCourse() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: CreateCourseRequest) => api<CourseDetail>('/api/courses', { method: 'POST', json: v }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['courses'] }),
  })
}

export function useUpdateCourse(id: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: UpdateCourseRequest) => api<CourseDetail>(`/api/courses/${id}`, { method: 'PUT', json: v }),
    onSuccess: (c) => {
      qc.setQueryData(['courses', 'detail', id], c)
      qc.invalidateQueries({ queryKey: ['courses', 'list'] })
      qc.invalidateQueries({ queryKey: ['outline'] })
    },
  })
}

export function useSetInstructors(id: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (instructors: { userId: number; isPrimary: boolean }[]) =>
      api<CourseDetail>(`/api/courses/${id}/instructors`, { method: 'PUT', json: { instructors } }),
    onSuccess: (c) => {
      qc.setQueryData(['courses', 'detail', id], c)
      qc.invalidateQueries({ queryKey: ['courses', 'list'] })
    },
  })
}

export function useInstructorCandidates() {
  return useQuery({
    queryKey: ['courses', 'instructor-candidates'],
    queryFn: () => api<InstructorDto[]>('/api/courses/instructor-candidates'),
  })
}

// ───── Nội dung phiên bản (FR02-04 → FR02-06) ─────

export function useOutline(vid: number) {
  return useQuery({ queryKey: ['outline', vid], queryFn: () => api<VersionOutline>(`/api/course-versions/${vid}/outline`) })
}

export function useLibraryDocuments(enabled: boolean) {
  return useQuery({
    queryKey: ['library-documents'],
    queryFn: () => api<LibraryDocumentOption[]>('/api/course-versions/library-documents'),
    enabled,
  })
}

/** Mọi thao tác soạn nội dung: gọi API rồi tải lại dàn bài. */
export function useOutlineMutations(vid: number) {
  const qc = useQueryClient()
  const refresh = () => qc.invalidateQueries({ queryKey: ['outline', vid] })
  const useM = <T, R>(fn: (v: T) => Promise<R>) => useMutation({ mutationFn: fn, onSuccess: refresh })
  return {
    updateVersion: useM((v: UpdateVersionRequest) => api<void>(`/api/course-versions/${vid}`, { method: 'PUT', json: v })),
    createModule: useM((title: string) => api<ModuleDto>(`/api/course-versions/${vid}/modules`, { method: 'POST', json: { title } })),
    renameModule: useM(({ id, title }: { id: number; title: string }) => api<void>(`/api/modules/${id}`, { method: 'PUT', json: { title } })),
    deleteModule: useM((id: number) => api<void>(`/api/modules/${id}`, { method: 'DELETE' })),
    moveModule: useM(({ id, direction }: { id: number; direction: 'up' | 'down' }) =>
      api<void>(`/api/modules/${id}/move${qs({ direction })}`, { method: 'POST' })),
    createActivity: useM(({ moduleId, ...v }: SaveActivityRequest & { moduleId: number }) =>
      api<ActivityDto>(`/api/modules/${moduleId}/activities`, { method: 'POST', json: v })),
    updateActivity: useM(({ id, ...v }: SaveActivityRequest & { id: number }) =>
      api<ActivityDto>(`/api/activities/${id}`, { method: 'PUT', json: v })),
    deleteActivity: useM((id: number) => api<void>(`/api/activities/${id}`, { method: 'DELETE' })),
    moveActivity: useM(({ id, direction }: { id: number; direction: 'up' | 'down' }) =>
      api<void>(`/api/activities/${id}/move${qs({ direction })}`, { method: 'POST' })),
  }
}

// ───── Câu hỏi quiz (FR04-08) ─────

export function useQuestions(activityId: number | undefined) {
  return useQuery({
    queryKey: ['questions', activityId],
    queryFn: () => api<QuestionDto[]>(`/api/activities/${activityId}/questions`),
    enabled: !!activityId,
  })
}

export function useQuizSources(excludeActivityId: number, enabled: boolean) {
  return useQuery({
    queryKey: ['quiz-sources', excludeActivityId],
    queryFn: () => api<QuizSource[]>(`/api/quiz-sources${qs({ excludeActivityId })}`),
    enabled,
  })
}

/** Thao tác câu hỏi: tải lại danh sách câu hỏi và dàn bài (số câu hiển thị trên cây). */
export function useQuestionMutations(activityId: number, vid: number) {
  const qc = useQueryClient()
  const refresh = () => {
    qc.invalidateQueries({ queryKey: ['questions', activityId] })
    qc.invalidateQueries({ queryKey: ['outline', vid] })
  }
  const useM = <T, R>(fn: (v: T) => Promise<R>) => useMutation({ mutationFn: fn, onSuccess: refresh })
  return {
    create: useM((v: SaveQuestionRequest) => api<QuestionDto>(`/api/activities/${activityId}/questions`, { method: 'POST', json: v })),
    update: useM(({ id, ...v }: SaveQuestionRequest & { id: number }) => api<QuestionDto>(`/api/questions/${id}`, { method: 'PUT', json: v })),
    remove: useM((id: number) => api<void>(`/api/questions/${id}`, { method: 'DELETE' })),
    move: useM(({ id, direction }: { id: number; direction: 'up' | 'down' }) =>
      api<void>(`/api/questions/${id}/move${qs({ direction })}`, { method: 'POST' })),
    copy: useM((v: { sourceActivityId: number; questionIds?: number[] }) =>
      api<QuestionDto[]>(`/api/activities/${activityId}/questions/copy`, { method: 'POST', json: v })),
  }
}

// ───── Gửi duyệt, duyệt, xuất bản, phiên bản (FR02-07 → FR02-10) ─────

export function useCheckVersion() {
  return useMutation({ mutationFn: (vid: number) => api<CheckResult>(`/api/course-versions/${vid}/check`), meta: { silent: true } })
}

export function useWorkflow(courseId: number) {
  const qc = useQueryClient()
  const refresh = () => {
    qc.invalidateQueries({ queryKey: ['courses'] })
    qc.invalidateQueries({ queryKey: ['outline'] })
    qc.invalidateQueries({ queryKey: ['reviews'] })
    qc.invalidateQueries({ queryKey: ['history', courseId] })
  }
  const useM = <T, R>(fn: (v: T) => Promise<R>, silent = false) =>
    useMutation({ mutationFn: fn, onSuccess: refresh, meta: silent ? { silent: true } : undefined })
  return {
    // Lỗi gửi duyệt (422) được trang tự hiển thị dạng danh sách, không dùng thông báo chung
    submit: useM((vid: number) => api<VersionSummary>(`/api/course-versions/${vid}/submit`, { method: 'POST' }), true),
    returnToDraft: useM(({ vid, note }: { vid: number; note: string }) =>
      api<VersionSummary>(`/api/course-versions/${vid}/return`, { method: 'POST', json: { note } })),
    publishNow: useM((vid: number) => api<VersionSummary>(`/api/course-versions/${vid}/publish-now`, { method: 'POST' }), true),
    publish: useM(({ vid, note }: { vid: number; note?: string }) =>
      api<VersionSummary>(`/api/course-versions/${vid}/publish`, { method: 'POST', json: { note } }), true),
    newVersion: useM((changeNote?: string) =>
      api<VersionSummary>(`/api/courses/${courseId}/versions`, { method: 'POST', json: { changeNote } })),
    archive: useM((reason: string) => api<void>(`/api/courses/${courseId}/archive`, { method: 'POST', json: { reason } })),
    restore: useM(() => api<void>(`/api/courses/${courseId}/restore`, { method: 'POST' })),
  }
}

export function usePendingReviews(enabled = true) {
  return useQuery({ queryKey: ['reviews', 'pending'], queryFn: () => api<PendingReview[]>('/api/reviews/pending'), enabled })
}

export function useCourseHistory(courseId: number) {
  return useQuery({ queryKey: ['history', courseId], queryFn: () => api<HistoryItem[]>(`/api/courses/${courseId}/history`) })
}
