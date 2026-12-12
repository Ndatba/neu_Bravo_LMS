import type { ReactNode } from 'react'
import {
  AppstoreOutlined, AuditOutlined, BarChartOutlined, BookOutlined, CalendarOutlined, CheckSquareOutlined,
  ClusterOutlined, CommentOutlined, FileTextOutlined, FolderOpenOutlined, HomeOutlined, NodeIndexOutlined,
  ReadOutlined, ScheduleOutlined, TagsOutlined, SendOutlined, TeamOutlined, UserOutlined,
} from '@ant-design/icons'
import { hasAnyRole, type RoleCode } from './auth/roles'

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
      { path: '/my/tasks', label: 'Nhiệm vụ được giao', icon: <CheckSquareOutlined /> },
      { path: '/my/courses', label: 'Khóa học của tôi', icon: <ReadOutlined /> },
      { path: '/explore', label: 'Khám phá khóa học', icon: <AppstoreOutlined /> },
      { path: '/my/schedule', label: 'Lịch học', icon: <CalendarOutlined /> },
      { path: '/documents', label: 'Kho tài liệu', icon: <FolderOpenOutlined />, roles: ['EMP', 'INS', 'TM'] },
      { path: '/forum', label: 'Diễn đàn', icon: <CommentOutlined />, roles: ['EMP', 'INS', 'TM'] },
      { path: '/my/profile', label: 'Hồ sơ đào tạo', icon: <UserOutlined /> },
    ],
  },
  {
    key: 'teach',
    label: 'Giảng dạy',
    roles: ['INS'],
    items: [
      { path: '/teach/courses', label: 'Khóa học phụ trách', icon: <BookOutlined />, sprint: 'S2' },
      { path: '/teach/documents', label: 'Tài liệu của tôi', icon: <FileTextOutlined /> },
      { path: '/teach/schedule', label: 'Lịch dạy', icon: <CalendarOutlined /> },
      { path: '/teach/classes', label: 'Lớp phụ trách', icon: <ScheduleOutlined /> },
      { path: '/teach/grading', label: 'Chấm bài', icon: <AuditOutlined /> },
      { path: '/teach/reports', label: 'Báo cáo lớp', icon: <BarChartOutlined /> },
    ],
  },
  {
    key: 'manage',
    label: 'Quản lý đào tạo',
    roles: ['TM'],
    items: [
      { path: '/manage/courses', label: 'Khóa học và duyệt', icon: <BookOutlined />, sprint: 'S2–S3' },
      { path: '/manage/categories', label: 'Danh mục khóa học', icon: <TagsOutlined />, sprint: 'S2' },
      { path: '/manage/documents', label: 'Tài liệu và duyệt', icon: <FileTextOutlined /> },
      { path: '/manage/document-categories', label: 'Danh mục tài liệu', icon: <TagsOutlined /> },
      { path: '/manage/paths', label: 'Chương trình đào tạo', icon: <NodeIndexOutlined /> },
      { path: '/manage/classes', label: 'Lớp Blended', icon: <ScheduleOutlined /> },
      { path: '/manage/schedule', label: 'Lịch đào tạo', icon: <CalendarOutlined /> },
      { path: '/manage/assign', label: 'Giao học / mở đăng ký', icon: <SendOutlined /> },
      { path: '/manage/reports', label: 'Báo cáo', icon: <BarChartOutlined /> },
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
]

/**
 * Menu hiển thị cho người dùng: mục có `roles` riêng thì xét theo đó (vd. Kho tài liệu cho cả NV, GV, QLĐT),
 * còn lại theo vai trò của nhóm; bỏ nhóm không còn mục nào.
 */
export function visibleMenu(userRoles: readonly string[] | undefined): MenuGroup[] {
  return MENU.map((g) => ({ ...g, items: g.items.filter((i) => hasAnyRole(userRoles, i.roles ?? g.roles)) }))
    .filter((g) => g.items.length > 0)
}

/** Mọi mục menu kèm vai trò hiệu lực (vai trò của mục, nếu không có thì của nhóm). */
export const ALL_ENTRIES: (MenuEntry & { allowed?: RoleCode[] })[] = MENU.flatMap((g) =>
  g.items.map((i) => ({ ...i, allowed: i.roles ?? g.roles })),
)

/** Cấp cha của breadcrumb ở trang chi tiết: mục menu đầu tiên trong `paths` mà người dùng được vào. */
export function menuParent(userRoles: readonly string[] | undefined, ...paths: string[]): [label: string, path: string] {
  const entries = paths.map((p) => ALL_ENTRIES.find((e) => e.path === p)!)
  const e = entries.find((x) => hasAnyRole(userRoles, x.allowed)) ?? entries[entries.length - 1]
  return [e.label, e.path]
}
