import { useEffect, useMemo, useState } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Avatar, Button, Drawer, Dropdown, Grid, Layout, Menu } from 'antd'
import { CheckOutlined, DownOutlined, LogoutOutlined, MenuFoldOutlined, MenuUnfoldOutlined, SwapOutlined, UserOutlined } from '@ant-design/icons'
import type { ItemType } from 'antd/es/menu/interface'
import { useLogout, useMe } from '../api/auth'
import { useActiveRole } from '../auth/activeRole'
import { ROLES, type RoleCode } from '../auth/roles'
import { useSwitchRole } from '../auth/useSwitchRole'
import { MENU, selectedEntry } from '../menu'
import HeaderSearch from '../components/HeaderSearch'
import NotificationBell from '../components/NotificationBell'
import { initials } from '../lib/format'
import logoIcon from '../assets/logo-bieu-tuong.webp'

const { Header, Sider, Content } = Layout

/**
 * Khung chung (design.md mục 6, 8.1, 8.2): menu trái theo vai trò dính và cuộn riêng, thanh trên trắng có ô tìm nhanh.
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
  // Trang học và làm quiz: menu tự thu gọn để nhường chỗ cho bài học; người học vẫn mở ra được, rời trang thì trở lại như cũ
  const focus = /^\/learn\//.test(location.pathname)
  const [openInFocus, setOpenInFocus] = useState(false)
  useEffect(() => setOpenInFocus(false), [focus])
  const narrow = focus ? !openInFocus : collapsed

  const role = useActiveRole()
  const switchRole = useSwitchRole()
  const roles = (me?.roles ?? []) as RoleCode[]
  const selected = selectedEntry(role, location.pathname) ?? ''

  // Menu dài hơn màn hình: luôn thấy mục đang chọn
  useEffect(() => {
    document.querySelector('.bravo-nav .ant-menu-item-selected')?.scrollIntoView({ block: 'nearest' })
  }, [selected, role])

  const items = useMemo<ItemType[]>(() => (role ? MENU[role] : [])
    .map((g) => ({
      type: 'group' as const, key: g.label, label: g.label, children: g.items.map((i) => ({
        key: i.path, icon: i.icon, title: i.label,
        label: <Link to={i.path} aria-current={i.path === selected ? 'page' : undefined}>{i.label}</Link>,
      })),
    })), [role, selected])

  const menu = (
    <nav className="bravo-nav" aria-label="Menu chính">
      <Menu mode="inline" items={items} selectedKeys={[selected]} onClick={() => setDrawer(false)} />
    </nav>
  )
  const closed = mobile ? !drawer : narrow

  return (
    <Layout style={{ minHeight: '100%' }}>
      <a className="bravo-skip" href="#noi-dung">Bỏ qua menu</a>
      {mobile ? (
        <Drawer open={drawer} onClose={() => setDrawer(false)} placement="left" width={280}
          className="bravo-nav-drawer" title={<Brand />} styles={{ body: { padding: 4 } }}>
          {menu}
        </Drawer>
      ) : (
        <Sider className="bravo-sider" width={240} collapsedWidth={64} collapsible collapsed={narrow} onCollapse={setCollapsed}
          breakpoint="lg" trigger={null} theme="light">
          <div className="bravo-logo">
            <Link to="/" aria-label="BRAVO LMS – về trang tổng quan"><Brand iconOnly={narrow} /></Link>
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
            onClick={() => (mobile ? setDrawer(true) : focus ? setOpenInFocus(!openInFocus) : setCollapsed(!collapsed))}
          />
          <div className="bravo-header-fill">{screens.md && <HeaderSearch role={role} />}</div>
          {role && roles.length > 1 && (
            <Dropdown trigger={['click']} menu={{
              selectable: true, selectedKeys: [role],
              items: roles.map((r) => ({ key: r, label: ROLES[r], icon: r === role ? <CheckOutlined /> : <span className="anticon" style={{ width: 14 }} /> })),
              onClick: ({ key }) => {
                if (key === role) return
                switchRole(key as RoleCode)
                navigate('/')
              },
            }}>
              <Button type="text" className="bravo-role-button" aria-label={`Chuyển vai trò, đang dùng ${ROLES[role]}`} icon={<SwapOutlined />}>
                {screens.sm && <>{ROLES[role]} <DownOutlined style={{ fontSize: 10 }} /></>}
              </Button>
            </Dropdown>
          )}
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
              <Avatar size={32} className="bravo-avatar">{initials(me?.fullName)}</Avatar>
              {screens.sm && <span style={{ fontWeight: 600 }}>{me?.fullName}</span>}
              {screens.md && role && roles.length === 1 && <span className="bravo-header-muted">· {ROLES[role]}</span>}
            </Button>
          </Dropdown>
        </Header>
        <Content id="noi-dung" tabIndex={-1} className="bravo-content">
          {/* Đổi vai trò: dựng lại trang để không giữ trạng thái của vai trò trước */}
          <Outlet key={role} />
        </Content>
      </Layout>
    </Layout>
  )
}

/** Logo trên nền teal đậm: biểu tượng giữ màu gốc trong ô trắng, tên viết chữ trắng (logo gốc chữ đen sẽ chìm). */
function Brand({ iconOnly }: { iconOnly?: boolean }) {
  return (
    <span className="bravo-brand">
      <span><img src={logoIcon} alt="" width={30} height={30} style={{ display: 'block' }} /></span>
      {!iconOnly && <span>BRAVO LMS</span>}
    </span>
  )
}
