import { Card, Col, Descriptions, Row, Tag, Typography } from 'antd'
import { Link } from 'react-router-dom'
import { useMe } from '../api/auth'
import { hasAnyRole, ROLES, type RoleCode } from '../auth/roles'
import { MENU } from '../menu'

/** Trang chủ tạm (Sprint 0): thông tin tài khoản và lối tắt tới các chức năng theo vai trò. */
export default function HomePage() {
  const { data: me } = useMe()
  if (!me) return null
  const groups = MENU.filter((g) => g.label && hasAnyRole(me.roles, g.roles))
  return (
    <>
      <Typography.Title level={3}>Xin chào, {me.fullName}</Typography.Title>
      <Card style={{ marginBottom: 16 }}>
        <Descriptions column={{ xs: 1, md: 2 }} size="small">
          <Descriptions.Item label="Mã nhân viên">{me.employeeCode}</Descriptions.Item>
          <Descriptions.Item label="Phòng ban">{me.departmentName}</Descriptions.Item>
          <Descriptions.Item label="Chức danh">{me.positionName}</Descriptions.Item>
          <Descriptions.Item label="Vai trò">
            {me.roles.map((r) => <Tag key={r}>{ROLES[r as RoleCode] ?? r}</Tag>)}
          </Descriptions.Item>
        </Descriptions>
      </Card>
      <Row gutter={[16, 16]}>
        {groups.map((g) => (
          <Col key={g.key} xs={24} md={12} xl={8}>
            <Card title={g.label} size="small">
              {g.items.filter((i) => hasAnyRole(me.roles, i.roles)).map((i) => (
                <div key={i.path} style={{ padding: '4px 0' }}>
                  <Link to={i.path}>{i.icon} {i.label}</Link>
                </div>
              ))}
            </Card>
          </Col>
        ))}
      </Row>
    </>
  )
}
