// Định dạng số theo tiếng Việt (design.md mục 12). Không có dữ liệu hiển thị "—".
export const fmtRate = (v?: number | null) => (v == null ? '—' : `${v.toLocaleString('vi-VN', { maximumFractionDigits: 1 })}%`)
export const fmtScore = (v?: number | null) => (v == null ? '—' : v.toLocaleString('vi-VN', { maximumFractionDigits: 2 }))
export const fmtNumber = (v?: number | null) => (v == null ? '—' : v.toLocaleString('vi-VN'))

/** Danh sách giảng viên dạng chữ: "Nguyễn Thị Lan (chính), Trần Văn Minh". */
export const instructorNames = (list: readonly { fullName: string; isPrimary: boolean }[]) =>
  list.map((i) => i.fullName + (i.isPrimary ? ' (chính)' : '')).join(', ') || '—'

/** Tên gọi tiếng Việt từ họ tên: bỏ họ và chữ đệm "Văn", "Thị" ("Phạm Minh An" → "Minh An", "Lê Văn Minh" → "Minh"). */
export function callName(fullName: string) {
  const [, ...given] = fullName.trim().split(/\s+/)
  const name = given.slice(-2).filter((w, i, a) => i === a.length - 1 || !/^(văn|thị)$/i.test(w))
  return name.join(' ') || fullName
}

/** Hai chữ cái đầu của hai từ cuối, dùng cho ảnh đại diện. */
export const initials = (fullName = '') => fullName.trim().split(/\s+/).slice(-2).map((w) => w.charAt(0).toUpperCase()).join('')
