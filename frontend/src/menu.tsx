import type { ReactNode } from 'react'
import {
  AppstoreOutlined, AuditOutlined, BarChartOutlined, BookOutlined, CalendarOutlined, CheckSquareOutlined,
  ClusterOutlined, CommentOutlined, FileTextOutlined, FolderOpenOutlined, HomeOutlined, NodeIndexOutlined,
  ReadOutlined, ScheduleOutlined, TagsOutlined, SendOutlined, TeamOutlined, UserOutlined,
} from '@ant-design/icons'
import type { RoleCode } from './auth/roles'

// Menu theo vai trò (NFR-U02). `sprint` = sprint dự kiến làm chức năng (BRAVO-LMS-Ke-Hoach-Trien-Khai.md).
export interface MenuEntry {
  path: string
  label: string
  icon: ReactNode
  roles?: RoleCode[]
  sprint?: string
}
export interface MenuGroup {
  key: string
  label: string
  roles?: RoleCode[]
  items: MenuEntry[]
}

export const MENU: MenuGroup[] = [
  { key: 'home', label: '', items: [{ path: '/', label: 'Trang chủ', icon: <HomeOutlined /> }] },
  {
    key: 'learn',
    label: 'Học tập',
    roles: ['EMP'],
    items: [
      { path: '/my/tasks', label: 'Nhiệm vụ được giao', icon: <CheckSquareOutlined />, sprint: 'S7' },
      { path: '/my/courses', label: 'Khóa học của tôi', icon: <ReadOutlined />, sprint: 'S7' },
      { path: '/explore', label: 'Khám phá khóa học', icon: <AppstoreOutlined />, sprint: 'S7' },
      { path: '/my/schedule', label: 'Lịch học', icon: <CalendarOutlined />, sprint: 'S9' },
      { path: '/documents', label: 'Kho tài liệu', icon: <FolderOpenOutlined />, sprint: 'S4' },
      { path: '/my/profile', label: 'Hồ sơ đào tạo', icon: <UserOutlined />, sprint: 'S11' },
    ],
  },
  {
    key: 'teach',
    label: 'Giảng dạy',
    roles: ['INS'],
    items: [
      { path: '/teach/courses', label: 'Khóa học phụ trách', icon: <BookOutlined />, sprint: 'S2' },
      { path: '/teach/classes', label: 'Lớp và lịch dạy', icon: <ScheduleOutlined />, sprint: 'S9' },
      { path: '/teach/grading', label: 'Chấm bài', icon: <AuditOutlined />, sprint: 'S8' },
    ],
  },
  {
    key: 'manage',
    label: 'Quản lý đào tạo',
    roles: ['TM'],
    items: [
      { path: '/manage/courses', label: 'Khóa học và duyệt', icon: <BookOutlined />, sprint: 'S2–S3' },
      { path: '/manage/categories', label: 'Danh mục khóa học', icon: <TagsOutlined />, sprint: 'S2' },
      { path: '/manage/paths', label: 'Chương trình đào tạo', icon: <NodeIndexOutlined />, sprint: 'S5' },
      { path: '/manage/classes', label: 'Lớp Blended', icon: <ScheduleOutlined />, sprint: 'S5' },
      { path: '/manage/assign', label: 'Giao học / mở đăng ký', icon: <SendOutlined />, sprint: 'S6' },
      { path: '/manage/reports', label: 'Báo cáo', icon: <BarChartOutlined />, sprint: 'S11' },
    ],
  },
  {
    key: 'admin',
    label: 'Quản trị hệ thống',
    roles: ['ADM'],
    items: [
      { path: '/admin/users', label: 'Tài khoản và vai trò', icon: <TeamOutlined />, sprint: 'S1' },
      { path: '/admin/org', label: 'Phòng ban, chức danh', icon: <ClusterOutlined />, sprint: 'S1' },
      { path: '/admin/audit', label: 'Nhật ký hoạt động', icon: <FileTextOutlined />, sprint: 'S1' },
    ],
  },
  {
    key: 'common',
    label: 'Chung',
    roles: ['INS', 'TM'],
    items: [{ path: '/forum', label: 'Diễn đàn', icon: <CommentOutlined />, sprint: 'S10' }],
  },
]

/** Mọi mục menu kèm vai trò hiệu lực (vai trò của mục, nếu không có thì của nhóm). */
export const ALL_ENTRIES: (MenuEntry & { allowed?: RoleCode[] })[] = MENU.flatMap((g) =>
  g.items.map((i) => ({ ...i, allowed: i.roles ?? g.roles })),
)
