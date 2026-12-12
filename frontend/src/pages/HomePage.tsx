import { useState, type ReactNode } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Button, Card, Col, Row, Typography } from 'antd'
import { useAuditLogs, useDepartments, usePositions, useUsers } from '../api/admin'
import { useMe } from '../api/auth'
import { useSchedule } from '../api/blended'
import { useCourses, usePendingReviews } from '../api/courses'
import { useManagedDocuments } from '../api/documents'
import { useGrading, useMyCourses, useMyTasks } from '../api/learning'
import { useDashboard } from '../api/reports'
import { useClasses } from '../api/training'
import type { MyCourseItem, ScheduleEvent } from '../api/types'
import { useActiveRole } from '../auth/activeRole'
import { ROLES, type RoleCode } from '../auth/roles'
import DueDate from '../components/DueDate'
import { KpiRow } from '../components/KpiCard'
import PageHeader from '../components/PageHeader'
import ProgressCell from '../components/ProgressCell'
import StatRow from '../components/StatRow'
import TaskList from '../components/TaskList'
import { AUDIT_ACTIONS, deliveryMode } from '../lib/labels'
import dayjs, { APP_TZ, fmtDate, fmtDateTime } from '../lib/time'
import { EventDrawer, EventList, MonthGrid, groupByDay, useMonth } from './learning/scheduleEvents'

const HOME: Record<RoleCode, () => ReactNode> = {
  EMP: () => <LearnerHome />,
  INS: () => <TeacherHome />,
  TM: () => <ManagerHome />,
  ADM: () => <AdminHome />,
}

/** Tổng quan của vai trò đang dùng (NV-01, GV-01, QL-01, QT-01): chỉ số, việc cần làm, lịch. Chỉ đọc các API đã có. */
export default function HomePage() {
  const { data: me } = useMe()
  const role = useActiveRole()
  const navigate = useNavigate()
  if (!me || !role) return null
  return (
    <div className="bravo-stack">
      <PageHeader title={role === 'TM' ? 'Tổng quan đào tạo' : 'Tổng quan'} sub={[`Xin chào, ${me.fullName}`, me.departmentName].filter(Boolean).join(' · ')}
        actions={role === 'TM' ? <>
          <Button onClick={() => navigate('/manage/classes')}>Lớp đào tạo</Button>
          <Button onClick={() => navigate('/manage/courses')}>Khóa học</Button>
          <Button type="primary" onClick={() => navigate('/manage/assign/new')}>Giao học</Button>
        </> : role === 'ADM' ? <Button onClick={() => navigate('/admin/audit')}>Xem nhật ký</Button> : undefined} />
      {HOME[role]()}
    </div>
  )
}

const TwoColumns = ({ main, side }: { main: ReactNode; side: ReactNode }) => (
  <Row gutter={[16, 16]}>
    <Col xs={24} xl={16}><div className="bravo-stack">{main}</div></Col>
    <Col xs={24} xl={8}><div className="bravo-stack">{side}</div></Col>
  </Row>
)

// ───────── Nhân viên ─────────

/** Quá hạn trước, rồi hạn gần nhất, rồi khóa đang học dở. */
const urgency = (a: MyCourseItem, b: MyCourseItem) =>
  Number(b.isOverdue) - Number(a.isOverdue)
  || (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')
  || (b.lastAccessAt ?? '').localeCompare(a.lastAccessAt ?? '')

function LearnerHome() {
  const mine = useMyCourses({})
  const courses = { ...mine, data: mine.data?.filter((c) => c.status === 'NOT_STARTED' || c.status === 'IN_PROGRESS') }
  const count = (match: (c: MyCourseItem) => boolean) => mine.data?.filter(match).length
  const tasks = useMyTasks()
  const paths = tasks.data?.paths.filter((p) => !p.isCompleted)
  return (
    <>
    <StatRow stats={[
      { label: 'Đang học', value: count((c) => c.status === 'IN_PROGRESS') },
      { label: 'Chưa bắt đầu', value: count((c) => c.status === 'NOT_STARTED') },
      { label: 'Lượt hoàn thành', value: count((c) => c.status === 'COMPLETED') },
      { label: 'Quá hạn', value: count((c) => c.isOverdue), alarm: true },
    ]} />
    <TwoColumns
      main={<>
        <TaskList title="Việc cần làm" all="/my/tasks" empty="Không có khóa nào đang học. Xem Khám phá khóa học để tự đăng ký." error={courses.error} onRetry={() => courses.refetch()}
          items={courses.data && [...courses.data].sort(urgency).map((c) => ({
            key: c.enrollmentId, title: `${c.courseCode} – ${c.courseName}`, to: `/learn/${c.enrollmentId}`,
            context: <>{c.classCode ? `Lớp ${c.classCode}` : deliveryMode(c.deliveryMode)} · {c.dueDate && 'hạn '}<DueDate date={c.dueDate} overdue={c.isOverdue} none="không hạn" /></>,
            action: c.status === 'NOT_STARTED' ? 'Bắt đầu học' : 'Học tiếp',
          }))} />
        {!!paths?.length && (
          <Card size="small" title="Tiến độ chương trình" extra={<Link to="/my/paths">Xem tất cả</Link>}>
            <ul className="bravo-plain-list">
              {paths.slice(0, 5).map((p) => (
                <li key={p.trainingAssignmentId} className="bravo-work-item">
                  <div>
                    {p.code} – {p.name}
                    <div className="bravo-sub">Đạt {p.passedRequiredCount}/{p.requiredCount} khóa bắt buộc · {p.dueDate && 'hạn '}<DueDate date={p.dueDate} overdue={p.isOverdue} none="không hạn" /></div>
                  </div>
                  <ProgressCell value={p.percent} width={160} />
                </li>
              ))}
            </ul>
          </Card>
        )}
      </>}
      side={<UpcomingEvents title="Buổi học 7 ngày tới" role="LEARNER" all="/my/schedule" />}
    />
    </>
  )
}

function UpcomingEvents({ title, role, all }: { title: string; role: string; all: string }) {
  const today = dayjs().tz(APP_TZ)
  const { data, isLoading, error, refetch } = useSchedule(today.format('YYYY-MM-DD'), today.add(6, 'day').format('YYYY-MM-DD'))
  const [open, setOpen] = useState<ScheduleEvent | null>(null)
  const items = data?.filter((e) => e.kind !== 'DUE' && e.role === role && e.status !== 'CANCELLED') ?? []
  return (
    <Card size="small" title={title} loading={isLoading} extra={<Link to={all}>Mở lịch</Link>}>
      {error ? <BlockError error={error} onRetry={() => refetch()} /> : <EventList items={items.slice(0, 5)} onOpen={setOpen} showDate empty="Không có buổi nào trong 7 ngày tới." />}
      <EventDrawer e={open} onClose={() => setOpen(null)} />
    </Card>
  )
}

const BlockError = ({ error, onRetry }: { error: Error; onRetry: () => void }) => (
  <div className="bravo-danger" role="alert">{error.message} <Button size="small" onClick={onRetry}>Thử lại</Button></div>
)

// ───────── Giảng viên ─────────

function TeacherHome() {
  const grading = useGrading({ page: 1, pageSize: 5, status: 'SUBMITTED' })
  const classes = useClasses({ page: 1, pageSize: 50 })
  const running = classes.data?.items.filter((c) => c.status === 'SCHEDULED' || c.status === 'IN_PROGRESS')
  const courses = useCourses({ page: 1, pageSize: 100 })
  const drafts = courses.data?.items.filter((c) => c.latestVersionStatus === 'DRAFT')
  return (
    <>
    <StatRow stats={[
      { label: 'Khóa học phụ trách', value: courses.data?.total, to: '/teach/courses' },
      { label: 'Phiên bản chờ duyệt', value: courses.data?.items.filter((c) => c.latestVersionStatus === 'PENDING').length },
      { label: 'Lớp phụ trách', value: classes.data?.total, to: '/teach/classes' },
      { label: 'Bài chờ chấm', value: grading.data?.total, to: '/teach/grading' },
    ]} />
    <TwoColumns
      main={<>
        <TaskList title="Bài chờ chấm" all="/teach/grading" empty="Không có bài nào chờ chấm." total={grading.data?.total} error={grading.error} onRetry={() => grading.refetch()}
          items={grading.data?.items.map((g) => ({
            key: g.submissionId, title: `${g.fullName} – ${g.activityTitle}`, to: '/teach/grading', action: 'Chấm bài',
            context: `${g.classCode ?? g.courseCode} · nộp ${fmtDateTime(g.submittedAt)}${g.isLate ? ' · nộp muộn' : ''}`,
          }))} />
        <TaskList title="Phiên bản đang soạn" all="/teach/courses" empty="Không có phiên bản nháp nào." error={courses.error} onRetry={() => courses.refetch()}
          items={drafts?.map((c) => ({
            key: c.courseId, title: `${c.code} – ${c.name}`, to: c.latestVersionId ? `/courses/${c.courseId}/versions/${c.latestVersionId}` : `/courses/${c.courseId}`,
            action: 'Soạn tiếp', context: `Phiên bản ${c.latestVersionNo} · ${deliveryMode(c.deliveryMode)}`,
          }))} />
        <TaskList title="Lớp phụ trách" all="/teach/classes" empty="Không có lớp nào sắp diễn ra." error={classes.error} onRetry={() => classes.refetch()}
          items={running?.map((c) => ({
            key: c.classId, title: `${c.code} – ${c.name}`, to: `/classes/${c.classId}`, action: 'Mở lớp',
            context: `${c.courseCode} · ${fmtDate(c.startDate)} – ${fmtDate(c.endDate)} · ${c.enrolledCount} học viên${c.nextSessionAt ? ` · buổi kế ${fmtDateTime(c.nextSessionAt)}` : ''}`,
          }))} />
      </>}
      side={<UpcomingEvents title="Buổi dạy 7 ngày tới" role="TEACHER" all="/teach/schedule" />}
    />
    </>
  )
}

// ───────── Quản lý đào tạo ─────────

function ManagerHome() {
  const reviews = usePendingReviews()
  const docs = useManagedDocuments({ page: 1, pageSize: 5, pendingReview: true })
  const dashboard = useDashboard({})
  const drafts = useClasses({ page: 1, pageSize: 5, status: 'DRAFT' })
  return (
    <TwoColumns
        main={<>
          <TaskList title="Khóa học chờ duyệt" all="/manage/reviews" empty="Không có phiên bản nào chờ duyệt." error={reviews.error} onRetry={() => reviews.refetch()}
            items={reviews.data?.map((r) => ({
              key: r.courseVersionId, title: `${r.courseCode} – ${r.courseName}`, to: `/courses/${r.courseId}/versions/${r.courseVersionId}`, action: 'Xem để duyệt',
              context: `Phiên bản ${r.versionNo}${r.submittedBy ? ` · ${r.submittedBy}` : ''}${r.submittedAt ? ` gửi ${fmtDateTime(r.submittedAt)}` : ''}`,
            }))} />
          <TaskList title="Tài liệu chờ duyệt" all="/manage/reviews?tab=documents" empty="Không có tài liệu nào chờ duyệt." total={docs.data?.total} error={docs.error} onRetry={() => docs.refetch()}
            items={docs.data?.items.map((d) => ({
              key: d.documentId, title: d.title, to: `/documents/${d.documentId}`, action: 'Xem để duyệt',
              context: [d.categoryName, d.openVersionNo && `phiên bản ${d.openVersionNo}`, d.ownerName].filter(Boolean).join(' · '),
            }))} />
          <TaskList title="Lớp chưa đủ lịch" all="/manage/classes?status=DRAFT" empty="Không có lớp nháp nào." total={drafts.data?.total} error={drafts.error} onRetry={() => drafts.refetch()}
            items={drafts.data?.items.map((c) => ({
              key: c.classId, title: `${c.code} – ${c.name}`, to: `/classes/${c.classId}`, action: 'Lập lịch',
              context: `${c.courseCode} · ${fmtDate(c.startDate)} – ${fmtDate(c.endDate)} · ${c.sessionCount} buổi`,
            }))} />
          <KpiRow half kpis={dashboard.data?.kpis} error={dashboard.error} onRetry={() => dashboard.refetch()} />
        </>}
        side={<MonthSide />}
      />
  )
}

/** Lịch tháng thu gọn của mọi lớp, kèm danh sách buổi của ngày đang chọn. */
function MonthSide() {
  const { month, selected, from, to, select } = useMonth()
  const { data = [], isFetching, error, refetch } = useSchedule(from, to, true)
  const [open, setOpen] = useState<ScheduleEvent | null>(null)
  return (
    <Card size="small" title={`Lịch đào tạo tháng ${month.format('MM/YYYY')}`} extra={<Link to="/manage/schedule">Mở lịch</Link>}>
      {error ? <BlockError error={error} onRetry={() => refetch()} /> : (
        <>
          <MonthGrid compact month={month} selected={selected} events={data} loading={isFetching} onSelect={select} />
          <Typography.Title level={3} className="bravo-card-title" style={{ textTransform: 'capitalize', marginTop: 12 }}>{selected.format('dddd, DD/MM')}</Typography.Title>
          <EventList items={groupByDay(data).get(selected.format('YYYY-MM-DD')) ?? []} onOpen={setOpen} empty="Không có buổi học trong ngày." />
        </>
      )}
      <EventDrawer e={open} onClose={() => setOpen(null)} />
    </Card>
  )
}

// ───────── Quản trị hệ thống ─────────

function AdminHome() {
  const locked = useUsers({ page: 1, pageSize: 5, status: 'LOCKED' })
  const audit = useAuditLogs({ page: 1, pageSize: 5 })
  const users = useUsers({ page: 1, pageSize: 1 })
  const depts = useDepartments()
  const positions = usePositions()
  const byRole: Record<RoleCode, number | undefined> = {
    EMP: useUsers({ page: 1, pageSize: 1, role: 'EMP' }).data?.total,
    INS: useUsers({ page: 1, pageSize: 1, role: 'INS' }).data?.total,
    TM: useUsers({ page: 1, pageSize: 1, role: 'TM' }).data?.total,
    ADM: useUsers({ page: 1, pageSize: 1, role: 'ADM' }).data?.total,
  }
  return (
    <>
    <StatRow stats={[
      { label: 'Tài khoản', value: users.data?.total, to: '/admin/users' },
      { label: 'Bị khóa', value: locked.data?.total, to: '/admin/users?status=LOCKED', alarm: true },
      { label: 'Phòng ban đang dùng', value: depts.data?.length, to: '/admin/departments' },
      { label: 'Chức danh đang dùng', value: positions.data?.length, to: '/admin/positions' },
    ]} />
    <Card size="small" title="Tài khoản theo vai trò" extra={<span className="bravo-sub">Một tài khoản có thể có nhiều vai trò</span>}>
      <div className="bravo-stat-row">
        {(Object.keys(byRole) as RoleCode[]).map((r) => <div key={r}><Link to={`/admin/users?role=${r}`}>{ROLES[r]}</Link>: <strong>{byRole[r] ?? '…'}</strong></div>)}
      </div>
    </Card>
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={12}>
        <TaskList title="Tài khoản bị khóa" all="/admin/users?status=LOCKED" empty="Không có tài khoản nào bị khóa." total={locked.data?.total} error={locked.error} onRetry={() => locked.refetch()}
          items={locked.data?.items.map((u) => ({
            key: u.userId, title: `${u.fullName} (${u.username})`, to: '/admin/users?status=LOCKED', context: `${u.employeeCode} · ${u.departmentName}`,
          }))} />
      </Col>
      <Col xs={24} xl={12}>
        <TaskList title="Nhật ký mới nhất" all="/admin/audit" empty="Chưa có thao tác nào." error={audit.error} onRetry={() => audit.refetch()}
          items={audit.data?.items.map((a) => ({
            key: a.auditLogId, title: AUDIT_ACTIONS[a.action] ?? a.action, to: '/admin/audit',
            context: [a.fullName ?? a.username ?? 'Hệ thống', fmtDateTime(a.createdAt), a.note].filter(Boolean).join(' · '),
          }))} />
      </Col>
    </Row>
    </>
  )
}
