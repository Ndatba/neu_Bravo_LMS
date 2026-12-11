import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type {
  ActivityState, AnswerInput, AssignmentOverview, AttemptView, GradeRequest, GradingRow, QuizOverview, SaveAnswersResult, CatalogDetail, CatalogItem, HeartbeatRequest, LearnView, MyCourseItem, MyTasks, Paged, RegisterRequest, RegisterResult,
} from './types'

// ───── Khám phá và đăng ký (FR03-06 → FR03-08) ─────

export interface CatalogFilter {
  page: number
  pageSize: number
  q?: string
  categoryId?: number
  mode?: string
  openOnly?: boolean
}

export function useCatalog(f: CatalogFilter) {
  return useQuery({
    queryKey: ['catalog', 'list', f],
    queryFn: () => api<Paged<CatalogItem>>(`/api/catalog${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function useCatalogCourse(courseId?: number) {
  return useQuery({
    queryKey: ['catalog', 'detail', courseId],
    queryFn: () => api<CatalogDetail>(`/api/catalog/${courseId}`),
    enabled: !!courseId,
    retry: false,
  })
}

export function useRegister() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: RegisterRequest) => api<RegisterResult>('/api/catalog/register', { method: 'POST', json: v }),
    // Lỗi (lớp đầy, đã ghi danh…) hiển thị ngay trong hộp đăng ký
    meta: { silent: true },
    onSettled: () => {
      qc.invalidateQueries({ queryKey: ['catalog'] })
      qc.invalidateQueries({ queryKey: ['my'] })
    },
  })
}

// ───── Không gian học tập (FR04-01, FR03-12) ─────

export interface MyCoursesFilter {
  status?: string
  mode?: string
  source?: string
  q?: string
}

export function useMyCourses(f: MyCoursesFilter) {
  return useQuery({
    queryKey: ['my', 'courses', f],
    queryFn: () => api<MyCourseItem[]>(`/api/my/courses${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function useMyTasks() {
  return useQuery({ queryKey: ['my', 'tasks'], queryFn: () => api<MyTasks>('/api/my/tasks') })
}

// ───── Trang học (FR04-02 → FR04-05) ─────

export function useLearn(enrollmentId: number) {
  return useQuery({
    queryKey: ['learn', enrollmentId],
    queryFn: () => api<LearnView>(`/api/learn/${enrollmentId}`),
    retry: false,
  })
}

const base = (e: number, a: number) => `/api/learn/${e}/activities/${a}`

export const learnApi = {
  open: (e: number, a: number) => api<ActivityState>(`${base(e, a)}/open`, { method: 'POST' }),
  heartbeat: (e: number, a: number, v: HeartbeatRequest) => api<ActivityState>(`${base(e, a)}/heartbeat`, { method: 'POST', json: v }),
  confirmRead: (e: number, a: number) => api<ActivityState>(`${base(e, a)}/confirm-read`, { method: 'POST' }),
}

/** Gộp trạng thái mới của một hoạt động vào dữ liệu trang học đang lưu đệm (không phải tải lại cả trang). */
export function useApplyActivityState(enrollmentId: number) {
  const qc = useQueryClient()
  return (s: ActivityState) => {
    const prev = qc.getQueryData<LearnView>(['learn', enrollmentId])
    const wasCompleted = prev?.modules.flatMap((m) => m.activities).find((a) => a.activityId === s.activityId)?.progress.status === 'COMPLETED'
    qc.setQueryData<LearnView>(['learn', enrollmentId], (v) => v && {
      ...v,
      enrollment: { ...v.enrollment, status: s.enrollmentStatus, progressPercent: s.enrollmentProgress },
      modules: v.modules.map((m) => ({
        ...m,
        activities: m.activities.map((a) => (a.activityId === s.activityId ? { ...a, progress: s.progress } : a)),
      })),
    })
    // Vừa hoàn thành: có thể mở khóa hoạt động khác, đổi số liệu tổng → tải lại toàn bộ
    if ((s.activityCompleted && !wasCompleted) || s.courseCompleted) qc.invalidateQueries({ queryKey: ['learn', enrollmentId] })
    if (s.activityCompleted && !wasCompleted) qc.invalidateQueries({ queryKey: ['my'] })
  }
}

// ───── Bài kiểm tra (FR04-10, FR04-11) ─────

export function useQuiz(enrollmentId: number, activityId: number) {
  return useQuery({
    queryKey: ['learn', enrollmentId, 'quiz', activityId],
    queryFn: () => api<QuizOverview>(`${base(enrollmentId, activityId)}/quiz`),
  })
}

export function useAttempt(attemptId?: number) {
  return useQuery({
    queryKey: ['attempt', attemptId],
    queryFn: () => api<AttemptView>(`/api/learn/attempts/${attemptId}`),
    enabled: !!attemptId,
    retry: false,
    refetchOnWindowFocus: false,
  })
}

export const quizApi = {
  start: (e: number, a: number) => api<AttemptView>(`${base(e, a)}/quiz/attempts`, { method: 'POST' }),
  save: (attemptId: number, answers: AnswerInput[]) =>
    api<SaveAnswersResult>(`/api/learn/attempts/${attemptId}/answers`, { method: 'PUT', json: { answers } }),
  submit: (attemptId: number, answers: AnswerInput[]) =>
    api<AttemptView>(`/api/learn/attempts/${attemptId}/submit`, { method: 'POST', json: { answers } }),
}

// ───── Bài tập (FR04-12) ─────

export function useAssignment(enrollmentId: number, activityId: number) {
  return useQuery({
    queryKey: ['learn', enrollmentId, 'assignment', activityId],
    queryFn: () => api<AssignmentOverview>(`${base(enrollmentId, activityId)}/submissions`),
  })
}

export function useSubmitAssignment(enrollmentId: number, activityId: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (file: File) => {
      const body = new FormData()
      body.append('file', file)
      return api<AssignmentOverview>(`${base(enrollmentId, activityId)}/submissions`, { method: 'POST', body })
    },
    onSuccess: (data) => {
      qc.setQueryData(['learn', enrollmentId, 'assignment', activityId], data)
      qc.invalidateQueries({ queryKey: ['learn', enrollmentId], exact: true })
    },
  })
}

export const submissionFileUrl = (submissionId: number) => `/api/learn/submissions/${submissionId}/file`

// ───── Chấm bài (FR04-13) ─────

export interface GradingFilter {
  page: number
  pageSize: number
  status?: string
  courseId?: number
  classId?: number
  keyword?: string
}

export function useGrading(f: GradingFilter) {
  return useQuery({
    queryKey: ['grading', f],
    queryFn: () => api<Paged<GradingRow>>(`/api/grading/submissions${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

export function useGrade() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ id, ...v }: GradeRequest & { id: number }) =>
      api<GradingRow>(`/api/grading/submissions/${id}/grade`, { method: 'PUT', json: v }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['grading'] }),
  })
}

export const gradingFileUrl = (submissionId: number) => `/api/grading/submissions/${submissionId}/file`
