import { Tag } from 'antd'

// Nhãn trạng thái dùng chung: luôn có chữ, màu chỉ để bổ trợ (NFR-U05). Mã khớp mục 1.3 đặc tả CSDL.
const LABELS: Record<string, [string, string]> = {
  // Ghi danh
  NOT_STARTED: ['Chưa bắt đầu', 'default'],
  IN_PROGRESS: ['Đang học', 'processing'],
  COMPLETED: ['Hoàn thành', 'success'],
  CLOSED: ['Đã chốt – chưa đạt', 'error'],
  WITHDRAWN: ['Đã rút', 'default'],
  CANCELLED: ['Đã hủy', 'default'],
  // Phiên bản, tài liệu, chương trình
  DRAFT: ['Nháp', 'default'],
  PENDING: ['Chờ duyệt', 'warning'],
  PUBLISHED: ['Đã xuất bản', 'success'],
  ARCHIVED: ['Ngừng công bố', 'default'],
  APPROVED: ['Đã duyệt', 'success'],
  REJECTED: ['Yêu cầu sửa', 'error'],
  UNPUBLISHED: ['Ngừng công bố', 'default'],
  ACTIVE: ['Đang hoạt động', 'success'],
  LOCKED: ['Đã khóa', 'error'],
  // Lớp, buổi học
  SCHEDULED: ['Đã lên lịch', 'blue'],
  PLANNED: ['Dự kiến', 'default'],
  DONE: ['Đã diễn ra', 'success'],
  // Kết quả, điểm danh
  PASSED: ['Đạt', 'success'],
  FAILED: ['Không đạt', 'error'],
  PRESENT: ['Có mặt', 'success'],
  LATE: ['Đi muộn', 'warning'],
  ABSENT: ['Vắng', 'error'],
  EXCUSED: ['Vắng có phép', 'default'],
  // Hình thức
  SELF_PACED: ['Tự học (Self-paced)', 'cyan'],
  BLENDED: ['Kết hợp (Blended)', 'purple'],
}

export function statusLabel(code?: string | null) {
  return code ? (LABELS[code]?.[0] ?? code) : ''
}

export default function StatusTag({ code }: { code?: string | null }) {
  if (!code) return null
  const [label, color] = LABELS[code] ?? [code, 'default']
  return <Tag color={color}>{label}</Tag>
}

/** Nhãn theo bảng mã riêng của từng màn hình (ví dụ trạng thái lớp khác nghĩa với trạng thái ghi danh). */
export function LabelTag({ map, code }: { map: Record<string, [string, string]>; code?: string | null }) {
  if (!code) return null
  const [label, color] = map[code] ?? [code, 'default']
  return <Tag color={color}>{label}</Tag>
}
