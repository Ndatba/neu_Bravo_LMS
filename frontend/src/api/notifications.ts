import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type { NotificationPage } from './types'

/** Số chưa đọc cho chuông: gọi lại mỗi 60 giây (kế hoạch S3), và khi quay lại tab. */
export function useUnreadCount(enabled: boolean) {
  return useQuery({
    queryKey: ['notifications', 'unread'],
    queryFn: () => api<{ count: number }>('/api/notifications/unread-count'),
    refetchInterval: 60_000,
    enabled,
  })
}

export function useNotifications(f: { page: number; pageSize: number; unreadOnly?: boolean }, enabled = true) {
  return useQuery({
    queryKey: ['notifications', 'list', f],
    queryFn: () => api<NotificationPage>(`/api/notifications${qs(f)}`),
    enabled,
  })
}

export function useMarkRead() {
  const qc = useQueryClient()
  const refresh = () => qc.invalidateQueries({ queryKey: ['notifications'] })
  return {
    one: useMutation({ mutationFn: (id: number) => api<void>(`/api/notifications/${id}/read`, { method: 'POST' }), onSuccess: refresh }),
    all: useMutation({ mutationFn: () => api<void>('/api/notifications/read-all', { method: 'POST' }), onSuccess: refresh }),
  }
}
