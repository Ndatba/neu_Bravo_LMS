import { App, Button, Card, Col, Descriptions, Form, Input, Row } from 'antd'
import { useChangePassword, useMe, useUpdateProfile } from '../api/auth'
import type { ChangePasswordRequest, UpdateProfileRequest } from '../api/types'
import { roleNames } from '../auth/roles'
import PageHeader from '../components/PageHeader'
import { PASSWORD_HINT } from '../lib/labels'

/** FR01-03 Hồ sơ cá nhân, FR01-04 Đổi mật khẩu. Mã NV, phòng ban, chức danh, vai trò do QTH quản lý. */
export default function AccountPage() {
  const { data: me } = useMe()
  const update = useUpdateProfile()
  const change = useChangePassword()
  const [pwForm] = Form.useForm<ChangePasswordRequest & { confirm: string }>()
  const { message } = App.useApp()
  if (!me) return null

  return (
    <>
    <PageHeader title="Hồ sơ cá nhân" sub="Mã nhân viên, phòng ban, chức danh và vai trò do quản trị hệ thống cập nhật." />
    <Row gutter={[16, 16]}>
      <Col xs={24} lg={14}>
        <Card title="Thông tin tài khoản">
          <Descriptions column={1} size="small" style={{ marginBottom: 16 }}>
            <Descriptions.Item label="Mã nhân viên">{me.employeeCode}</Descriptions.Item>
            <Descriptions.Item label="Tên đăng nhập">{me.username}</Descriptions.Item>
            <Descriptions.Item label="Phòng ban">{me.departmentName ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Chức danh">{me.positionName ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Vai trò">{roleNames(me.roles)}</Descriptions.Item>
          </Descriptions>
          <Form<UpdateProfileRequest>
            layout="vertical"
            initialValues={{ fullName: me.fullName, email: me.email }}
            onFinish={(v) => update.mutate(v, { onSuccess: () => message.success('Đã cập nhật hồ sơ') })}
          >
            <Form.Item name="fullName" label="Họ tên" rules={[{ required: true, max: 150 }]}><Input autoComplete="name" /></Form.Item>
            <Form.Item name="email" label="Email" rules={[{ required: true, type: 'email', max: 150 }]}><Input type="email" autoComplete="email" /></Form.Item>
            <Button type="primary" htmlType="submit" loading={update.isPending}>Lưu hồ sơ</Button>
          </Form>
        </Card>
      </Col>
      <Col xs={24} lg={10}>
        <Card title="Đổi mật khẩu">
          <Form
            form={pwForm}
            layout="vertical"
            onFinish={({ currentPassword, newPassword }) =>
              change.mutate({ currentPassword, newPassword }, {
                onSuccess: () => {
                  pwForm.resetFields()
                  message.success('Đã đổi mật khẩu. Các phiên đăng nhập khác đã bị đăng xuất.')
                },
              })
            }
          >
            <Form.Item name="currentPassword" label="Mật khẩu hiện tại" rules={[{ required: true }]}>
              <Input.Password autoComplete="current-password" />
            </Form.Item>
            <Form.Item name="newPassword" label="Mật khẩu mới" extra={PASSWORD_HINT} rules={[{ required: true }, { min: 8 }]}>
              <Input.Password autoComplete="new-password" />
            </Form.Item>
            <Form.Item
              name="confirm"
              label="Nhập lại mật khẩu mới"
              dependencies={['newPassword']}
              rules={[
                { required: true },
                ({ getFieldValue }) => ({
                  validator: (_, v) =>
                    !v || v === getFieldValue('newPassword') ? Promise.resolve() : Promise.reject(new Error('Mật khẩu nhập lại không khớp')),
                }),
              ]}
            >
              <Input.Password autoComplete="new-password" />
            </Form.Item>
            <Button type="primary" htmlType="submit" loading={change.isPending}>Đổi mật khẩu</Button>
          </Form>
        </Card>
      </Col>
    </Row>
    </>
  )
}
