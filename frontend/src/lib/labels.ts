/** Năm sắc thái của nhãn trạng thái (design.md 8.15): trung tính, thông tin, đạt, cần xử lý, không đạt. */
export type Tone = 'default' | 'processing' | 'success' | 'warning' | 'error'
export type StatusMap = Record<string, [label: string, tone: Tone]>

// Nhãn tiếng Việt cho mã thao tác trong AuditLogs. Mã chưa có nhãn hiển thị nguyên mã.
export const AUDIT_ACTIONS: Record<string, string> = {
  SEED: 'Khởi tạo dữ liệu mẫu',
  LOGIN: 'Đăng nhập',
  LOGIN_FAILED: 'Đăng nhập sai',
  LOGIN_LOCKOUT: 'Khóa tạm do đăng nhập sai',
  PROFILE_UPDATE: 'Cập nhật hồ sơ',
  PASSWORD_CHANGE: 'Đổi mật khẩu',
  PASSWORD_RESET: 'QTH đặt lại mật khẩu',
  USER_CREATE: 'Tạo tài khoản',
  USER_UPDATE: 'Sửa tài khoản',
  USER_LOCK: 'Khóa tài khoản',
  USER_UNLOCK: 'Mở khóa tài khoản',
  ROLE_GRANT: 'Gán vai trò',
  ROLE_REVOKE: 'Thu hồi vai trò',
  DEPARTMENT_CREATE: 'Tạo phòng ban',
  DEPARTMENT_UPDATE: 'Sửa phòng ban',
  DEPARTMENT_DEACTIVATE: 'Ngừng sử dụng phòng ban',
  POSITION_CREATE: 'Tạo chức danh',
  POSITION_UPDATE: 'Sửa chức danh',
  REPORT_EXPORT: 'Xuất báo cáo',
}

export const ENTITY_TYPES: Record<string, string> = {
  User: 'Tài khoản',
  Department: 'Phòng ban',
  Position: 'Chức danh',
  Database: 'Cơ sở dữ liệu',
  Report: 'Báo cáo',
}

export const PASSWORD_HINT = 'Tối thiểu 8 ký tự, có cả chữ và số, không chứa tên đăng nhập.'

export const ACTIVITY_TYPES: Record<string, string> = {
  VIDEO: 'Video',
  DOCUMENT: 'Tài liệu',
  QUIZ: 'Bài kiểm tra (quiz)',
  ASSIGNMENT: 'Bài tập',
  SESSION: 'Buổi học',
}

export const VERSION_STATUS: StatusMap = {
  DRAFT: ['Nháp', 'default'],
  PENDING: ['Chờ duyệt', 'warning'],
  PUBLISHED: ['Đã xuất bản', 'success'],
  ARCHIVED: ['Lưu trữ', 'default'],
}

export const DELIVERY_OPTIONS = [
  { value: 'SELF_PACED', label: 'Tự học trực tuyến' },
  { value: 'BLENDED', label: 'Học kết hợp' },
]
export const DELIVERY_HINT = 'Tự học trực tuyến: học theo tiến độ riêng. Học kết hợp: học theo lớp, có buổi học với giảng viên.'
/** Hình thức học viết bằng chữ thường, không dùng nhãn màu. */
export const deliveryMode = (code?: string | null) => DELIVERY_OPTIONS.find((o) => o.value === code)?.label ?? code ?? '—'

/** Courses.Status */
export const COURSE_STATUS: StatusMap = {
  ACTIVE: ['Hoạt động', 'success'],
  ARCHIVED: ['Ngừng hoạt động', 'default'],
}

/** Users.Status */
export const ACCOUNT_STATUS: StatusMap = {
  ACTIVE: ['Đang hoạt động', 'success'],
  LOCKED: ['Đã khóa', 'error'],
}

/** Cờ IsActive của phòng ban, chức danh, danh mục. */
export const USAGE_STATUS: StatusMap = {
  true: ['Đang sử dụng', 'success'],
  false: ['Ngừng sử dụng', 'default'],
}

/** Kết quả cuối cùng của ghi danh, lần làm quiz, bài tập. */
export const RESULT_STATUS: StatusMap = {
  PASSED: ['Đạt', 'success'],
  FAILED: ['Không đạt', 'error'],
}

Object.assign(AUDIT_ACTIONS, {
  CATEGORY_CREATE: 'Tạo danh mục',
  CATEGORY_UPDATE: 'Sửa danh mục',
  COURSE_CREATE: 'Tạo khóa học',
  COURSE_UPDATE: 'Sửa khóa học',
  INSTRUCTOR_ASSIGN: 'Phân công giảng viên',
  INSTRUCTOR_UNASSIGN: 'Bỏ phân công giảng viên',
})
Object.assign(ENTITY_TYPES, { Category: 'Danh mục', Course: 'Khóa học' })

Object.assign(AUDIT_ACTIONS, {
  VERSION_CREATE: 'Tạo phiên bản',
  VERSION_SUBMIT: 'Gửi duyệt',
  VERSION_RETURN: 'Yêu cầu chỉnh sửa',
  VERSION_PUBLISH: 'Xuất bản',
  VERSION_ARCHIVE: 'Lưu trữ phiên bản',
  COURSE_ARCHIVE: 'Ngừng hoạt động khóa học',
  COURSE_RESTORE: 'Khôi phục khóa học',
})
Object.assign(ENTITY_TYPES, { CourseVersion: 'Phiên bản khóa' })

export const QUESTION_TYPES: Record<string, string> = {
  SINGLE: 'Một đáp án',
  MULTIPLE: 'Nhiều đáp án',
  TRUE_FALSE: 'Đúng/Sai',
}

// ───── Kho tài liệu (Sprint 4) ─────

/** Trạng thái tài liệu (Documents.Status) — dùng chữ "công bố" thay cho "xuất bản" của khóa học. */
export const DOCUMENT_STATUS: StatusMap = {
  DRAFT: ['Nháp', 'default'],
  PENDING: ['Chờ duyệt', 'warning'],
  PUBLISHED: ['Đã công bố', 'success'],
  UNPUBLISHED: ['Ngừng công bố', 'default'],
}

/** Trạng thái phiên bản tài liệu (DocumentVersions.Status). */
export const DOCUMENT_VERSION_STATUS: StatusMap = {
  DRAFT: ['Nháp', 'default'],
  PENDING: ['Chờ duyệt', 'warning'],
  APPROVED: ['Đã duyệt', 'success'],
  REJECTED: ['Yêu cầu sửa', 'error'],
}

export const VISIBILITY_LABELS: Record<string, string> = {
  ALL: 'Toàn nội bộ',
  RESTRICTED: 'Giới hạn theo phòng ban, vai trò',
}

/** Dung lượng tệp dễ đọc. */
export function fmtSize(bytes?: number | null) {
  if (bytes == null) return ''
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`
}

Object.assign(AUDIT_ACTIONS, {
  DOC_CREATE: 'Đăng tài liệu',
  DOC_UPDATE: 'Sửa thông tin tài liệu',
  DOC_ACCESS: 'Đổi phạm vi truy cập',
  DOC_VERSION_UPLOAD: 'Tải phiên bản mới',
  DOC_VERSION_REPLACE: 'Thay tệp phiên bản',
  DOC_SUBMIT: 'Gửi duyệt tài liệu',
  DOC_RETURN: 'Yêu cầu sửa tài liệu',
  DOC_APPROVE: 'Duyệt phiên bản tài liệu',
  DOC_PUBLISH: 'Công bố tài liệu',
  DOC_UNPUBLISH: 'Ngừng công bố tài liệu',
})
Object.assign(ENTITY_TYPES, { Document: 'Tài liệu' })

// ───── Chương trình và lớp (Sprint 5) ─────

export const PATH_STATUS: StatusMap = {
  DRAFT: ['Nháp', 'default'],
  ACTIVE: ['Đang áp dụng', 'success'],
  ARCHIVED: ['Ngừng áp dụng', 'default'],
}

export const CLASS_STATUS: StatusMap = {
  DRAFT: ['Nháp – chưa đủ lịch', 'default'],
  SCHEDULED: ['Đã lập lịch', 'processing'],
  IN_PROGRESS: ['Đang diễn ra', 'processing'],
  COMPLETED: ['Đã kết thúc', 'default'],
  CANCELLED: ['Đã hủy', 'default'],
}

export const SESSION_STATUS: StatusMap = {
  PLANNED: ['Dự kiến', 'default'],
  DONE: ['Đã diễn ra', 'success'],
  CANCELLED: ['Đã hủy', 'default'],
}

Object.assign(AUDIT_ACTIONS, {
  PATH_CREATE: 'Tạo chương trình',
  PATH_UPDATE: 'Sửa thông tin chương trình',
  PATH_COURSES: 'Cập nhật khóa trong chương trình',
  PATH_ACTIVATE: 'Áp dụng chương trình',
  PATH_ARCHIVE: 'Ngừng áp dụng chương trình',
  PATH_RESTORE: 'Áp dụng lại chương trình',
  CLASS_CREATE: 'Tạo lớp',
  CLASS_UPDATE: 'Sửa thông tin lớp',
  CLASS_SCHEDULED: 'Lớp đủ lịch – Đã lập lịch',
  CLASS_UNSCHEDULED: 'Lớp thiếu lịch – về Nháp',
  CLASS_COMPLETE: 'Kết thúc lớp',
  CLASS_CANCEL: 'Hủy lớp',
  SESSION_CREATE: 'Thêm buổi học',
  SESSION_UPDATE: 'Sửa buổi học',
  SESSION_CANCEL: 'Hủy buổi học',
  SESSION_DELETE: 'Xóa buổi học',
  INSTRUCTOR_REVOKE: 'Thu hồi phân công giảng viên',
})
Object.assign(ENTITY_TYPES, { LearningPath: 'Chương trình', Class: 'Lớp' })

// ───── Giao học và ghi danh (Sprint 6) ─────

/** Trạng thái học của ghi danh. Kết quả Đạt/Không đạt là cột riêng (`RESULT_STATUS`); "quá hạn" là cờ tính toán, không phải trạng thái. */
export const ENROLLMENT_STATUS: StatusMap = {
  NOT_STARTED: ['Chưa bắt đầu', 'default'],
  IN_PROGRESS: ['Đang học', 'processing'],
  COMPLETED: ['Hoàn thành', 'success'],
  CLOSED: ['Đã chốt, chưa đạt', 'error'],
  WITHDRAWN: ['Đã rút', 'default'],
  CANCELLED: ['Đã hủy', 'default'],
}

/** Tình huống T1–T4 khi giao học (BR-15, BR-16). */
export const ASSIGN_SITUATION: StatusMap = {
  NEW: ['Tạo mới', 'processing'],
  SHARED: ['Dùng chung', 'default'],
  RECOGNIZED: ['Công nhận', 'success'],
  RETAKE: ['Học lại', 'warning'],
  SKIPPED: ['Không ghi danh', 'default'],
}

/** Nhân viên đã có nội dung đang giao hay chưa (bảng chọn học viên). */
export const CONTENT_STATE: StatusMap = {
  ASSIGNED: ['Đã được giao', 'default'],
  LEARNING: ['Đang học', 'processing'],
  PASSED: ['Đã đạt', 'success'],
}

export const TARGET_TYPES: Record<string, string> = {
  ALL: 'Toàn công ty',
  DEPARTMENT: 'Phòng ban',
  POSITION: 'Chức danh',
  USER: 'Cá nhân',
}

export const CONTENT_TYPES: Record<string, string> = {
  COURSE: 'Khóa tự học',
  CLASS: 'Lớp học',
  PATH: 'Chương trình',
}

/** Trạng thái suy ra của đợt giao học và đợt mở đăng ký (`BatchListItem.state`). */
export const BATCH_STATE: StatusMap = {
  ACTIVE: ['Đang áp dụng', 'success'],
  UPCOMING: ['Sắp mở', 'default'],
  OPEN: ['Đang mở', 'success'],
  CLOSED: ['Đã đóng', 'default'],
  CANCELLED: ['Đã hủy', 'default'],
}

/** Nguồn ghi danh (Enrollments.Source). */
export const ENROLLMENT_SOURCES: Record<string, string> = { ASSIGNED: 'Được giao', SELF: 'Tự đăng ký' }

/** Lựa chọn của ô lọc lấy từ bảng nhãn. */
export const optionsOf = (map: StatusMap) => Object.entries(map).map(([value, [label]]) => ({ value, label }))

Object.assign(AUDIT_ACTIONS, {
  ASSIGN_CREATE: 'Giao học',
  ASSIGN_CANCEL: 'Hủy đợt giao/mở đăng ký',
  OPEN_CREATE: 'Mở tự đăng ký',
  ENROLLMENT_WITHDRAW: 'Rút học viên',
  ENROLLMENT_CANCEL: 'Hủy ghi danh',
  ENROLLMENT_DUE: 'Đổi hạn ghi danh',
})
Object.assign(ENTITY_TYPES, { TrainingAssignment: 'Giao học', Enrollment: 'Ghi danh' })

Object.assign(AUDIT_ACTIONS, {
  ENROLLMENT_SELF: 'Tự đăng ký',
  ENROLLMENT_COMPLETE: 'Hoàn thành khóa học',
  ENROLLMENT_AUTO_CLOSE: 'Hệ thống kết thúc khóa, chưa đạt',
})

// Sprint 8 — đánh giá
export const ATTEMPT_STATUS: StatusMap = {
  IN_PROGRESS: ['Đang làm', 'processing'],
  SUBMITTED: ['Đã nộp', 'default'],
  EXPIRED: ['Hết giờ', 'warning'],
}

export const SUBMISSION_STATUS: StatusMap = {
  SUBMITTED: ['Chờ chấm', 'warning'],
  GRADED: ['Đã chấm', 'success'],
}

Object.assign(AUDIT_ACTIONS, {
  SUBMISSION_GRADE: 'Chấm bài tập',
  SUBMISSION_REGRADE: 'Chấm lại bài tập',
})

// Sprint 9 — học Blended
export const ATTENDANCE_STATUS: StatusMap = {
  PRESENT: ['Có mặt', 'success'],
  LATE: ['Đi muộn', 'warning'],
  ABSENT: ['Vắng', 'error'],
  EXCUSED: ['Vắng có phép', 'default'],
}

export const PROGRESS_STATUS: StatusMap = {
  NOT_STARTED: ['Chưa bắt đầu', 'default'],
  IN_PROGRESS: ['Đang học', 'processing'],
  COMPLETED: ['Hoàn thành', 'success'],
}

Object.assign(AUDIT_ACTIONS, {
  ATTENDANCE_RECORD: 'Điểm danh',
  ATTENDANCE_UPDATE: 'Sửa điểm danh',
  CLASS_FINALIZE: 'Chốt kết quả lớp',
})
