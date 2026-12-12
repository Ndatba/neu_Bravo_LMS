import { request, type APIRequestContext } from '@playwright/test'
import { pdf, video, VIDEO_SECONDS, type Tep } from './tep'

// Chuẩn bị dữ liệu qua API để mỗi kịch bản chỉ bấm trên giao diện phần quy trình nó kiểm tra.
// Mỗi kịch bản tự tạo tài khoản, khóa, lớp có mã riêng → chạy song song, chạy lại nhiều lần trên cùng CSDL đều được.

/** Mật khẩu dữ liệu mẫu (DevSeeder.DemoPassword); tài khoản kịch bản tạo ra cũng dùng chung. */
export const PASSWORD = 'Bravo@2027'

export interface TaiKhoan { userId: number; username: string; fullName: string }
export interface Khoa { courseId: number; versionId: number; code: string; name: string; activities: Record<string, number> }
export interface Lop { classId: number; code: string; name: string }

let seq = 0
/** Đuôi không trùng giữa các lần chạy và các tiến trình. */
export const uid = () => `${Date.now().toString(36)}${process.pid.toString(36)}${(seq++).toString(36)}`.toUpperCase()

/** Ngày theo giờ Việt Nam, dạng YYYY-MM-DD. */
export const ngayVN = (offsetDays = 0) =>
  new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Ho_Chi_Minh' }).format(Date.now() + offsetDays * 86_400_000)

export class Api {
  private constructor(private readonly ctx: APIRequestContext) {}

  static async login(baseURL: string, username: string): Promise<Api> {
    const api = new Api(await request.newContext({ baseURL }))
    await api.ctx.get('/api/auth/csrf')
    await api.send('POST', '/api/auth/login', { username, password: PASSWORD })
    return api
  }

  dispose() { return this.ctx.dispose() }

  private async token() {
    const { cookies } = await this.ctx.storageState()
    return decodeURIComponent(cookies.find((c) => c.name === 'XSRF-TOKEN')?.value ?? '')
  }

  async get<T>(url: string): Promise<T> {
    const res = await this.ctx.get(url)
    if (!res.ok()) throw new Error(`GET ${url}: ${res.status()} ${await res.text()}`)
    return res.json() as Promise<T>
  }

  async send<T = unknown>(method: 'POST' | 'PUT', url: string, data: unknown = {}): Promise<T> {
    const res = await this.ctx.fetch(url, { method, data, headers: { 'X-XSRF-TOKEN': await this.token() } })
    const text = await res.text()
    if (!res.ok()) throw new Error(`${method} ${url}: ${res.status()} ${text}`)
    return (text ? JSON.parse(text) : undefined) as T
  }

  async upload<T>(url: string, file: Tep): Promise<T> {
    const res = await this.ctx.post(url, { multipart: { file }, headers: { 'X-XSRF-TOKEN': await this.token() } })
    if (!res.ok()) throw new Error(`POST ${url}: ${res.status()} ${await res.text()}`)
    return res.json() as Promise<T>
  }
}

/** Dựng dữ liệu bằng tài khoản mẫu `admin` và `qldt`. */
export class DuLieu {
  constructor(private readonly admin: Api, private readonly qldt: Api) {}

  async taiKhoan(role: 'EMP' | 'INS', ten: string): Promise<TaiKhoan> {
    const id = uid()
    const departments = await this.admin.get<{ departmentId: number; code: string }[]>('/api/org/departments')
    return this.admin.send<TaiKhoan>('POST', '/api/admin/users', {
      employeeCode: `E${id}`.slice(0, 20), username: `e2e.${id.toLowerCase()}`, fullName: `${ten} ${id}`, email: `${id.toLowerCase()}@bravo.test`,
      departmentId: departments.find((d) => d.code === 'PTK')!.departmentId, roles: [role], initialPassword: PASSWORD,
    })
  }

  /** Khóa đã xuất bản với một chương; `activities` tạo lần lượt, khóa của đối tượng trả về là tiêu đề hoạt động. */
  async khoaXuatBan(mode: 'SELF_PACED' | 'BLENDED', ten: string, gv: TaiKhoan, activities: HoatDong[]): Promise<Khoa> {
    const code = `E2E-${uid()}`
    const categories = await this.qldt.get<{ categoryId: number; categoryType: string }[]>('/api/categories?type=COURSE')
    const c = await this.qldt.send<{ courseId: number; versions: { courseVersionId: number }[] }>('POST', '/api/courses', {
      code, name: `${ten} ${code}`, categoryId: categories[0].categoryId, deliveryMode: mode, estimatedHours: 1, defaultCompletionDays: 30,
    })
    const vid = c.versions[0].courseVersionId
    await this.qldt.send('PUT', `/api/courses/${c.courseId}/instructors`, { instructors: [{ userId: gv.userId, isPrimary: true }] })
    const m = await this.qldt.send<{ moduleId: number }>('POST', `/api/course-versions/${vid}/modules`, { title: 'Chương mở đầu' })
    const ids: Record<string, number> = {}
    for (const a of activities) {
      const { sau, tep, cauHoi, ...body } = a
      const contentPath = tep && (await this.qldt.upload<{ relativePath: string }>(
        `/api/course-versions/${vid}/files?kind=${a.activityType === 'VIDEO' ? 'video' : 'document'}`, tep)).relativePath
      const saved = await this.qldt.send<{ activityId: number }>('POST', `/api/modules/${m.moduleId}/activities`,
        { isRequired: true, ...body, contentPath, prerequisiteActivityId: sau ? ids[sau] : null })
      ids[a.title] = saved.activityId
      for (const q of cauHoi ?? []) await this.qldt.send('POST', `/api/activities/${saved.activityId}/questions`, q)
    }
    await this.qldt.send('POST', `/api/course-versions/${vid}/submit`)
    await this.qldt.send('POST', `/api/course-versions/${vid}/publish`)
    return { courseId: c.courseId, versionId: vid, code, name: `${ten} ${code}`, activities: ids }
  }

  /** Lớp đã lập lịch với một buổi học; giờ theo giờ Việt Nam. */
  async lop(khoa: Khoa, gv: TaiKhoan, sessionActivity: string, o: { ngay: string; tu: string; den: string; capacity?: number }): Promise<Lop> {
    const code = `L-${uid()}`
    const k = await this.qldt.send<Lop>('POST', '/api/classes', {
      courseVersionId: khoa.versionId, code, name: `Lớp ${code}`, startDate: o.ngay, endDate: o.ngay, capacity: o.capacity ?? null, forumEnabled: true,
    })
    await this.qldt.send('PUT', `/api/classes/${k.classId}/instructors`, { instructors: [{ userId: gv.userId, isPrimary: true }] })
    await this.qldt.send('POST', `/api/classes/${k.classId}/sessions`, {
      activityId: khoa.activities[sessionActivity], instructorId: gv.userId,
      startTime: new Date(`${o.ngay}T${o.tu}:00+07:00`).toISOString(), endTime: new Date(`${o.ngay}T${o.den}:00+07:00`).toISOString(),
      location: 'Phòng 301',
    })
    return { classId: k.classId, code, name: `Lớp ${code}` }
  }

  giao(content: { courseId?: number; classId?: number }, users: TaiKhoan[]) {
    return this.qldt.send('POST', '/api/assignments', { ...content, targetType: 'USER', targetIds: users.map((u) => u.userId) })
  }

  moDangKy(content: { courseId?: number; classId?: number }) {
    return this.qldt.send('POST', '/api/assignments/open', { ...content, targetType: 'ALL' })
  }
}

export interface CauHoi { questionType: 'SINGLE' | 'MULTIPLE' | 'TRUE_FALSE'; content: string; options: { key: string; text: string; isCorrect: boolean }[] }

export interface HoatDong {
  title: string
  activityType: 'VIDEO' | 'DOCUMENT' | 'QUIZ' | 'ASSIGNMENT' | 'SESSION'
  /** Tiêu đề hoạt động tiên quyết. */
  sau?: string
  tep?: Tep
  cauHoi?: CauHoi[]
  [field: string]: unknown
}

const option = (text: string, isCorrect = false) => ({ key: '', text, isCorrect })

export const CAU_HOI: CauHoi[] = [
  { questionType: 'SINGLE', content: 'Phân hệ nào quản lý nhập xuất tồn?', options: [option('Kho', true), option('Nhân sự'), option('Công nợ')] },
  { questionType: 'TRUE_FALSE', content: 'Chứng từ đã khóa sổ vẫn sửa tự do được.', options: [option('Đúng'), option('Sai', true)] },
  { questionType: 'MULTIPLE', content: 'Phân hệ nào thuộc nhóm kế toán?', options: [option('Tổng hợp', true), option('Công nợ', true), option('Tuyển dụng')] },
]

export const VIDEO = (title: string): HoatDong => ({
  title, activityType: 'VIDEO', tep: video(), videoDurationSec: VIDEO_SECONDS, minWatchPercent: 80,
})
export const TAI_LIEU = (title: string): HoatDong => ({ title, activityType: 'DOCUMENT', tep: pdf('tai-lieu.pdf'), requireReadConfirm: true })
export const QUIZ = (title: string, sau?: string): HoatDong => ({
  title, activityType: 'QUIZ', sau, passScore: 80, maxAttempts: 3, timeLimitMinutes: 10, cauHoi: CAU_HOI,
})
export const BUOI_HOC = (title: string): HoatDong => ({ title, activityType: 'SESSION', requireAttendance: true })
export const BAI_TAP = (title: string): HoatDong => ({
  title, activityType: 'ASSIGNMENT', instructions: 'Nộp tệp PDF kết quả thực hành.', passScore: 70, allowResubmit: true,
})
