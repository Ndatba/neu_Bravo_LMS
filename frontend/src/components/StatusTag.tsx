import type { ReactNode } from 'react'
import { Tag } from 'antd'
import type { StatusMap, Tone } from '../lib/labels'

/** Nhãn trạng thái: luôn có chữ, màu chỉ bổ trợ (NFR-U05). Chỉ dùng cho trạng thái của quy trình — design.md mục 8.15. */
export default function StatusTag({ tone = 'default', children }: { tone?: Tone; children: ReactNode }) {
  return <Tag color={tone} style={{ marginInlineEnd: 0 }}>{children}</Tag>
}

/** Nhãn theo bảng mã trong `lib/labels.ts` (mỗi đối tượng một bảng vì cùng mã có thể khác nghĩa). */
export function LabelTag({ map, code }: { map: StatusMap; code?: string | null }) {
  if (!code) return null
  const [label, tone] = map[code] ?? [code, 'default' as const]
  return <StatusTag tone={tone}>{label}</StatusTag>
}
