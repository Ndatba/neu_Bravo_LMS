import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type {
  ActivityState, CatalogDetail, CatalogItem, HeartbeatRequest, LearnView, MyCourseItem, MyTasks, Paged, RegisterRequest, RegisterResult,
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
