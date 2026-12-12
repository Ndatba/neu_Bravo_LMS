import type { ReactNode } from 'react'
import { Alert, Button, Card, Skeleton } from 'antd'
import { Link, useNavigate } from 'react-router-dom'

export interface WorkItem {
  key: string | number
  title: string
  to: string
  /** Bối cảnh một dòng: mã khóa, hạn, người gửi… */
  context?: ReactNode
  /** Nút nói đúng việc kế tiếp: "Học tiếp", "Chấm bài", "Xem để duyệt". */
  action?: string
}

const MAX = 5

/** Khối việc ở trang Tổng quan (design.md 10.2): tối đa 5 dòng rồi "Xem tất cả"; lỗi của khối nào chỉ báo ở khối đó. */
export default function TaskList({ title, items, total, all, empty, error, onRetry }: {
  title: string
  items?: WorkItem[]
  /** Tổng số việc khi máy chủ phân trang. */
  total?: number
  all: string
  empty: string
  error?: Error | null
  onRetry: () => void
}) {
  const navigate = useNavigate()
  const count = total ?? items?.length ?? 0
  return (
    <Card size="small" title={title} extra={<Link to={all}>{count > MAX ? `Xem tất cả (${count})` : 'Xem tất cả'}</Link>}>
      {error ? <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={onRetry}>Thử lại</Button>} />
        : !items ? <Skeleton active title={false} />
          : items.length === 0 ? <div className="bravo-sub">{empty}</div>
            : (
              <ul className="bravo-plain-list">
                {items.slice(0, MAX).map((i) => (
                  <li key={i.key} className="bravo-work-item">
                    <div>
                      <Link to={i.to}>{i.title}</Link>
                      {i.context && <div className="bravo-sub">{i.context}</div>}
                    </div>
                    {i.action && <Button size="small" aria-label={`${i.action}: ${i.title}`} onClick={() => navigate(i.to)}>{i.action}</Button>}
                  </li>
                ))}
              </ul>
            )}
    </Card>
  )
}
