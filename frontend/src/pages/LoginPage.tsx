import { Alert, Button, Card, Form, Input, Typography } from 'antd'
import { LockOutlined, UserOutlined } from '@ant-design/icons'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import logo from '../assets/logo.webp'
import { useLogin, useMe, type LoginRequest } from '../api/auth'

/** Đăng nhập (design.md mục 10.1). Logo chữ đen nên trên nửa navy phải nằm trong tấm nền trắng. */
export default function LoginPage() {
  const { data: me } = useMe()
  const login = useLogin()
  const navigate = useNavigate()
  const from = (useLocation().state as { from?: string } | null)?.from ?? '/'

  if (me) return <Navigate to={from} replace />

  const onFinish = (v: LoginRequest) => login.mutate(v, { onSuccess: () => navigate(from, { replace: true }) })

  return (
    <div className="bravo-login">
      <div className="bravo-login-brand">
        <div style={{ background: 'var(--bravo-bg-surface)', borderRadius: 'var(--bravo-radius-lg)', padding: '24px 32px' }}>
          <img src={logo} alt="BRAVO LMS" width={236} height={88} style={{ display: 'block' }} />
        </div>
        <div style={{ fontSize: 18, fontWeight: 600, lineHeight: '26px' }}>Hệ thống đào tạo nội bộ</div>
      </div>
      <main className="bravo-login-form">
        <img className="bravo-login-logo-sm" src={logo} alt="BRAVO LMS" width={193} height={72} />
        <Card style={{ width: '100%', maxWidth: 360 }} styles={{ body: { padding: 32 } }}>
          <Typography.Title level={1} style={{ fontSize: 24, lineHeight: '32px', marginBottom: 24 }}>Đăng nhập</Typography.Title>
          {login.error && <Alert type="error" showIcon message={login.error.message} style={{ marginBottom: 16 }} />}
          <Form layout="vertical" size="large" onFinish={onFinish} requiredMark={false} disabled={login.isPending}>
            <Form.Item name="username" label="Tên đăng nhập" rules={[{ required: true, message: 'Nhập tên đăng nhập' }]}>
              <Input prefix={<UserOutlined />} autoComplete="username" autoFocus />
            </Form.Item>
            <Form.Item name="password" label="Mật khẩu" rules={[{ required: true, message: 'Nhập mật khẩu' }]}>
              <Input.Password prefix={<LockOutlined />} autoComplete="current-password" />
            </Form.Item>
            <Button type="primary" htmlType="submit" block loading={login.isPending} style={{ marginTop: 4 }}>Đăng nhập</Button>
          </Form>
        </Card>
      </main>
    </div>
  )
}
