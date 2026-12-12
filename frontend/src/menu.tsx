import type { ReactNode } from 'react'
import {
  ApartmentOutlined, AppstoreOutlined, AuditOutlined, BarChartOutlined, BookOutlined, CalendarOutlined, CommentOutlined,
  FileTextOutlined, FolderOpenOutlined, HomeOutlined, IdcardOutlined, NodeIndexOutlined, ProfileOutlined, ReadOutlined,
  SafetyCertificateOutlined, ScheduleOutlined, SendOutlined, SolutionOutlined, TeamOutlined,
} from '@ant-design/icons'
import type { RoleCode } from './auth/roles'

// Menu theo vai trò đang sử dụng (docs/dac-ta-dieu-huong.md mục 2–5). Trong ngoặc là mã màn hình của đặc tả.
export interface MenuEntry {
  path: string
  label: string
  icon: ReactNode
  /** Trang con, trang chi tiết thuộc mục này: menu vẫn sáng mục cha. */
  also?: string[]
}
export interface MenuGroup {
  label: string
  items: MenuEntry[]
}

const home = (label = 'Tổng quan', also?: string[]): MenuGroup =>
  ({ label: 'Tổng quan', items: [{ path: '/', label, icon: <HomeOutlined />, also }] })
const FORUM: MenuEntry = { path: '/forum', label: 'Diễn đàn', icon: <CommentOutlined /> }

export const MENU: Record<RoleCode, MenuGroup[]> = {
  EMP: [
    home('Tổng quan', ['/my/tasks']), // NV-01
    {
      label: 'Học tập',
      items: [
        { path: '/explore', label: 'Khám phá khóa học', icon: <AppstoreOutlined /> }, // NV-02
        { path: '/my/courses', label: 'Khóa học của tôi', icon: <ReadOutlined />, also: ['/learn'] }, // NV-03
        { path: '/my/paths', label: 'Chương trình đào tạo', icon: <NodeIndexOutlined /> }, // NV-04
        { path: '/my/schedule', label: 'Lịch học', icon: <CalendarOutlined />, also: ['/schedule'] }, // NV-05
      ],
    },
    { label: 'Tri thức', items: [{ path: '/documents', label: 'Kho tài liệu', icon: <FolderOpenOutlined /> }, FORUM] }, // NV-06, NV-07
    { label: 'Kết quả', items: [{ path: '/my/profile', label: 'Hồ sơ đào tạo', icon: <IdcardOutlined /> }] }, // NV-08
  ],
  INS: [
    home(), // GV-01
    {
      label: 'Nội dung đào tạo',
      items: [
        { path: '/teach/courses', label: 'Khóa học phụ trách', icon: <BookOutlined />, also: ['/courses'] }, // GV-02
        { path: '/documents', label: 'Kho tài liệu', icon: <FolderOpenOutlined />, also: ['/teach/documents'] }, // GV-03
      ],
    },
    {
      label: 'Giảng dạy',
      items: [
        { path: '/teach/classes', label: 'Lớp đào tạo phụ trách', icon: <ScheduleOutlined />, also: ['/classes'] }, // GV-04
        { path: '/teach/schedule', label: 'Lịch giảng dạy', icon: <CalendarOutlined />, also: ['/schedule'] }, // GV-05
        { path: '/teach/grading', label: 'Chấm bài', icon: <AuditOutlined /> }, // GV-06
      ],
    },
    { label: 'Trao đổi và theo dõi', items: [FORUM, { path: '/teach/reports', label: 'Báo cáo', icon: <BarChartOutlined /> }] }, // GV-07, GV-08
  ],
  TM: [
    home('Tổng quan đào tạo'), // QL-01
    {
      label: 'Quản lý nội dung',
      items: [
        { path: '/manage/courses', label: 'Khóa học', icon: <BookOutlined />, also: ['/manage/categories', '/courses'] }, // QL-02
        { path: '/manage/reviews', label: 'Kiểm duyệt nội dung', icon: <SafetyCertificateOutlined /> }, // QL-03
        { path: '/manage/documents', label: 'Kho tài liệu', icon: <FolderOpenOutlined />, also: ['/manage/document-categories', '/documents'] }, // QL-04
      ],
    },
    {
      label: 'Tổ chức đào tạo',
      items: [
        { path: '/manage/paths', label: 'Chương trình đào tạo', icon: <NodeIndexOutlined />, also: ['/paths'] }, // QL-05
        { path: '/manage/assign', label: 'Phân công đào tạo', icon: <SendOutlined /> }, // QL-06
        { path: '/manage/classes', label: 'Lớp đào tạo', icon: <ScheduleOutlined />, also: ['/manage/schedule', '/classes', '/schedule'] }, // QL-07
        { path: '/manage/enrollments', label: 'Quản lý ghi danh', icon: <SolutionOutlined /> }, // QL-08
      ],
    },
    {
      label: 'Theo dõi và đánh giá',
      items: [
        FORUM, // QL-09
        { path: '/manage/profiles', label: 'Hồ sơ đào tạo', icon: <IdcardOutlined /> }, // QL-10
        { path: '/manage/reports', label: 'Báo cáo thống kê', icon: <BarChartOutlined /> }, // QL-11
      ],
    },
  ],
  ADM: [
    home(), // QT-01
    {
      label: 'Quản trị tổ chức',
      items: [
        { path: '/admin/users', label: 'Tài khoản', icon: <TeamOutlined /> }, // QT-02
        { path: '/admin/departments', label: 'Phòng ban', icon: <ApartmentOutlined /> }, // QT-03
        { path: '/admin/positions', label: 'Chức danh', icon: <ProfileOutlined /> }, // QT-04
      ],
    },
    { label: 'Giám sát hệ thống', items: [{ path: '/admin/audit', label: 'Nhật ký hoạt động', icon: <FileTextOutlined /> }] }, // QT-05
  ],
}

const entriesOf = (role?: RoleCode) => (role ? MENU[role].flatMap((g) => g.items) : [])

/** Mục menu đang chọn: tiền tố dài nhất của trang hiện tại, tính cả `also` (vd. /classes/3 → Lớp đào tạo). */
export function selectedEntry(role: RoleCode | undefined, pathname: string): string | undefined {
  if (pathname === '/') return '/'
  return entriesOf(role)
    .flatMap((e) => [e.path, ...(e.also ?? [])].map((p) => ({ key: e.path, p })))
    .filter(({ p }) => p !== '/' && (pathname === p || pathname.startsWith(p + '/')))
    .sort((x, y) => y.p.length - x.p.length)[0]?.key
}

/** Cấp cha của breadcrumb ở trang chi tiết: mục đầu tiên trong `paths` có ở menu của vai trò đang dùng. */
export function menuParent(role: RoleCode | undefined, ...paths: string[]): [label: string, path: string] {
  const e = paths.map((p) => entriesOf(role).find((x) => x.path === p)).find(Boolean)
  return e ? [e.label, e.path] : ['Tổng quan', '/']
}
