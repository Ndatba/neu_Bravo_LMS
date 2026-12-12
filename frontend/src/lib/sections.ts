import type { RoleCode } from '../auth/roles'

type Tab = [label: string, path: string]

// Tab của các mục menu gồm nhiều trang (đặc tả điều hướng: QL-02, QL-04, QL-07, GV-03)
export const COURSE_TABS: Tab[] = [['Danh sách khóa', '/manage/courses'], ['Danh mục khóa đào tạo', '/manage/categories']]
export const CLASS_TABS: Tab[] = [['Danh sách lớp', '/manage/classes'], ['Lịch đào tạo', '/manage/schedule']]
export const documentTabs = (role?: RoleCode): Tab[] | undefined =>
  role === 'TM' ? [['Tất cả tài liệu', '/manage/documents'], ['Danh mục tài liệu', '/manage/document-categories'], ['Tra cứu', '/documents']]
    : role === 'INS' ? [['Tra cứu tài liệu', '/documents'], ['Tài liệu của tôi', '/teach/documents']]
      : undefined
