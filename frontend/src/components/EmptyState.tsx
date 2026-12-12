import type { ReactNode } from 'react'
import { Empty } from 'antd'

type Kind = 'list' | 'search' | 'course' | 'calendar' | 'people' | 'done'

const line = { fill: 'none', stroke: 'var(--bravo-border-control)', strokeWidth: 2, strokeLinecap: 'round', strokeLinejoin: 'round' } as const
const accent = { ...line, stroke: 'var(--bravo-primary)' } as const

// Hình 96 × 64, nét 2px, một điểm nhấn teal: cho biết đang thiếu gì trước khi đọc câu bên dưới
const ART: Record<Kind, ReactNode> = {
  list: <><rect x="26" y="10" width="44" height="46" rx="5" {...line} fill="var(--bravo-bg-surface)" /><path d="M42 22h18M42 33h18M42 44h10" {...line} /><path d="M34 22h.01M34 33h.01M34 44h.01" {...accent} strokeWidth={4} /></>,
  search: <><rect x="20" y="10" width="42" height="46" rx="5" {...line} fill="var(--bravo-bg-surface)" /><path d="M29 22h24M29 32h12" {...line} /><circle cx="60" cy="38" r="12" {...accent} fill="var(--bravo-primary-subtle)" /><path d="m69 47 8 8" {...accent} strokeWidth={3} /></>,
  course: <><path d="M48 18c-6-5-15-6-26-6v36c11 0 20 1 26 6 6-5 15-6 26-6V12c-11 0-20 1-26 6Z" {...line} fill="var(--bravo-bg-surface)" /><path d="M48 18v36" {...line} /><path d="M30 23c4 0 8 1 11 2M30 32c4 0 8 1 11 2" {...accent} /></>,
  calendar: <><rect x="22" y="14" width="52" height="42" rx="5" {...line} fill="var(--bravo-bg-surface)" /><path d="M22 26h52M35 8v10M61 8v10" {...line} /><rect x="43" y="33" width="12" height="12" rx="3" {...accent} fill="var(--bravo-primary-subtle)" /></>,
  people: <><circle cx="38" cy="24" r="9" {...line} fill="var(--bravo-bg-surface)" /><path d="M20 54c0-10 8-16 18-16s18 6 18 16" {...line} fill="var(--bravo-bg-surface)" /><path d="M70 24v16M62 32h16" {...accent} strokeWidth={3} /></>,
  done: <><rect x="26" y="10" width="44" height="46" rx="5" {...line} fill="var(--bravo-bg-surface)" /><path d="M35 20h26" {...line} /><circle cx="48" cy="38" r="11" {...accent} fill="var(--bravo-primary-subtle)" /><path d="m43 38 4 4 7-8" {...accent} /></>,
}

/** Trạng thái rỗng (design.md 8.23): hình nhỏ theo loại nội dung, một câu, nút dẫn tới việc làm được ngay (nếu có). */
export default function EmptyState({ kind = 'list', description, children }: { kind?: Kind; description: ReactNode; children?: ReactNode }) {
  return (
    <Empty className="bravo-empty" description={description} styles={{ image: { height: 64 } }}
      image={<svg viewBox="0 0 96 64" width={96} height={64} aria-hidden><ellipse cx="48" cy="58" rx="40" ry="5" fill="var(--bravo-bg-neutral)" />{ART[kind]}</svg>}>
      {children}
    </Empty>
  )
}
