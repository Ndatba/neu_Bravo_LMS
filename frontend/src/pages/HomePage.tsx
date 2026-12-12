import { useState, type ReactNode } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Button, Card, Col, Row, Skeleton, Typography } from 'antd'
import { CheckCircleFilled, PlayCircleFilled } from '@ant-design/icons'
import { useAuditLogs, useDepartments, usePositions, useUsers } from '../api/admin'
import { useMe } from '../api/auth'
import { useSchedule } from '../api/blended'
import { useCourses, usePendingReviews } from '../api/courses'
import { useManagedDocuments } from '../api/documents'
import { useGrading, useMyCourses, useMyTasks } from '../api/learning'
import { useDashboard } from '../api/reports'
import { useClasses } from '../api/training'
import type { MyCourseItem, ScheduleEvent, TaskPath, TaskPathCourse } from '../api/types'
import { useActiveRole } from '../auth/activeRole'
import { ROLES, type RoleCode } from '../auth/roles'
import DueDate from '../components/DueDate'
import { Hero, SessionRow, useHashScroll } from '../components/home'
import { KpiRow } from '../components/KpiCard'
import PageHeader from '../components/PageHeader'
import StatRow from '../components/StatRow'
import TaskList from '../components/TaskList'
import { callName, fmtRate } from '../lib/format'
import { AUDIT_ACTIONS, deliveryMode } from '../lib/labels'
import dayjs, { APP_TZ, fmtDate, fmtDateTime } from '../lib/time'
import { byUrgency } from './learning/PathCard'
import ScheduleCard from './learning/ScheduleCard'
import { EventDrawer, EventList, MonthGrid, groupByDay, useMonth } from './learning/scheduleEvents'

/** Tổng quan của vai trò đang dùng (NV-01, GV-01, QL-01, QT-01): việc kế tiếp, việc đang chờ và lịch. */
export default function HomePage() {
  const { data: me } = useMe()
  const role = useActiveRole()
  const navigate = useNavigate()
  if (!me || !role) return null
  if (role === 'EMP') return <div className="bravo-stack"><LearnerHome fullName={me.fullName} /></div>
  if (role === 'INS') return <div className="bravo-stack"><TeacherHome fullName={me.fullName} /></div>
  return (
    <div className="bravo-stack">
      <PageHeader title={role === 'TM' ? 'Tổng quan đào tạo' : 'Tổng quan'} sub={[`Xin chào, ${me.fullName}`, me.departmentName].filter(Boolean).join(' · ')}
        actions={role === 'TM' ? <>
          <Button onClick={() => navigate('/manage/classes')}>Lớp đào tạo</Button>
          <Button onClick={() => navigate('/manage/courses')}>Khóa học</Button>
          <Button type="primary" onClick={() => navigate('/manage/assign/new')}>Giao học</Button>
        </> : <Button onClick={() => navigate('/admin/audit')}>Xem nhật ký</Button>} />
      {role === 'TM' ? <ManagerHome /> : <AdminHome />}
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

/** Quá hạn trước, rồi hạn gần nhất, rồi khóa vừa học. */
const urgency = (a: MyCourseItem, b: MyCourseItem) =>
  Number(b.isOverdue) - Number(a.isOverdue)
  || (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')
  || (b.lastAccessAt ?? '').localeCompare(a.lastAccessAt ?? '')

// Động từ của bài kế tiếp: nút nói đúng việc sẽ làm
const NEXT_ACTION: Record<string, string> = { VIDEO: 'Xem video', DOCUMENT: 'Đọc tài liệu', QUIZ: 'Vào bài kiểm tra', ASSIGNMENT: 'Làm bài tập', SESSION: 'Xem buổi học' }

/** Buổi học hoặc buổi dạy chưa kết thúc, gần nhất trước, trong số ngày máy chủ cho phép hỏi một lần. */
const AHEAD_DAYS = 60
function useNextSessions(role: 'LEARNER' | 'TEACHER') {
  const now = dayjs().tz(APP_TZ)
  const schedule = useSchedule(now.format('YYYY-MM-DD'), now.add(AHEAD_DAYS, 'day').format('YYYY-MM-DD'))
  const sessions = schedule.data?.filter((e) => e.kind === 'SESSION' && e.role === role && e.status === 'PLANNED' && dayjs.utc(e.endTime).isAfter(now))
  return { schedule, sessions }
}

function LearnerHome({ fullName }: { fullName: string }) {
  const navigate = useNavigate()
  const mine = useMyCourses({ status: 'ACTIVE' })
  const tasks = useMyTasks()
  // Khóa mà lộ trình khuyên học sau khóa khác thì không đưa lên đầu, trừ khi đã quá hạn
  const later = new Set(tasks.data?.paths.flatMap((p) => p.courses.filter((c) => isLater(p, c)).map((c) => c.currentEnrollmentId)))
  const ready = mine.data && !tasks.isLoading
  const courses = ready ? [...mine.data].sort((a, b) =>
    Number(later.has(a.enrollmentId) && !a.isOverdue) - Number(later.has(b.enrollmentId) && !b.isOverdue) || urgency(a, b)) : undefined
  // Khóa còn bài làm được ngay đứng trước khóa chỉ còn chờ (vd. hết bài mở, chờ chấm)
  const first = courses?.find((c) => c.next) ?? courses?.[0]
  const others = courses?.filter((c) => c !== first)
  const paths = tasks.data && tasks.data.paths.filter((p) => !p.isCompleted).sort(byUrgency)
  const { schedule, sessions } = useNextSessions('LEARNER')
  const overdue = courses?.filter((c) => c.isOverdue).length
  useHashScroll(!mine.isLoading && !tasks.isLoading)

  return (
    <>
      <PageHeader title={`Chào ${callName(fullName)}${courses?.length ? `, bạn có ${courses.length} khóa đang học` : ''}`}
        sub={overdue ? <span className="bravo-danger">{overdue} khóa đã quá hạn</span> : undefined} />
      {mine.error ? <Card><BlockError error={mine.error} onRetry={() => mine.refetch()} /></Card>
        : !courses ? <Card><Skeleton active title={false} /></Card>
          : !first ? (
            <Hero label="Học tiếp" title="Bạn chưa có khóa nào đang học" side={<Button type="primary" size="large" onClick={() => navigate('/explore')}>Khám phá khóa học</Button>}>
              Chọn một khóa đang mở đăng ký để bắt đầu.
            </Hero>
          ) : (
            <Hero label={first.status === 'NOT_STARTED' ? 'Bắt đầu học' : 'Học tiếp'} title={first.courseName}
              progress={{ done: first.completedRequiredCount, total: first.requiredCount }}
              side={<>
                <Button type="primary" size="large" aria-label={`${(first.next && NEXT_ACTION[first.next.activityType]) ?? 'Mở khóa học'}: ${first.courseName}`}
                  onClick={() => navigate(`/learn/${first.enrollmentId}`)}>{(first.next && NEXT_ACTION[first.next.activityType]) ?? 'Mở khóa học'}</Button>
                <span className={first.isOverdue ? 'bravo-hero-late' : 'bravo-hero-label'}>{first.dueDate ? `${first.isOverdue ? 'Đã quá hạn' : 'Hạn'} ${fmtDate(first.dueDate)}` : 'Không có hạn'}</span>
              </>}>
              {first.next ? `Bài kế tiếp: ${first.next.title}` : 'Không còn bài nào mở lúc này.'}
            </Hero>
          )}
      <TwoColumns
        main={<>
          {tasks.error && <Card><BlockError error={tasks.error} onRetry={() => tasks.refetch()} /></Card>}
          {paths?.[0] && <PathSteps p={paths[0]} more={paths.length - 1} />}
          {!!others?.length && (
            <TaskList title={first ? 'Khóa khác đang học' : 'Khóa đang học'} all="/my/courses" empty="" onRetry={() => mine.refetch()}
              items={others.map((c) => ({
                key: c.enrollmentId, title: c.courseName, to: `/learn/${c.enrollmentId}`,
                context: <>{c.classCode ? `Lớp ${c.classCode}` : deliveryMode(c.deliveryMode)} · {c.completedRequiredCount}/{c.requiredCount} bài · {c.dueDate && 'hạn '}<DueDate date={c.dueDate} overdue={c.isOverdue} none="không hạn" /></>,
                action: c.status === 'NOT_STARTED' ? 'Bắt đầu học' : 'Học tiếp',
              }))} />
          )}
          {paths?.length === 0 && others?.length === 0 && (
            <Card size="small" title="Chương trình đào tạo" extra={<Link to="/my/paths">Xem tất cả</Link>}><div className="bravo-sub">Không có chương trình nào đang thực hiện.</div></Card>
          )}
        </>}
        side={(
          <Card size="small" title="Buổi học kế tiếp" loading={schedule.isLoading}>
            {schedule.error ? <BlockError error={schedule.error} onRetry={() => schedule.refetch()} /> : sessions?.length ? (
              <ul className="bravo-plain-list">
                {sessions.slice(0, 2).map((x) => (
                  <li key={x.sessionId}>
                    <SessionRow start={x.startTime!} end={x.endTime!} title={<Link to={`/learn/${x.enrollmentId}?tab=sessions`}>{x.title}</Link>}
                      context={x.instructorName} location={x.location} meetingUrl={x.meetingUrl} preparation={x.preparation} />
                  </li>
                ))}
              </ul>
            ) : <div className="bravo-sub">Không có buổi học nào trong {AHEAD_DAYS} ngày tới.</div>}
          </Card>
        )}
      />
      <ScheduleCard mode="my" title="Lịch học" />
    </>
  )
}

/** Khóa tiên quyết trong chương trình chưa đạt và khóa này chưa học được bài nào. */
const isLater = (p: TaskPath, c: TaskPathCourse) =>
  !c.isPassed && !!c.prerequisiteCode && !p.courses.some((o) => o.code === c.prerequisiteCode && o.isPassed) && !Number(c.currentProgress)

/** Chương trình gấp nhất dạng các bước theo thứ tự học. */
function PathSteps({ p, more }: { p: TaskPath; more: number }) {
  const state = (c: TaskPathCourse) => c.isPassed ? 'Đạt'
    : isLater(p, c) ? `Học sau ${c.prerequisiteCode}`
      : c.currentEnrollmentId ? (c.currentStatus === 'NOT_STARTED' ? 'Chưa bắt đầu' : fmtRate(c.currentProgress))
        : c.deliveryMode === 'BLENDED' ? <Link to={`/explore/${c.courseId}`}>Xem lớp</Link> : 'Chưa có ghi danh'
  return (
    <Card size="small" title={p.name} extra={<Link to="/my/paths">{more > 0 ? `Xem thêm ${more} chương trình` : 'Xem chương trình'}</Link>}>
      <div className="bravo-sub" style={{ marginBottom: 8 }}>
        Đã đạt {p.passedRequiredCount}/{p.requiredCount} khóa bắt buộc · {p.dueDate && 'hạn '}<DueDate date={p.dueDate} overdue={p.isOverdue} none="không hạn" />
      </div>
      <ol className="bravo-outline-list" style={{ margin: 0 }}>
        {p.courses.map((c) => {
          const active = !c.isPassed && c.currentStatus === 'IN_PROGRESS' && Number(c.currentProgress) > 0
          return (
            <li key={c.courseId} className={`bravo-step ${c.isPassed ? 'is-done' : active ? 'is-active' : ''}`}>
              {c.isPassed ? <CheckCircleFilled aria-hidden /> : active ? <PlayCircleFilled aria-hidden /> : <span className="anticon" aria-hidden><CircleIcon /></span>}
              <span>{c.currentEnrollmentId ? <Link to={`/learn/${c.currentEnrollmentId}`}>{c.name}</Link> : c.name}{!c.isRequired && <span className="bravo-sub"> (tự chọn)</span>}</span>
              <span className="bravo-sub">{state(c)}</span>
            </li>
          )
        })}
      </ol>
    </Card>
  )
}

const CircleIcon = () => (
  <svg viewBox="0 0 18 18" width="1em" height="1em" fill="none" stroke="currentColor" strokeWidth="1.5"><circle cx="9" cy="9" r="7.5" /></svg>
)

const BlockError = ({ error, onRetry }: { error: Error; onRetry: () => void }) => (
  <div className="bravo-danger" role="alert">{error.message} <Button size="small" onClick={onRetry}>Thử lại</Button></div>
)

// ───────── Giảng viên ─────────

function TeacherHome({ fullName }: { fullName: string }) {
  const navigate = useNavigate()
  const grading = useGrading({ page: 1, pageSize: 5, status: 'SUBMITTED' })
  const classes = useClasses({ page: 1, pageSize: 50 })
  const running = classes.data?.items.filter((c) => c.status === 'SCHEDULED' || c.status === 'IN_PROGRESS')
  const courses = useCourses({ page: 1, pageSize: 100 })
  const drafts = courses.data?.items.filter((c) => c.latestVersionStatus === 'DRAFT')
  const pending = courses.data?.items.filter((c) => c.latestVersionStatus === 'PENDING').length
  const { schedule, sessions } = useNextSessions('TEACHER')
  const next = sessions?.[0]
  useHashScroll(!grading.isLoading && !classes.isLoading && !courses.isLoading && !schedule.isLoading)
  const waiting = grading.data?.total

  return (
    <>
      <PageHeader title={`Chào ${callName(fullName)}${waiting ? `, có ${waiting} bài chờ chấm` : ''}`} />
      {schedule.error ? <Card><BlockError error={schedule.error} onRetry={() => schedule.refetch()} /></Card>
        : schedule.isLoading ? <Card><Skeleton active title={false} /></Card>
          : next ? (
            <Hero label="Buổi dạy kế tiếp" title={next.title} side={<>
              <Button type="primary" size="large" onClick={() => navigate(`/classes/${next.classId}`)}>Mở lớp</Button>
              {next.meetingUrl && <a href={next.meetingUrl} target="_blank" rel="noreferrer" className="bravo-hero-label">Link họp</a>}
            </>}>
              <div>{dayjs.utc(next.startTime).tz(APP_TZ).format('dddd DD/MM/YYYY, HH:mm').replace(/^./, (c) => c.toUpperCase())} – {dayjs.utc(next.endTime).tz(APP_TZ).format('HH:mm')}{next.location && `, ${next.location}`}</div>
              <div className="bravo-hero-label">Lớp {next.classCode} · {next.courseName}</div>
            </Hero>
          ) : <Card size="small"><span className="bravo-sub">Không có buổi dạy nào trong {AHEAD_DAYS} ngày tới.</span></Card>}
      <TwoColumns
        main={<>
          <TaskList title="Bài chờ chấm" all="/teach/grading" empty="Không có bài nào chờ chấm." total={waiting} error={grading.error} onRetry={() => grading.refetch()}
            items={grading.data?.items.map((g) => ({
              key: g.submissionId, title: `${g.fullName} – ${g.activityTitle}`, to: '/teach/grading', action: 'Chấm bài',
              context: `${g.classCode ?? g.courseCode} · nộp ${fmtDateTime(g.submittedAt)}${g.isLate ? ' · nộp muộn' : ''}`,
            }))} />
          <TaskList title="Lớp phụ trách" all="/teach/classes" empty="Không có lớp nào sắp diễn ra." error={classes.error} onRetry={() => classes.refetch()}
            items={running?.map((c) => ({
              key: c.classId, title: c.name, to: `/classes/${c.classId}`, action: 'Mở lớp',
              context: `${c.code} · ${fmtDate(c.startDate)} – ${fmtDate(c.endDate)} · ${c.enrolledCount} học viên`,
            }))} />
        </>}
        side={(
          <TaskList title="Phiên bản đang soạn" all="/teach/courses" empty={pending ? `Không có bản nháp. ${pending} phiên bản đang chờ duyệt.` : 'Không có phiên bản nháp nào.'} error={courses.error} onRetry={() => courses.refetch()}
            items={drafts?.map((c) => ({
              key: c.courseId, title: c.name, to: c.latestVersionId ? `/courses/${c.courseId}/versions/${c.latestVersionId}` : `/courses/${c.courseId}`,
              action: 'Soạn tiếp', context: `${c.code} · phiên bản ${c.latestVersionNo}`,
            }))} />
        )}
      />
      <ScheduleCard mode="teach" title="Lịch giảng dạy" />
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
