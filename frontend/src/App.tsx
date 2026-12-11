import { Route, Routes } from 'react-router-dom'
import NotificationsPage from './pages/notifications/NotificationsPage'
import AppLayout from './layouts/AppLayout'
import RequireAuth from './auth/RequireAuth'
import LoginPage from './pages/LoginPage'
import HomePage from './pages/HomePage'
import PlaceholderPage from './pages/PlaceholderPage'
import { ForbiddenPage, NotFoundPage } from './pages/ErrorPages'
import { ALL_ENTRIES } from './menu'
import AccountPage from './pages/AccountPage'
import UsersPage from './pages/admin/UsersPage'
import OrgPage from './pages/admin/OrgPage'
import AuditPage from './pages/admin/AuditPage'
import CategoriesPage from './pages/courses/CategoriesPage'
import CoursesPage from './pages/courses/CoursesPage'
import CourseDetailPage from './pages/courses/CourseDetailPage'
import CourseEditorPage from './pages/courses/CourseEditorPage'
import LibraryPage from './pages/documents/LibraryPage'
import ManageDocumentsPage from './pages/documents/ManageDocumentsPage'
import DocumentDetailPage from './pages/documents/DocumentDetailPage'
import PathsPage from './pages/training/PathsPage'
import PathDetailPage from './pages/training/PathDetailPage'
import ClassesPage from './pages/training/ClassesPage'
import ClassDetailPage from './pages/training/ClassDetailPage'
import AssignPage from './pages/training/AssignPage'
import AssignWizard from './pages/training/AssignWizard'
import ExplorePage from './pages/learning/ExplorePage'
import CatalogCoursePage from './pages/learning/CatalogCoursePage'
import MyCoursesPage from './pages/learning/MyCoursesPage'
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
import MyProfilePage from './pages/reports/MyProfilePage'

// Trang đã làm; mục menu chưa có ở đây hiển thị trang chờ
const PAGES: Record<string, JSX.Element> = {
  '/admin/users': <UsersPage />,
  '/admin/org': <OrgPage />,
  '/admin/audit': <AuditPage />,
  '/manage/courses': <CoursesPage />,
  '/manage/categories': <CategoriesPage />,
  '/teach/courses': <CoursesPage />,
  '/documents': <LibraryPage />,
  '/manage/documents': <ManageDocumentsPage />,
  '/teach/documents': <ManageDocumentsPage />,
  '/manage/document-categories': <CategoriesPage type="DOCUMENT" />,
  '/manage/paths': <PathsPage />,
  '/manage/classes': <ClassesPage />,
  '/teach/classes': <ClassesPage />,
  '/teach/grading': <GradingPage />,
  '/manage/assign': <AssignPage />,
  '/explore': <ExplorePage />,
  '/my/courses': <MyCoursesPage />,
  '/my/tasks': <MyTasksPage />,
  '/my/schedule': <SchedulePage mode="my" />,
  '/teach/schedule': <SchedulePage mode="teach" />,
  '/manage/schedule': <SchedulePage mode="manage" />,
  '/forum': <ForumBoardsPage />,
  '/manage/reports': <ReportsPage />,
  '/teach/reports': <ClassReports title="Báo cáo lớp phụ trách" />,
  '/my/profile': <MyProfilePage />,
}

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireAuth />}>
        <Route element={<AppLayout />}>
          <Route index element={<HomePage />} />
          {/* Mỗi mục menu: trang thật nếu đã làm, ngược lại trang chờ ghi sprint dự kiến */}
          {ALL_ENTRIES.filter((e) => e.path !== '/').map((e) => (
            <Route key={e.path} element={<RequireAuth roles={e.allowed} />}>
              <Route path={e.path} element={PAGES[e.path] ?? <PlaceholderPage title={e.label} sprint={e.sprint} />} />
            </Route>
          ))}
          <Route path="/account" element={<AccountPage />} />
          <Route element={<RequireAuth roles={['TM', 'INS']} />}>
            <Route path="/courses/:id" element={<CourseDetailPage />} />
            <Route path="/courses/:id/versions/:vid" element={<CourseEditorPage />} />
            {/* Lớp: QLĐT mọi lớp, GV lớp được phân công (máy chủ kiểm tra) */}
            <Route path="/classes/:id" element={<ClassDetailPage />} />
          </Route>
          <Route element={<RequireAuth roles={['TM']} />}>
            <Route path="/paths/:id" element={<PathDetailPage />} />
            <Route path="/manage/assign/new" element={<AssignWizard />} />
          </Route>
          <Route element={<RequireAuth roles={['EMP']} />}>
            <Route path="/explore/:id" element={<CatalogCoursePage />} />
            {/* Trang học: máy chủ kiểm tra chủ ghi danh và trạng thái (403 hiển thị trên trang) */}
            <Route path="/learn/:id" element={<LearnPage />} />
            <Route path="/learn/:id/quiz/:attemptId" element={<QuizAttemptPage />} />
          </Route>
          <Route path="/notifications" element={<NotificationsPage />} />
          {/* Diễn đàn: máy chủ xét thành viên khóa/lớp (AT-12) */}
          <Route path="/forum/courses/:courseId" element={<ForumBoardPage />} />
          <Route path="/forum/courses/:courseId/classes/:classId" element={<ForumBoardPage />} />
          <Route path="/forum/topics/:id" element={<TopicPage />} />
          {/* Thông báo nhắc buổi học (học viên và GV) mở lịch của chính người đó */}
          <Route path="/schedule" element={<SchedulePage mode="my" />} />
          {/* Chi tiết tài liệu: máy chủ tự kiểm tra quyền xem (403 hiển thị ngay trên trang) */}
          <Route path="/documents/:id" element={<DocumentDetailPage />} />
          <Route path="/403" element={<ForbiddenPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  )
}
