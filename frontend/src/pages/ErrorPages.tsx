import { Button, Result } from 'antd'
import { Link } from 'react-router-dom'

export function ForbiddenPage() {
  return (
    <Result status="403" title="Không có quyền truy cập"
      subTitle="Tài khoản của bạn không có vai trò phù hợp để mở trang này."
      extra={<Link to="/"><Button type="primary">Về trang chủ</Button></Link>} />
  )
}

export function NotFoundPage() {
  return (
    <Result status="404" title="Không tìm thấy trang"
      extra={<Link to="/"><Button type="primary">Về trang chủ</Button></Link>} />
  )
}
