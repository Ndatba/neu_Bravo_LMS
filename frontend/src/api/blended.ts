import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type { AttendanceItem, ClassTracking, PathProgressView, ScheduleEvent, SessionAttendanceView } from './types'

// ───── Lịch học / lịch dạy (FR04-06, FR04-14) ─────

/** Lịch trong khoảng ngày (giờ VN, YYYY-MM-DD). `all` = QLĐT xem mọi lớp. */
export function useSchedule(from: string, to: string, all = false) {
  return useQuery({
    queryKey: ['schedule', from, to, all],
    queryFn: () => api<ScheduleEvent[]>(`/api/schedule${qs({ from, to, all: all || undefined })}`),
    placeholderData: keepPreviousData,
  })
}

// ───── Điểm danh (FR04-15) ─────

export function useAttendance(classId: number, sessionId?: number) {
  return useQuery({
    queryKey: ['classes', 'attendance', classId, sessionId],
    queryFn: () => api<SessionAttendanceView>(`/api/classes/${classId}/sessions/${sessionId}/attendance`),
    enabled: !!sessionId,
  })
}

export function useSaveAttendance(classId: number, sessionId: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (items: AttendanceItem[]) =>
      api<SessionAttendanceView>(`/api/classes/${classId}/sessions/${sessionId}/attendance`, { method: 'PUT', json: { items } }),
    onSuccess: (d) => {
      qc.setQueryData(['classes', 'attendance', classId, sessionId], d)
      qc.invalidateQueries({ queryKey: ['classes', 'detail', classId] })
      qc.invalidateQueries({ queryKey: ['classes', 'tracking', classId] })
      qc.invalidateQueries({ queryKey: ['classes', 'history', classId] })
    },
  })
}

// ───── Theo dõi lớp, chốt kết quả (FR04-16, FR04-19) ─────

export function useClassTracking(classId: number, enabled = true) {
  return useQuery({
    queryKey: ['classes', 'tracking', classId],
    queryFn: () => api<ClassTracking>(`/api/classes/${classId}/tracking`),
    enabled,
  })
}

export function useFinalizeClass(classId: number) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: () => api<ClassTracking>(`/api/classes/${classId}/finalize`, { method: 'POST' }),
    onSuccess: (d) => {
      qc.setQueryData(['classes', 'tracking', classId], d)
      qc.invalidateQueries({ queryKey: ['classes', 'history', classId] })
      qc.invalidateQueries({ queryKey: ['enrollments'] })
    },
  })
}

// ───── Tiến độ chương trình (FR04-20) ─────

export function usePathProgress(pathId: number, enabled = true) {
  return useQuery({
    queryKey: ['paths', 'progress', pathId],
    queryFn: () => api<PathProgressView>(`/api/learning-paths/${pathId}/progress`),
    enabled,
  })
}
