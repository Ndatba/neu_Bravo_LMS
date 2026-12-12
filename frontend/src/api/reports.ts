import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api, ApiError, qs } from './http'
import type {
  BatchReportRow, ClassReportDetail, ClassReportRow, CourseResultDetail, DashboardView, DepartmentReport, DeploymentReport, LearnerRow, Paged, PathReport,
  PrintReport, ResultReport, SelfPacedReport, TrainingProfile, WorkQueue,
} from './types'

/** Bộ lọc báo cáo (FR06-01 → 03). Ngày dạng YYYY-MM-DD theo giờ Việt Nam. */
export interface ReportFilter {
  from?: string
  to?: string
  departmentId?: number
  courseId?: number
  classId?: number
  deliveryMode?: string
  learningPathId?: number
}

export interface ClassReportFilter {
  from?: string
  to?: string
  courseId?: number
  status?: string
  instructorId?: number
}

export interface LearnerFilter {
  page: number
  pageSize: number
  q?: string
  departmentId?: number
  positionId?: number
  from?: string
  to?: string
  /** ANY, NONE (chưa có lượt học), NOT_STARTED, PASSED, FAILED, OVERDUE. */
  has?: string
  /** OVERDUE, TOTAL, NAME. */
  sort?: string
}

const opts = { placeholderData: keepPreviousData, staleTime: 30_000 }

export function useLearnerList(f: LearnerFilter) {
  return useQuery({ queryKey: ['reports', 'learners', f], queryFn: () => api<Paged<LearnerRow>>(`/api/reports/learners${qs(f)}`), ...opts })
}

export function useDashboard(f: ReportFilter) {
  return useQuery({ queryKey: ['reports', 'dashboard', f], queryFn: () => api<DashboardView>(`/api/reports/dashboard${qs(f)}`), ...opts })
}

/** Số việc đang chờ QLĐT xử lý, tính tại thời điểm xem. */
export function useWorkQueue() {
  return useQuery({ queryKey: ['reports', 'work-queue'], queryFn: () => api<WorkQueue>('/api/reports/work-queue') })
}

/** Các đợt giao học, mở đăng ký tạo trong kỳ. */
export function useBatchReport(f: ReportFilter) {
  return useQuery({ queryKey: ['reports', 'batches', f], queryFn: () => api<BatchReportRow[]>(`/api/reports/deployment/batches${qs(f)}`), ...opts })
}

export function useDeploymentReport(f: ReportFilter, enabled = true) {
  return useQuery({
    queryKey: ['reports', 'deployment', f], queryFn: () => api<DeploymentReport>(`/api/reports/deployment${qs(f)}`), enabled, ...opts,
  })
}

export function useResultReport(f: ReportFilter, enabled = true) {
  return useQuery({ queryKey: ['reports', 'results', f], queryFn: () => api<ResultReport>(`/api/reports/results${qs(f)}`), enabled, ...opts })
}

export function useCourseResult(courseId: number | undefined, f: ReportFilter) {
  return useQuery({
    queryKey: ['reports', 'results', 'course', courseId, f],
    queryFn: () => api<CourseResultDetail>(`/api/reports/results/courses/${courseId}${qs(f)}`),
    enabled: !!courseId,
  })
}

export function useDepartmentReport(f: ReportFilter, enabled = true) {
  return useQuery({
    queryKey: ['reports', 'departments', f], queryFn: () => api<DepartmentReport>(`/api/reports/departments${qs(f)}`), enabled, ...opts,
  })
}

export function usePathReport(f: ReportFilter, enabled = true) {
  return useQuery({ queryKey: ['reports', 'paths', f], queryFn: () => api<PathReport>(`/api/reports/paths${qs(f)}`), enabled, ...opts })
}

export function useClassReports(f: ClassReportFilter, enabled = true) {
  return useQuery({
    queryKey: ['reports', 'classes', f], queryFn: () => api<ClassReportRow[]>(`/api/reports/classes${qs(f)}`), enabled, ...opts,
  })
}

/** GV: khóa Self-paced phụ trách nội dung (GV-08). */
export function useSelfPacedReport(f: Pick<ReportFilter, 'from' | 'to'>) {
  return useQuery({ queryKey: ['reports', 'self-paced', f], queryFn: () => api<SelfPacedReport>(`/api/reports/self-paced${qs(f)}`), ...opts })
}

export function useClassReport(classId: number | undefined) {
  return useQuery({
    queryKey: ['reports', 'classes', 'detail', classId],
    queryFn: () => api<ClassReportDetail>(`/api/reports/classes/${classId}`),
    enabled: !!classId,
  })
}

/** Hồ sơ đào tạo: không truyền `userId` = của chính mình (`/api/my/profile`). */
export function useTrainingProfile(userId?: number) {
  return useQuery({
    queryKey: ['reports', 'profile', userId ?? 'me'],
    queryFn: () => api<TrainingProfile>(userId ? `/api/reports/learners/${userId}/profile` : '/api/my/profile'),
  })
}

/** Thông tin bản xuất (mã biểu mẫu, kỳ, phạm vi, số dòng) để xác nhận trước khi tạo tệp; không ghi nhật ký. */
export function useExportPreview(path: string, params: object) {
  return useQuery({
    queryKey: ['reports', 'export-preview', path, params],
    queryFn: () => api<PrintReport>(`${path}${qs({ ...params, format: 'preview' })}`),
    placeholderData: keepPreviousData, staleTime: 0, gcTime: 0, retry: false,
  })
}

/** Dữ liệu đầy đủ đã định dạng để in PDF (có ghi nhật ký xuất). */
export const fetchPrintReport = (path: string, params: object) => api<PrintReport>(`${path}${qs({ ...params, format: 'pdf' })}`)

/**
 * Tải tệp XLSX từ API (GET, gửi cookie phiên). Lỗi máy chủ trả ProblemDetails → ném ApiError để hiển thị thông báo.
 * Tên tệp lấy từ Content-Disposition.
 */
export async function downloadReport(path: string, params: object = {}) {
  const res = await fetch(`${path}${qs(params)}`, { credentials: 'same-origin' })
  if (!res.ok) {
    const text = await res.text()
    throw new ApiError(res.status, text ? JSON.parse(text) : { status: res.status })
  }
  const blob = await res.blob()
  const cd = res.headers.get('Content-Disposition') ?? ''
  const name = /filename\*=UTF-8''([^;]+)/i.exec(cd)?.[1] ?? /filename="?([^";]+)"?/i.exec(cd)?.[1] ?? 'bao-cao.xlsx'
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = decodeURIComponent(name)
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}
