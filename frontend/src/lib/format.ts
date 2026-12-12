// Định dạng số theo tiếng Việt (design.md mục 12). Không có dữ liệu hiển thị "—".
export const fmtRate = (v?: number | null) => (v == null ? '—' : `${v.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`)
export const fmtScore = (v?: number | null) => (v == null ? '—' : v.toLocaleString('vi-VN', { maximumFractionDigits: 2 }))
export const fmtNumber = (v?: number | null) => (v == null ? '—' : v.toLocaleString('vi-VN'))

/** Danh sách giảng viên dạng chữ: "Nguyễn Thị Lan (chính), Trần Văn Minh". */
export const instructorNames = (list: readonly { fullName: string; isPrimary: boolean }[]) =>
  list.map((i) => i.fullName + (i.isPrimary ? ' (chính)' : '')).join(', ') || '—'
