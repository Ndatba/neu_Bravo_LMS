import { ClusterOutlined, CodeOutlined, ReadOutlined, SafetyOutlined, TeamOutlined } from '@ant-design/icons'
import { deliveryMode as modeLabel } from '../lib/labels'

type Motif = 'blocks' | 'code' | 'people' | 'rings'
// Màu nền (is-tone-…), biểu tượng và họa tiết đoán theo tên danh mục; không khớp thì dùng quyển sách, màu theo mã danh mục
const KINDS: [RegExp, JSX.Element, Motif, number][] = [
  [/erp|nghiệp vụ|quy trình/i, <ClusterOutlined key="erp" />, 'blocks', 0],
  [/kỹ thuật|lập trình|sql|công nghệ/i, <CodeOutlined key="tech" />, 'code', 1],
  [/mềm|giao tiếp|lãnh đạo|quản lý/i, <TeamOutlined key="soft" />, 'people', 2],
  [/an toàn|bảo mật/i, <SafetyOutlined key="safe" />, 'rings', 3],
]
const TONES = 5

/** Dãy số giả ngẫu nhiên cố định theo mã khóa: mỗi khóa một hình, mở lại vẫn hình đó. */
function sequence(seed: number) {
  let s = (seed * 2654435761) >>> 0 || 1
  return () => {
    s ^= s << 13; s >>>= 0
    s ^= s >>> 17
    s ^= s << 5; s >>>= 0
    return s / 4294967296
  }
}

const W = 360, H = 112
function shapes(motif: Motif, seed: number) {
  const r = sequence(seed)
  for (let i = 0; i < 4; i++) r() // các mã liền nhau cho mấy số đầu gần giống nhau
  const left = 196
  if (motif === 'blocks') {
    // Ô kho: cột cao thấp khác nhau
    return Array.from({ length: 6 }, (_, c) => {
      const tall = 1 + Math.floor(r() * 4)
      return Array.from({ length: tall }, (_, k) => (
        <rect key={`${c}-${k}`} x={left + c * 28} y={H - 26 - k * 28} width={24} height={24} rx={4} opacity={0.1 + r() * 0.3} />
      ))
    })
  }
  if (motif === 'code') {
    // Dòng lệnh thụt lề
    return Array.from({ length: 6 }, (_, i) => {
      const indent = Math.floor(r() * 3) * 18
      const first = 18 + r() * 40
      return (
        <g key={i}>
          <rect x={left + indent} y={14 + i * 15} width={first} height={7} rx={3.5} opacity={0.4} />
          <rect x={left + indent + first + 6} y={14 + i * 15} width={24 + r() * 50} height={7} rx={3.5} opacity={0.16} />
        </g>
      )
    })
  }
  if (motif === 'people') {
    // Nhóm người: các vòng tròn chồng nhau
    return Array.from({ length: 5 }, (_, i) => (
      <circle key={i} cx={left + 20 + i * 32} cy={30 + r() * 56} r={14 + r() * 20} opacity={0.1 + r() * 0.18} />
    ))
  }
  const cx = 270 + r() * 60, cy = 30 + r() * 60, gap = 13 + r() * 7
  return Array.from({ length: 5 }, (_, i) => (
    <circle key={i} cx={cx} cy={cy} r={8 + i * gap} fill="none" stroke="currentColor" strokeWidth={5} opacity={0.36 - i * 0.06} />
  ))
}

/**
 * Bìa thẻ khóa đào tạo (design.md 10.7): màu và kiểu họa tiết theo danh mục, hình cụ thể theo mã khóa nên hai khóa cùng danh mục
 * vẫn phân biệt được. Luôn ghi tên danh mục nên không chỉ dựa vào màu; họa tiết chỉ để trang trí.
 */
export default function CourseCover({ courseId, categoryId, categoryName, deliveryMode, hours }: {
  courseId: number
  categoryId: number
  categoryName: string
  deliveryMode: string
  hours?: number | null
}) {
  const [, icon, motif, tone] = KINDS.find(([match]) => match.test(categoryName)) ?? [null, <ReadOutlined key="read" />, 'rings' as const, categoryId % TONES]
  return (
    <div className={`bravo-cover is-tone-${tone}`}>
      <svg aria-hidden viewBox={`0 0 ${W} ${H}`} preserveAspectRatio="xMaxYMax slice" fill="currentColor">{shapes(motif, courseId)}</svg>
      <span className="bravo-cover-icon" aria-hidden>{icon}</span>
      <div>
        <div>{categoryName}</div>
        <div className="bravo-cover-meta">{modeLabel(deliveryMode)}{hours != null && ` · ${hours.toLocaleString('vi-VN')} giờ`}</div>
      </div>
    </div>
  )
}
