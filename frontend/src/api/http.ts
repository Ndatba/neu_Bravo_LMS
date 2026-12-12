import { getActiveRole } from '../auth/activeRole'

// Gọi API: cùng origin, gửi cookie phiên; mọi yêu cầu thay đổi dữ liệu kèm header X-XSRF-TOKEN (NFR-S08).

export interface ProblemDetails {
  status?: number
  title?: string
  detail?: string
  code?: string
  errors?: Record<string, string[]>
  /** Lỗi cấu hình chi tiết (vd. khi gửi duyệt: CONTENT_INVALID) */
  issues?: { message: string; moduleId?: number | null; activityId?: number | null }[]
}

export class ApiError extends Error {
  status: number
  problem: ProblemDetails
  constructor(status: number, problem: ProblemDetails) {
    // Lỗi kiểm tra dữ liệu của ASP.NET: lấy thông điệp đầu tiên trong `errors`
    const firstFieldError = problem.errors ? Object.values(problem.errors).flat()[0] : undefined
    super(problem.detail || firstFieldError || problem.title || `Lỗi ${status}`)
    this.status = status
    this.problem = problem
  }
}

// Khi máy chủ trả 401 (phiên hết hạn/bị thu hồi), báo cho tầng xác thực để quay về trang đăng nhập
let onUnauthorized: (() => void) | undefined
export function setUnauthorizedHandler(fn: () => void) {
  onUnauthorized = fn
}

/** Tạo chuỗi truy vấn, bỏ qua giá trị rỗng. */
export function qs(params: object): string {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && v !== '') sp.set(k, String(v))
  }
  const s = sp.toString()
  return s ? `?${s}` : ''
}

function readCookie(name: string): string | undefined {
  return document.cookie
    .split('; ')
    .find((c) => c.startsWith(name + '='))
    ?.split('=')[1]
}

/** Đảm bảo đã có cookie XSRF-TOKEN (gọi trước yêu cầu thay đổi dữ liệu đầu tiên). */
export async function ensureCsrf(force = false) {
  if (force || !readCookie('XSRF-TOKEN')) {
    await fetch('/api/auth/csrf', { credentials: 'same-origin' })
  }
}

export async function api<T>(path: string, init: RequestInit & { json?: unknown } = {}, retried = false): Promise<T> {
  const method = (init.method ?? 'GET').toUpperCase()
  const headers = new Headers(init.headers)
  if (init.json !== undefined) headers.set('Content-Type', 'application/json')
  const role = getActiveRole()
  if (role && !path.startsWith('/api/auth/')) headers.set('X-Active-Role', role)
  if (!['GET', 'HEAD', 'OPTIONS'].includes(method)) {
    await ensureCsrf(retried)
    headers.set('X-XSRF-TOKEN', decodeURIComponent(readCookie('XSRF-TOKEN') ?? ''))
  }
  const res = await fetch(path, {
    ...init,
    method,
    headers,
    credentials: 'same-origin',
    body: init.json !== undefined ? JSON.stringify(init.json) : init.body,
  })
  if (res.status === 204) return undefined as T
  const text = await res.text()
  const data = text ? JSON.parse(text) : undefined
  if (!res.ok) {
    const problem: ProblemDetails = data ?? { status: res.status }
    // Cookie token cũ (máy chủ đã khởi động lại với khóa khác) → xin token mới và gửi lại một lần
    if (problem.code === 'ANTIFORGERY' && !retried) return api<T>(path, init, true)
    if (res.status === 401 && !path.startsWith('/api/auth/')) onUnauthorized?.()
    if (res.status === 429) problem.detail ??= 'Bạn thao tác quá nhanh. Vui lòng thử lại sau ít phút.'
    throw new ApiError(res.status, problem)
  }
  return data as T
}

export type FormFields = Record<string, string | number | readonly (string | number)[] | null | undefined>

/**
 * Tải tệp lên kèm tiến độ (fetch chưa báo tiến độ tải lên nên dùng XMLHttpRequest).
 * Trường multipart tên "file"; `fields` là các trường form đi kèm (mảng gửi thành nhiều trường cùng tên).
 * Gửi token CSRF như các yêu cầu khác.
 */
export async function uploadFile<T>(path: string, file: File, onProgress?: (percent: number) => void,
  fields?: FormFields): Promise<T> {
  await ensureCsrf()
  return new Promise<T>((resolve, reject) => {
    const xhr = new XMLHttpRequest()
    xhr.open('POST', path)
    xhr.withCredentials = true
    xhr.setRequestHeader('X-XSRF-TOKEN', decodeURIComponent(readCookie('XSRF-TOKEN') ?? ''))
    const role = getActiveRole()
    if (role) xhr.setRequestHeader('X-Active-Role', role)
    xhr.upload.onprogress = (e) => {
      if (e.lengthComputable) onProgress?.(Math.round((e.loaded / e.total) * 100))
    }
    xhr.onload = () => {
      const data = xhr.responseText ? JSON.parse(xhr.responseText) : undefined
      if (xhr.status >= 200 && xhr.status < 300) resolve(data as T)
      else {
        if (xhr.status === 401) onUnauthorized?.()
        reject(new ApiError(xhr.status, data ?? { status: xhr.status }))
      }
    }
    xhr.onerror = () => reject(new ApiError(0, { detail: 'Mất kết nối khi tải tệp lên.' }))
    const form = new FormData()
    for (const [k, v] of Object.entries(fields ?? {})) {
      if (v === undefined || v === null || v === '') continue
      if (Array.isArray(v)) v.forEach((x) => form.append(k, String(x)))
      else form.append(k, String(v))
    }
    form.append('file', file)
    xhr.send(form)
  })
}
