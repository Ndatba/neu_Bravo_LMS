import { Navigate, Route, Routes } from 'react-router-dom'
import NotificationsPage from './pages/notifications/NotificationsPage'
import AppLayout from './layouts/AppLayout'
import RequireAuth from './auth/RequireAuth'
import type { RoleCode } from './auth/roles'
import LoginPage from './pages/LoginPage'
import HomePage from './pages/HomePage'
import { ForbiddenPage, NotFoundPage } from './pages/ErrorPages'
import AccountPage from './pages/AccountPage'
import UsersPage from './pages/admin/UsersPage'
import { DepartmentsPage, PositionsPage } from './pages/admin/OrgPage'
import AuditPage from './pages/admin/AuditPage'
import CategoriesPage from './pages/courses/CategoriesPage'
import CoursesPage from './pages/courses/CoursesPage'
import CourseDetailPage from './pages/courses/CourseDetailPage'
import CourseEditorPage from './pages/courses/CourseEditorPage'
import ReviewsPage from './pages/courses/ReviewsPage'
import LibraryPage from './pages/documents/LibraryPage'
import ManageDocumentsPage from './pages/documents/ManageDocumentsPage'
import DocumentDetailPage from './pages/documents/DocumentDetailPage'
import PathsPage from './pages/training/PathsPage'
import PathDetailPage from './pages/training/PathDetailPage'
import ClassesPage from './pages/training/ClassesPage'
import ClassDetailPage from './pages/training/ClassDetailPage'
import AssignPage from './pages/training/AssignPage'
import AssignWizard from './pages/training/AssignWizard'
import EnrollmentsPage from './pages/training/EnrollmentsPage'
import ExplorePage from './pages/learning/ExplorePage'
import CatalogCoursePage from './pages/learning/CatalogCoursePage'
import MyCoursesPage from './pages/learning/MyCoursesPage'
import MyPathsPage from './pages/learning/MyPathsPage'
import MyTasksPage from './pages/learning/MyTasksPage'
import LearnPage from './pages/learning/LearnPage'
import QuizAttemptPage from './pages/learning/QuizAttemptPage'
import GradingPage from './pages/learning/GradingPage'
import SchedulePage from './pages/learning/SchedulePage'
import ForumBoardsPage from './pages/forum/ForumBoardsPage'
import ForumBoardPage from './pages/forum/ForumBoardPage'
import TopicPage from './pages/forum/TopicPage'
import ReportsPage from './pages/reports/ReportsPage'
import ClassReports from './pages/reports/ClassReports'
import LearnersPage, { LearnerProfilePage } from './pages/reports/LearnersPage'
import MyProfilePage from './pages/reports/MyProfilePage'

// Trang theo vai trò. Mở bằng vai trò khác mà tài khoản cũng có thì RequireAuth tự chuyển vai trò.
const PAGES: [roles: RoleCode[], pages: Record<string, JSX.Element>][] = [
  [['EMP'], {
    '/explore': <ExplorePage />,
    '/explore/:id': <CatalogCoursePage />,
    '/my/courses': <MyCoursesPage />,
    '/my/paths': <MyPathsPage />,
    '/my/tasks': <MyTasksPage />,
    '/my/schedule': <SchedulePage mode="my" />,
    '/my/profile': <MyProfilePage />,
    // Trang học: máy chủ kiểm tra chủ ghi danh và trạng thái (403 hiển thị trên trang)
    '/learn/:id': <LearnPage />,
    '/learn/:id/quiz/:attemptId': <QuizAttemptPage />,
  }],
  [['INS'], {
    '/teach/courses': <CoursesPage />,
    '/teach/documents': <ManageDocumentsPage />,
    '/teach/classes': <ClassesPage />,
    '/teach/schedule': <SchedulePage mode="teach" />,
    '/teach/grading': <GradingPage />,
    '/teach/reports': <ClassReports title="Báo cáo lớp phụ trách" />,
  }],
  [['TM'], {
    '/manage/courses': <CoursesPage />,
    '/manage/categories': <CategoriesPage />,
    '/manage/reviews': <ReviewsPage />,
    '/manage/documents': <ManageDocumentsPage />,
    '/manage/document-categories': <CategoriesPage type="DOCUMENT" />,
    '/manage/paths': <PathsPage />,
    '/paths/:id': <PathDetailPage />,
    '/manage/assign': <AssignPage />,
    '/manage/assign/new': <AssignWizard />,
    '/manage/classes': <ClassesPage />,
    '/manage/schedule': <SchedulePage mode="manage" />,
    '/manage/enrollments': <EnrollmentsPage />,
    '/manage/profiles': <LearnersPage />,
    '/manage/profiles/:userId': <LearnerProfilePage />,
    '/manage/reports': <ReportsPage />,
  }],
  [['ADM'], {
    '/admin/users': <UsersPage />,
    '/admin/departments': <DepartmentsPage />,
    '/admin/positions': <PositionsPage />,
    '/admin/org': <Navigate to="/admin/departments" replace />,
    '/admin/audit': <AuditPage />,
  }],
  [['TM', 'INS'], {
    '/courses/:id': <CourseDetailPage />,
    '/courses/:id/versions/:vid': <CourseEditorPage />,
    // Lớp: QLĐT mọi lớp, GV lớp được phân công (máy chủ kiểm tra)
    '/classes/:id': <ClassDetailPage />,
  }],
  // Thông báo nhắc buổi học (học viên và GV) mở lịch theo vai trò đang dùng
  [['EMP', 'INS', 'TM'], {
    '/documents': <LibraryPage />,
    // Chi tiết tài liệu, diễn đàn: máy chủ xét phạm vi và thành viên (403 hiển thị ngay trên trang)
    '/documents/:id': <DocumentDetailPage />,
    '/forum': <ForumBoardsPage />,
    '/forum/courses/:courseId': <ForumBoardPage />,
    '/forum/courses/:courseId/classes/:classId': <ForumBoardPage />,
    '/forum/topics/:id': <TopicPage />,
    '/schedule': <SchedulePage />,
  }],
]

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireAuth />}>
        <Route element={<AppLayout />}>
          <Route index element={<HomePage />} />
          {PAGES.map(([roles, pages]) => (
            <Route key={roles.join()} element={<RequireAuth roles={roles} />}>
              {Object.entries(pages).map(([path, element]) => <Route key={path} path={path} element={element} />)}
            </Route>
          ))}
          <Route path="/account" element={<AccountPage />} />
          <Route path="/notifications" element={<NotificationsPage />} />
          <Route path="/403" element={<ForbiddenPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  )
}
