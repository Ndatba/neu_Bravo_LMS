import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, qs, uploadFile } from './http'
import type {
  DocumentDetail, DocumentHistoryItem, DocumentListItem, Paged, SetDocumentAccessRequest, UpdateDocumentRequest,
} from './types'

// ───── Kho tài liệu (FR02-11 → FR02-16) ─────

export interface DocumentFilter {
  page: number
  pageSize: number
  q?: string
  categoryId?: number
  status?: string
  pendingReview?: boolean
  visibility?: string
  /** Đuôi tệp: pdf, docx, xlsx, pptx. */
  format?: string
  /** Bản đang xử lý: NONE, DRAFT, PENDING, REJECTED. */
  openStatus?: string
}

/** Kho: tài liệu đã công bố mà người dùng được xem (máy chủ lọc theo phạm vi). */
export function useLibrary(f: DocumentFilter) {
  return useQuery({
    queryKey: ['documents', 'library', f],
    queryFn: () => api<Paged<DocumentListItem>>(`/api/documents${qs(f)}`),
    placeholderData: keepPreviousData,
  })
}

/** Quản lý: QLĐT mọi tài liệu, GV tài liệu mình đăng. */
export function useManagedDocuments(f: DocumentFilter, enabled = true) {
  return useQuery({
    queryKey: ['documents', 'manage', f],
    queryFn: () => api<Paged<DocumentListItem>>(`/api/documents/manage${qs(f)}`),
    placeholderData: keepPreviousData,
    enabled,
  })
}

export function useDocument(id: number) {
  return useQuery({ queryKey: ['documents', 'detail', id], queryFn: () => api<DocumentDetail>(`/api/documents/${id}`), retry: false })
}

export function useDocumentHistory(id: number, enabled: boolean) {
  return useQuery({
    queryKey: ['documents', 'history', id],
    queryFn: () => api<DocumentHistoryItem[]>(`/api/documents/${id}/history`),
    enabled,
  })
}

export interface CreateDocumentValues {
  title: string
  description?: string
  keywords?: string
  categoryId: number
  visibility: 'ALL' | 'RESTRICTED'
  departmentIds?: number[]
  roleCodes?: string[]
  changeNote?: string
}

/** Đường dẫn xem trước/tải tệp — máy chủ kiểm tra quyền ở mọi yêu cầu. */
export const documentFileUrl = (id: number, opts: { versionId?: number; download?: boolean } = {}) =>
  `/api/documents/${id}/file${qs(opts)}`

export function useCreateDocument() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: ({ file, values, onProgress }: { file: File; values: CreateDocumentValues; onProgress?: (p: number) => void }) =>
      uploadFile<DocumentDetail>('/api/documents', file, onProgress, {
        Title: values.title,
        Description: values.description,
        Keywords: values.keywords,
        CategoryId: values.categoryId,
        Visibility: values.visibility,
        DepartmentIds: values.visibility === 'RESTRICTED' ? values.departmentIds ?? [] : [],
        RoleCodes: values.visibility === 'RESTRICTED' ? values.roleCodes ?? [] : [],
        ChangeNote: values.changeNote,
      }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['documents'] }),
  })
}

/** Thao tác trên một tài liệu: cập nhật xong thì ghi chi tiết mới vào bộ nhớ đệm và tải lại danh sách. */
export function useDocumentActions(id: number) {
  const qc = useQueryClient()
  const done = (d: DocumentDetail) => {
    qc.setQueryData(['documents', 'detail', id], d)
    qc.invalidateQueries({ queryKey: ['documents', 'library'] })
    qc.invalidateQueries({ queryKey: ['documents', 'manage'] })
    qc.invalidateQueries({ queryKey: ['documents', 'history', id] })
    qc.invalidateQueries({ queryKey: ['library-documents'] })
  }
  const useM = <T,>(fn: (v: T) => Promise<DocumentDetail>) => useMutation({ mutationFn: fn, onSuccess: done })
  const post = (path: string, json?: unknown) => api<DocumentDetail>(`/api/documents/${id}/${path}`, { method: 'POST', json })
  return {
    update: useM((v: UpdateDocumentRequest) => api<DocumentDetail>(`/api/documents/${id}`, { method: 'PUT', json: v })),
    setAccess: useM((v: SetDocumentAccessRequest) => api<DocumentDetail>(`/api/documents/${id}/access`, { method: 'PUT', json: v })),
    uploadVersion: useM(({ file, changeNote, onProgress }: { file: File; changeNote?: string; onProgress?: (p: number) => void }) =>
      uploadFile<DocumentDetail>(`/api/documents/${id}/versions`, file, onProgress, { ChangeNote: changeNote })),
    submit: useM(() => post('submit')),
    publishNow: useM(() => post('publish-now')),
    returnToAuthor: useM((note: string) => post('return', { note })),
    approve: useM((note?: string) => post('approve', { note })),
    unpublish: useM((reason: string) => post('unpublish', { reason })),
    republish: useM(() => post('republish')),
  }
}
