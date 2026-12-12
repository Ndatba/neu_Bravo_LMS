import { useEffect, type ReactNode } from 'react'
import { Breadcrumb, Button, Typography } from 'antd'
import { ArrowLeftOutlined } from '@ant-design/icons'
import { Link, useNavigate } from 'react-router-dom'
import { lastSearch } from '../lib/listFilter'

/**
 * Tiêu đề trang (design.md 8.3, 8.4): đúng một `h1` mỗi trang, breadcrumb là lối quay lại duy nhất ở trang con
 * và đưa về danh sách với bộ lọc cũ (NFR-U07).
 */
export default function PageHeader({ title, parents, current, back, status, sub, actions }: {
  title: string
  /** Các cấp phía trên, ví dụ [['Lớp Blended', '/manage/classes']]. */
  parents?: [label: string, path: string][]
  /** Chữ của cấp cuối trong breadcrumb, khi khác tên trang. */
  current?: string
  /** Trang tập trung (học, làm quiz): nút mũi tên trái thay cho breadcrumb. */
  back?: { label: string; onClick?: () => void; path?: string }
  status?: ReactNode
  sub?: ReactNode
  actions?: ReactNode
}) {
  const navigate = useNavigate()
  useEffect(() => {
    document.title = `${title} · BRAVO LMS`
    return () => { document.title = 'BRAVO LMS' }
  }, [title])
  return (
    <div className="bravo-page-header">
      {parents && (
        <nav aria-label="Đường dẫn">
          <Breadcrumb items={[...parents.map(([label, path]) => ({ title: <Link to={path + (lastSearch.get(path) ?? '')}>{label}</Link> })), { title: current ?? title }]} />
        </nav>
      )}
      <div className="bravo-page-header-row">
        <div className="bravo-page-header-title">
          {back && <Button type="text" icon={<ArrowLeftOutlined />} aria-label={back.label} title={back.label} onClick={back.onClick ?? (() => navigate(back.path!))} />}
          <Typography.Title level={1}>{title}</Typography.Title>
          {status}
        </div>
        {actions && <div className="bravo-page-header-actions">{actions}</div>}
      </div>
      {sub && <div className="bravo-sub" style={{ fontSize: 13, marginTop: 4 }}>{sub}</div>}
    </div>
  )
}
