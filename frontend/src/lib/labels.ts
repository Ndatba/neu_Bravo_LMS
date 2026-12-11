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
}

export const ENTITY_TYPES: Record<string, string> = {
  User: 'Tài khoản',
  Department: 'Phòng ban',
  Position: 'Chức danh',
  Database: 'Cơ sở dữ liệu',
}

export const PASSWORD_HINT = 'Tối thiểu 8 ký tự, có cả chữ và số, không chứa tên đăng nhập.'

export const ACTIVITY_TYPES: Record<string, string> = {
  VIDEO: 'Video',
  DOCUMENT: 'Tài liệu',
  QUIZ: 'Bài kiểm tra (quiz)',
  ASSIGNMENT: 'Bài tập',
  SESSION: 'Buổi học (Blended)',
}

export const VERSION_STATUS: Record<string, [string, string]> = {
  DRAFT: ['Nháp', 'default'],
  PENDING: ['Chờ duyệt', 'warning'],
  PUBLISHED: ['Đã xuất bản', 'success'],
  ARCHIVED: ['Lưu trữ', 'default'],
}

export const DELIVERY_OPTIONS = [
  { value: 'SELF_PACED', label: 'Tự học (Self-paced)' },
  { value: 'BLENDED', label: 'Kết hợp (Blended)' },
]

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
  COURSE_ARCHIVE: 'Ngừng công bố khóa',
  COURSE_RESTORE: 'Khôi phục khóa',
})
Object.assign(ENTITY_TYPES, { CourseVersion: 'Phiên bản khóa' })

export const QUESTION_TYPES: Record<string, string> = {
  SINGLE: 'Một đáp án',
  MULTIPLE: 'Nhiều đáp án',
  TRUE_FALSE: 'Đúng/Sai',
}
