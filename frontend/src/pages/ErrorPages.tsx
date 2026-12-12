import { Button, Card } from 'antd'
import { useNavigate } from 'react-router-dom'
import PageHeader from '../components/PageHeader'

function ErrorPage({ title, text }: { title: string; text: string }) {
  const navigate = useNavigate()
  return (
    <>
      <PageHeader title={title} />
      <Card>
        <p style={{ marginTop: 0 }}>{text}</p>
        <Button type="primary" onClick={() => navigate('/')}>Về trang chủ</Button>
      </Card>
    </>
  )
}

export const ForbiddenPage = () => (
  <ErrorPage title="Không có quyền truy cập" text="Tài khoản của bạn không có vai trò phù hợp để mở trang này. Nếu cần quyền, hãy liên hệ quản trị hệ thống." />
)

export const NotFoundPage = () => (
  <ErrorPage title="Không tìm thấy trang" text="Đường dẫn không đúng hoặc nội dung đã được chuyển đi." />
)
