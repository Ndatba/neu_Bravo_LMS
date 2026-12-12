import { useMemo, useState } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Avatar, Button, Dropdown, Grid, Layout, Menu, Space, Tag, Typography, theme } from 'antd'
import { LogoutOutlined, MenuFoldOutlined, MenuUnfoldOutlined, UserOutlined } from '@ant-design/icons'
import type { ItemType } from 'antd/es/menu/interface'
import { useLogout, useMe } from '../api/auth'
import { ROLES, type RoleCode } from '../auth/roles'
import { ALL_ENTRIES, visibleMenu } from '../menu'
import NotificationBell from '../components/NotificationBell'
import logo from '../assets/logo-gon.webp'
import logoIcon from '../assets/logo-bieu-tuong.webp'

const { Header, Sider, Content } = Layout

/** Khung chung: menu trái theo vai trò, thanh trên có tên người dùng và đăng xuất. */
export default function AppLayout() {
  const { data: me } = useMe()
  const logout = useLogout()
  const navigate = useNavigate()
  const location = useLocation()
  const screens = Grid.useBreakpoint()
  const [collapsed, setCollapsed] = useState(false)
  const { token } = theme.useToken()

  const items = useMemo<ItemType[]>(() => {
    const roles = me?.roles ?? []
    return visibleMenu(roles)
      .map((g) => {
        const children = g.items
          .map((i) => ({ key: i.path, icon: i.icon, label: <Link to={i.path}>{i.label}</Link> }))
        return g.label ? { type: 'group' as const, key: g.key, label: g.label, children } : children
      })
      .flat()
  }, [me?.roles])

  // Mục đang chọn: đường dẫn menu dài nhất là tiền tố của trang hiện tại (vd. /documents/12 → Kho tài liệu)
  const selected = location.pathname === '/' ? '/'
    : ALL_ENTRIES.map((e) => e.path).filter((p) => p !== '/' && (location.pathname === p || location.pathname.startsWith(p + '/')))
      .sort((x, y) => y.length - x.length)[0] ?? location.pathname

  return (
    <Layout style={{ minHeight: '100%' }}>
      <Sider
        width={240}
        collapsible
        collapsed={collapsed}
        onCollapse={setCollapsed}
        breakpoint="lg"
        collapsedWidth={screens.md ? 64 : 0}
        trigger={null}
        theme="light"
        style={{ borderRight: `1px solid ${token.colorBorderSecondary}` }}
      >
        <div style={{ height: 64, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
          <img src={collapsed ? logoIcon : logo} alt="BRAVO LMS" height={collapsed ? 36 : 44} />
        </div>
        <Menu mode="inline" items={items} selectedKeys={[selected]} style={{ borderInlineEnd: 0 }} />
      </Sider>
      <Layout>
        <Header style={{ background: token.colorBgContainer, padding: '0 16px', display: 'flex', alignItems: 'center', gap: 12 }}>
          <Button
            type="text"
            aria-label={collapsed ? 'Mở menu' : 'Thu gọn menu'}
            icon={collapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
            onClick={() => setCollapsed(!collapsed)}
          />
          <div style={{ flex: 1 }} />
          <NotificationBell />
          <Dropdown
            menu={{
              items: [
                { key: 'profile', icon: <UserOutlined />, label: 'Hồ sơ cá nhân', onClick: () => navigate('/account') },
                { type: 'divider' },
                {
                  key: 'logout', icon: <LogoutOutlined />, label: 'Đăng xuất', danger: true,
                  onClick: () => logout.mutate(undefined, { onSettled: () => navigate('/login', { replace: true }) }),
                },
              ],
            }}
          >
            <Space style={{ cursor: 'pointer' }}>
              <Avatar size="small" icon={<UserOutlined />} />
              {screens.sm && <Typography.Text strong>{me?.fullName}</Typography.Text>}
              {screens.md && me?.roles.map((r) => <Tag key={r}>{ROLES[r as RoleCode] ?? r}</Tag>)}
            </Space>
          </Dropdown>
        </Header>
        <Content style={{ margin: 16 }}>
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  )
}
