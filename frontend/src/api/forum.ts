import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs } from './http'
import type { BoardSettingsRequest, ForumBoard, Paged, TopicDetail, TopicListItem } from './types'

// Diễn đàn khóa/lớp (F05). Bài viết là văn bản thuần: hiển thị bằng React (tự mã hóa HTML — NFR-S06), không dùng innerHTML.

export interface BoardKey {
  courseId: number
  classId?: number | null
}

/** Đường dẫn trang diễn đàn trên giao diện. */
export const boardPath = (b: BoardKey) =>
  b.classId ? `/forum/courses/${b.courseId}/classes/${b.classId}` : `/forum/courses/${b.courseId}`

export const attachmentUrl = (postId: number) => `/api/forum/posts/${postId}/attachment`

export function useForumBoards(keyword: string, all: boolean) {
  return useQuery({
    queryKey: ['forum', 'boards', keyword, all],
    queryFn: () => api<ForumBoard[]>(`/api/forum/boards${qs({ keyword, all: all || undefined })}`),
    placeholderData: keepPreviousData,
  })
}

export function useForumBoard(b: BoardKey, enabled = true) {
  return useQuery({
    queryKey: ['forum', 'board', b.courseId, b.classId ?? null],
    queryFn: () => api<ForumBoard>(`/api/forum/board${qs({ courseId: b.courseId, classId: b.classId })}`),
    enabled,
    retry: false,
  })
}

export function useBoardSettings() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (req: BoardSettingsRequest) => api<ForumBoard>('/api/forum/board', { method: 'PUT', json: req }),
    onSuccess: (d) => {
      qc.setQueryData(['forum', 'board', d.courseId, d.classId ?? null], d)
      qc.invalidateQueries({ queryKey: ['forum', 'boards'] })
      qc.invalidateQueries({ queryKey: ['forum', 'topic'] })
    },
  })
}

export interface TopicFilter {
  keyword?: string
  filter?: string
  page: number
  pageSize: number
}

export function useTopics(b: BoardKey, f: TopicFilter, enabled = true) {
  return useQuery({
    queryKey: ['forum', 'topics', b.courseId, b.classId ?? null, f],
    queryFn: () => api<Paged<TopicListItem>>(`/api/forum/topics${qs({ courseId: b.courseId, classId: b.classId, ...f })}`),
    placeholderData: keepPreviousData,
    enabled,
  })
}

export function useTopic(id: number) {
  return useQuery({ queryKey: ['forum', 'topic', id], queryFn: () => api<TopicDetail>(`/api/forum/topics/${id}`), retry: false })
}

/** Bài viết gửi dạng multipart: văn bản + tối đa một tệp (PL-07). */
export interface PostInput {
  title?: string
  content: string
  file?: File | null
  removeAttachment?: boolean
}

function toForm(fields: Record<string, string | number | boolean | null | undefined>, file?: File | null) {
  const fd = new FormData()
  for (const [k, v] of Object.entries(fields)) if (v !== undefined && v !== null) fd.append(k, String(v))
  if (file) fd.append('file', file)
  return fd
}

/** Mọi thao tác trả lại chủ đề đầy đủ: cập nhật bộ nhớ đệm và làm mới danh sách. */
function useTopicMutation<V>(fn: (v: V) => Promise<TopicDetail>) {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: (d) => {
      qc.setQueryData(['forum', 'topic', d.topic.postId], d)
      qc.invalidateQueries({ queryKey: ['forum', 'topics'] })
      qc.invalidateQueries({ queryKey: ['forum', 'boards'] })
    },
  })
}

export const useCreateTopic = (b: BoardKey) =>
  useTopicMutation((v: PostInput) =>
    api<TopicDetail>('/api/forum/topics', {
      method: 'POST',
      body: toForm({ courseId: b.courseId, classId: b.classId, title: v.title, content: v.content }, v.file),
    }))

export const useReply = (topicId: number) =>
  useTopicMutation((v: PostInput) =>
    api<TopicDetail>(`/api/forum/topics/${topicId}/replies`, { method: 'POST', body: toForm({ content: v.content }, v.file) }))

export const useEditPost = () =>
  useTopicMutation(({ postId, ...v }: PostInput & { postId: number }) =>
    api<TopicDetail>(`/api/forum/posts/${postId}`, {
      method: 'PUT',
      body: toForm({ title: v.title, content: v.content, removeAttachment: v.removeAttachment || undefined }, v.file),
    }))

export const useAccept = (topicId: number) =>
  useTopicMutation((replyId: number | null) =>
    api<TopicDetail>(`/api/forum/topics/${topicId}/accept`, { method: 'PUT', json: { replyId } }))

export const usePin = (topicId: number) =>
  useTopicMutation((pinned: boolean) => api<TopicDetail>(`/api/forum/topics/${topicId}/pin`, { method: 'PUT', json: { pinned } }))

export const useHidePost = () =>
  useTopicMutation(({ postId, reason }: { postId: number; reason: string }) =>
    api<TopicDetail>(`/api/forum/posts/${postId}/hide`, { method: 'POST', json: { reason } }))

export const useUnhidePost = () =>
  useTopicMutation((postId: number) => api<TopicDetail>(`/api/forum/posts/${postId}/unhide`, { method: 'POST' }))
