import { useState, type ReactNode } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Button, Card, Col, Row, Select, Skeleton, Typography } from 'antd'
import { CheckCircleFilled, LeftOutlined, PlayCircleFilled, RightOutlined } from '@ant-design/icons'
import { useAuditLogs, useDepartments, usePositions, useUsers } from '../api/admin'
import { useMe } from '../api/auth'
import { useSchedule } from '../api/blended'
import { useCourses } from '../api/courses'
import { useGrading, useMyCourses, useMyTasks } from '../api/learning'
import { useDashboard, useWorkQueue, type ReportFilter } from '../api/reports'
import { useClasses } from '../api/training'
import type { MyCourseItem, ScheduleEvent, TaskPath, TaskPathCourse, WorkQueue } from '../api/types'
import { useActiveRole } from '../auth/activeRole'
import { ROLES, type RoleCode } from '../auth/roles'
import DueDate from '../components/DueDate'
import FilterBar from '../components/FilterBar'
import { Hero, SessionRow, useHashScroll } from '../components/home'
import { CountBars, GroupedBarChart } from '../components/charts'
import { KpiRow } from '../components/KpiCard'
import { DepartmentSelect } from '../components/OrgSelects'
import PageHeader from '../components/PageHeader'
import PeriodSelect, { periods } from '../components/PeriodSelect'
import StatRow from '../components/StatRow'
import TaskList from '../components/TaskList'
import { qs } from '../api/http'
import { callName, fmtNumber, fmtRate } from '../lib/format'
import { AUDIT_ACTIONS, DELIVERY_OPTIONS, deliveryMode } from '../lib/labels'
import { useListFilter } from '../lib/listFilter'
import dayjs, { APP_TZ, fmtDate, fmtDateTime } from '../lib/time'
import { byUrgency } from './learning/PathCard'
import ScheduleCard from './learning/ScheduleCard'
import { EventDrawer, EventList, MonthGrid, groupByDay, useMonth } from './learning/scheduleEvents'
import { StatusBreakdown, periodText } from './reports/shared'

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
          <Button onClick={() => navigate('/manage/classes', { state: { create: true } })}>Tạo lớp</Button>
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
  const nextClass = running && [...running].sort((a, b) => a.startDate.localeCompare(b.startDate))[0]
  const otherDrafts = !next && !nextClass ? drafts?.slice(1) : drafts
  // Lớp đã nằm ở khối navy thì không lặp lại bên dưới
  const otherClasses = next ? running : running?.filter((c) => c !== nextClass)
  useHashScroll(!grading.isLoading && !classes.isLoading && !courses.isLoading && !schedule.isLoading)
  const waiting = grading.data?.total

  return (
    <>
      <PageHeader title={`Chào ${callName(fullName)}${waiting ? `, có ${waiting} bài chờ chấm` : ''}`}
        sub={[sessions?.length === 0 && `Không có buổi dạy nào trong ${AHEAD_DAYS} ngày tới`, waiting === 0 && 'Không có bài chờ chấm',
          !!pending && `${pending} phiên bản đang chờ duyệt`].filter(Boolean).join(' · ') || undefined} />
      {schedule.error ? <Card><BlockError error={schedule.error} onRetry={() => schedule.refetch()} /></Card>
        : schedule.isLoading || classes.isLoading || courses.isLoading ? <Card><Skeleton active title={false} /></Card>
          : next ? (
            <Hero label="Buổi dạy kế tiếp" title={next.title} side={<>
              <Button type="primary" size="large" onClick={() => navigate(`/classes/${next.classId}`)}>Mở lớp</Button>
              {next.meetingUrl && <a href={next.meetingUrl} target="_blank" rel="noreferrer" className="bravo-hero-label">Link họp</a>}
            </>}>
              <div>{dayjs.utc(next.startTime).tz(APP_TZ).format('dddd DD/MM/YYYY, HH:mm').replace(/^./, (c) => c.toUpperCase())} – {dayjs.utc(next.endTime).tz(APP_TZ).format('HH:mm')}{next.location && `, ${next.location}`}</div>
              <div className="bravo-hero-label">Lớp {next.classCode} · {next.courseName}</div>
            </Hero>
          ) : nextClass ? (
            <Hero label="Lớp phụ trách kế tiếp" title={nextClass.name} side={<Button type="primary" size="large" onClick={() => navigate(`/classes/${nextClass.classId}`)}>Mở lớp</Button>}>
              <div>{fmtDate(nextClass.startDate)} – {fmtDate(nextClass.endDate)}</div>
              <div className="bravo-hero-label">Lớp {nextClass.code} · {nextClass.enrolledCount} học viên</div>
            </Hero>
          ) : drafts?.[0] && (
            <Hero label="Soạn tiếp" title={drafts[0].name} side={<Button type="primary" size="large" onClick={() => navigate(`/courses/${drafts[0].courseId}/versions/${drafts[0].latestVersionId}`)}>Soạn tiếp</Button>}>
              <div className="bravo-hero-label">{drafts[0].code} · phiên bản {drafts[0].latestVersionNo} đang là bản nháp</div>
            </Hero>
          )}
      {/* Khối không có việc thì bỏ hẳn; dòng dưới lời chào đã nói rõ */}
      <TwoColumns
        main={<>
          {waiting !== 0 && <TaskList title="Bài chờ chấm" all="/teach/grading" empty="Không có bài nào chờ chấm." total={waiting} error={grading.error} onRetry={() => grading.refetch()}
            items={grading.data?.items.map((g) => ({
              key: g.submissionId, title: `${g.fullName} – ${g.activityTitle}`, to: '/teach/grading', action: 'Chấm bài',
              context: `${g.classCode ?? g.courseCode} · nộp ${fmtDateTime(g.submittedAt)}${g.isLate ? ' · nộp muộn' : ''}`,
            }))} />}
          <TaskList title={!next && nextClass ? 'Lớp phụ trách khác' : 'Lớp phụ trách'} all="/teach/classes" empty={!next && nextClass ? 'Không còn lớp nào khác sắp diễn ra.' : 'Không có lớp nào sắp diễn ra.'} error={classes.error} onRetry={() => classes.refetch()}
            items={otherClasses?.map((c) => ({
              key: c.classId, title: c.name, to: `/classes/${c.classId}`, action: 'Mở lớp',
              context: `${c.code} · ${fmtDate(c.startDate)} – ${fmtDate(c.endDate)} · ${c.enrolledCount} học viên`,
            }))} />
        </>}
        side={(
          <TaskList title="Phiên bản đang soạn" all="/teach/courses" empty={pending ? `Không có bản nháp. ${pending} phiên bản đang chờ duyệt.` : 'Không có phiên bản nháp nào.'} error={courses.error} onRetry={() => courses.refetch()}
            items={otherDrafts?.map((c) => ({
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

/** Việc đang chờ, tính tại thời điểm xem; mỗi dòng mở danh sách đã lọc đúng điều kiện đếm. */
const QUEUE: [key: keyof WorkQueue, label: string, to: string][] = [
  ['versionsPending', 'Phiên bản khóa học chờ duyệt', '/manage/reviews'],
  ['documentsPending', 'Phiên bản tài liệu chờ duyệt', '/manage/reviews?tab=documents'],
  ['classesDraft', 'Lớp nháp, chưa công bố lịch', '/manage/classes?status=DRAFT'],
  ['classesToFinalize', 'Lớp đã hết lịch, cần chốt kết quả', '/manage/classes?needsFinalize=true'],
  ['enrollmentsOverdue', 'Lượt ghi danh quá hạn chưa hoàn thành', '/manage/enrollments?overdue=true'],
]

function ManagerHome() {
  const month = periods().month
  const { filter, patch, clear, active } = useListFilter<ReportFilter & { page?: number }>({ from: month.from, to: month.to })
  const { from, to, departmentId, deliveryMode: mode } = filter
  const scope = { from, to, departmentId, deliveryMode: mode }
  const dashboard = useDashboard(scope)
  // Bỏ kỳ thì máy chủ trả 6 tháng gần nhất: xem được xu hướng dù đang lọc "Tháng này"
  const trend = useDashboard({ departmentId, deliveryMode: mode })
  const queue = useWorkQueue()
  return (
    <>
      <Card size="small" title="Công việc cần xử lý">
        {queue.error ? <BlockError error={queue.error} onRetry={() => queue.refetch()} />
          : !queue.data ? <Skeleton active title={false} paragraph={{ rows: 2 }} /> : (
            <ul className="bravo-queue">
              {QUEUE.map(([key, label, href]) => (
                <li key={key} className={`bravo-row-link ${queue.data[key] ? key === 'enrollmentsOverdue' ? 'is-late' : 'is-waiting' : 'is-zero'}`}>
                  <strong>{fmtNumber(queue.data[key])}</strong><Link className="bravo-stretch" to={href}>{label}</Link>
                </li>
              ))}
            </ul>
          )}
      </Card>
      <Card size="small" title="Chỉ số trong kỳ" extra={<Link to={`/manage/reports${qs(scope)}`}>Xem báo cáo</Link>}>
        <FilterBar active={active} onClear={clear}>
          <PeriodSelect from={from} to={to} onChange={(a, b) => patch({ from: a, to: b })} />
          <DepartmentSelect aria-label="Phòng ban" placeholder="Phòng ban" allowClear style={{ width: 200 }} value={departmentId} onChange={(v) => patch({ departmentId: v })} />
          <Select aria-label="Hình thức học" placeholder="Hình thức học" allowClear style={{ width: 180 }} options={DELIVERY_OPTIONS} value={mode} onChange={(v) => patch({ deliveryMode: v })} />
        </FilterBar>
        <KpiRow strip kpis={dashboard.data?.kpis} error={dashboard.error} onRetry={() => dashboard.refetch()} />
        <div className="bravo-sub" style={{ marginTop: 12 }}>
          {periodText(scope)}. Biểu đồ 6 tháng chỉ theo phòng ban và hình thức học; việc cần xử lý và lịch không theo bộ lọc.
          {mode && ' Tỷ lệ hoàn thành chương trình không tách theo hình thức học.'}
        </div>
      </Card>
      <TwoColumns
        main={<>
          <Card size="small" title="Ghi danh và hoàn thành 6 tháng gần nhất">
            {trend.error ? <BlockError error={trend.error} onRetry={() => trend.refetch()} />
              : !trend.data ? <Skeleton active title={false} paragraph={{ rows: 6 }} /> : (
                <GroupedBarChart unit="lượt" height={220}
                  labels={trend.data.months.map((m) => `${String(m.month).padStart(2, '0')}/${String(m.year).slice(2)}`)}
                  series={[
                    { name: 'Ghi danh mới', values: trend.data.months.map((m) => m.enrolled) },
                    { name: 'Hoàn thành', values: trend.data.months.map((m) => m.completed) },
                  ]} />
              )}
          </Card>
          <Card size="small" title="Tình hình học tập">
            {dashboard.data ? <StatusBreakdown data={dashboard.data} /> : !dashboard.error && <Skeleton active title={false} />}
          </Card>
        </>}
        side={<MonthSide />}
      />
    </>
  )
}

/** Lịch tháng thu gọn của mọi lớp, buổi học của ngày đang chọn và các buổi trong 7 ngày tới. */
function MonthSide() {
  const { month, selected, from, to, select, go, goToday } = useMonth()
  const { data = [], isFetching, error, refetch } = useSchedule(from, to, true)
  const now = dayjs().tz(APP_TZ)
  const ahead = useSchedule(now.format('YYYY-MM-DD'), now.add(7, 'day').format('YYYY-MM-DD'), true)
  const coming = ahead.data?.filter((e) => e.kind === 'SESSION' && e.status === 'PLANNED' && dayjs.utc(e.endTime).isAfter(now)) ?? []
  const [open, setOpen] = useState<ScheduleEvent | null>(null)
  return (
    <Card size="small" title="Lịch đào tạo" extra={<Link to="/manage/schedule">Mở lịch</Link>}>
      {error ? <BlockError error={error} onRetry={() => refetch()} /> : (
        <>
          <div className="bravo-list-line" style={{ alignItems: 'center', marginBottom: 8 }}>
            <strong>Tháng {month.format('MM/YYYY')}</strong>
            <span className="bravo-nowrap">
              <Button type="text" size="small" icon={<LeftOutlined />} aria-label="Tháng trước" onClick={() => go(month.subtract(1, 'month'))} />
              <Button type="text" size="small" onClick={goToday}>Hôm nay</Button>
              <Button type="text" size="small" icon={<RightOutlined />} aria-label="Tháng sau" onClick={() => go(month.add(1, 'month'))} />
            </span>
          </div>
          <MonthGrid compact month={month} selected={selected} events={data} loading={isFetching} onSelect={select} />
          <Typography.Title level={3} className="bravo-card-title" style={{ marginTop: 12 }}>{selected.format('dddd, DD/MM').replace(/^./, (c) => c.toUpperCase())}</Typography.Title>
          <EventList items={groupByDay(data).get(selected.format('YYYY-MM-DD')) ?? []} onOpen={setOpen} empty="Không có buổi học trong ngày." />
          <Typography.Title level={3} className="bravo-card-title" style={{ marginTop: 12 }}>7 ngày tới</Typography.Title>
          {ahead.error ? <BlockError error={ahead.error} onRetry={() => ahead.refetch()} />
            : <EventList showDate items={coming.slice(0, 5)} onOpen={setOpen} empty={ahead.isLoading ? 'Đang tải…' : 'Không có buổi học nào.'} />}
          {coming.length > 5 && <Link to="/manage/schedule">Xem thêm {coming.length - 5} buổi</Link>}
        </>
      )}
      <EventDrawer e={open} onClose={() => setOpen(null)} />
    </Card>
  )
}

// ───────── Quản trị hệ thống ─────────

function AdminHome() {
  const locked = useUsers({ page: 1, pageSize: 5, status: 'LOCKED' })
  // Đăng nhập chiếm gần hết nhật ký: đếm riêng, danh sách chỉ giữ thao tác làm thay đổi dữ liệu
  const today = dayjs().tz(APP_TZ).format('YYYY-MM-DD')
  const logins = useAuditLogs({ page: 1, pageSize: 1, action: 'LOGIN', from: today, to: today })
  const audit = useAuditLogs({ page: 1, pageSize: 100 })
  const actions = audit.data?.items.filter((a) => a.action !== 'LOGIN')
    .sort((a, b) => b.createdAt.localeCompare(a.createdAt)).slice(0, 5)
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
      { label: 'Lượt đăng nhập hôm nay', value: logins.data?.total, to: '/admin/audit' },
      { label: 'Phòng ban đang dùng', value: depts.data?.length, to: '/admin/departments' },
      { label: 'Chức danh đang dùng', value: positions.data?.length, to: '/admin/positions' },
    ]} />
    <Row gutter={[16, 16]}>
      <Col xs={24} xl={12}>
        <Card size="small" title="Tài khoản theo vai trò" extra={<span className="bravo-sub">Một tài khoản có thể có nhiều vai trò</span>} style={{ height: '100%' }}>
          <CountBars rows={(Object.keys(byRole) as RoleCode[]).map((r) => ({ key: r, label: ROLES[r], value: byRole[r], to: `/admin/users?role=${r}` }))} />
        </Card>
      </Col>
      <Col xs={24} xl={12}>
        <Card size="small" title="Nhân sự theo phòng ban" extra={<Link to="/admin/departments">Xem tất cả</Link>} style={{ height: '100%' }}>
          {depts.error ? <BlockError error={depts.error} onRetry={() => depts.refetch()} /> : (
            <CountBars rows={[...(depts.data ?? [])].sort((a, b) => b.userCount - a.userCount).slice(0, 6)
              .map((d) => ({ key: d.departmentId, label: d.name, value: d.userCount, to: `/admin/users?departmentId=${d.departmentId}` }))} />
          )}
        </Card>
      </Col>
      {locked.data?.total !== 0 && <Col xs={24} xl={12}>
        <TaskList title="Tài khoản bị khóa" all="/admin/users?status=LOCKED" empty="Không có tài khoản nào bị khóa." total={locked.data?.total} error={locked.error} onRetry={() => locked.refetch()}
          items={locked.data?.items.map((u) => ({
            key: u.userId, title: `${u.fullName} (${u.username})`, to: '/admin/users?status=LOCKED', context: `${u.employeeCode} · ${u.departmentName}`,
          }))} />
      </Col>}
      <Col xs={24} xl={locked.data?.total ? 12 : 24}>
        <TaskList title="Thao tác mới nhất" all="/admin/audit" empty="Chưa có thao tác nào ngoài đăng nhập gần đây." error={audit.error} onRetry={() => audit.refetch()}
          items={actions?.map((a) => ({
            key: a.auditLogId, title: AUDIT_ACTIONS[a.action] ?? a.action, to: '/admin/audit',
            context: [a.fullName ?? a.username ?? 'Hệ thống', fmtDateTime(a.createdAt), a.note].filter(Boolean).join(' · '),
          }))} />
      </Col>
    </Row>
    </>
  )
}
