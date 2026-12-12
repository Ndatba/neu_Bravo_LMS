import { useEffect, useMemo, useState } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Avatar, Button, Drawer, Dropdown, Grid, Layout, Menu } from 'antd'
import { LogoutOutlined, MenuFoldOutlined, MenuUnfoldOutlined, UserOutlined } from '@ant-design/icons'
import type { ItemType } from 'antd/es/menu/interface'
import { useLogout, useMe } from '../api/auth'
import { roleNames } from '../auth/roles'
import { ALL_ENTRIES, visibleMenu } from '../menu'
import NotificationBell from '../components/NotificationBell'
import logo from '../assets/logo-gon.webp'
import logoIcon from '../assets/logo-bieu-tuong.webp'

const { Header, Sider, Content } = Layout

/**
 * Khung chung (design.md mục 6, 8.1, 8.2): menu trái theo vai trò dính và cuộn riêng, thanh trên navy.
 * Dưới 768px menu nằm trong ngăn kéo để không ép nội dung.
 */
export default function AppLayout() {
  const { data: me } = useMe()
  const logout = useLogout()
  const navigate = useNavigate()
  const location = useLocation()
  const screens = Grid.useBreakpoint()
  const [collapsed, setCollapsed] = useState(false)
  const [drawer, setDrawer] = useState(false)
  const mobile = !screens.md

  // Mục đang chọn: đường dẫn menu dài nhất là tiền tố của trang hiện tại (vd. /documents/12 → Kho tài liệu)
  const selected = location.pathname === '/' ? '/'
    : ALL_ENTRIES.map((e) => e.path).filter((p) => p !== '/' && (location.pathname === p || location.pathname.startsWith(p + '/')))
      .sort((x, y) => y.length - x.length)[0] ?? location.pathname

  // Menu dài hơn màn hình: luôn thấy mục đang chọn
  useEffect(() => {
    document.querySelector('.bravo-nav .ant-menu-item-selected')?.scrollIntoView({ block: 'nearest' })
  }, [selected, me])

  const items = useMemo<ItemType[]>(() => visibleMenu(me?.roles ?? [])
    .map((g) => {
      const children = g.items.map((i) => ({
        key: i.path, icon: i.icon, title: i.label,
        label: <Link to={i.path} aria-current={i.path === selected ? 'page' : undefined}>{i.label}</Link>,
      }))
      return g.label ? { type: 'group' as const, key: g.key, label: g.label, children } : children
    })
    .flat(), [me?.roles, selected])

  const menu = (
    <nav className="bravo-nav" aria-label="Menu chính">
      <Menu mode="inline" items={items} selectedKeys={[selected]} onClick={() => setDrawer(false)} />
    </nav>
  )
  const closed = mobile ? !drawer : collapsed

  return (
    <Layout style={{ minHeight: '100%' }}>
      <a className="bravo-skip" href="#noi-dung">Bỏ qua menu</a>
      {mobile ? (
        <Drawer open={drawer} onClose={() => setDrawer(false)} placement="left" width={280}
          title={<img src={logo} alt="BRAVO LMS" height={36} style={{ display: 'block' }} />} styles={{ body: { padding: 4 } }}>
          {menu}
        </Drawer>
      ) : (
        <Sider className="bravo-sider" width={240} collapsedWidth={64} collapsible collapsed={collapsed} onCollapse={setCollapsed}
          breakpoint="lg" trigger={null} theme="light">
          <div className="bravo-logo">
            <img src={collapsed ? logoIcon : logo} alt="BRAVO LMS" height={collapsed ? 36 : 40} />
          </div>
          {menu}
        </Sider>
      )}
      <Layout>
        <Header className="bravo-header" style={mobile ? { padding: '0 8px' } : undefined}>
          <Button
            type="text"
            aria-label={closed ? 'Mở menu' : 'Thu gọn menu'}
            icon={closed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
            onClick={() => (mobile ? setDrawer(true) : setCollapsed(!collapsed))}
          />
          <div style={{ flex: 1 }} />
          <NotificationBell />
          <Dropdown
            trigger={['click']}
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
            <Button type="text" aria-label={`Tài khoản ${me?.fullName ?? ''}`} style={{ height: 40, paddingInline: 8 }}>
              <Avatar size={28} icon={<UserOutlined />} style={{ background: 'var(--bravo-navy-hover)' }} />
              {screens.sm && <span style={{ fontWeight: 600 }}>{me?.fullName}</span>}
              {screens.md && <span className="bravo-header-muted">· {roleNames(me?.roles)}</span>}
            </Button>
          </Dropdown>
        </Header>
        <Content id="noi-dung" tabIndex={-1} className="bravo-content">
          <Outlet />
        </Content>
      </Layout>
    </Layout>
  )
}
