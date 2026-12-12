import { Link, useNavigate } from 'react-router-dom'
import { Alert, Button, Card, Empty, Skeleton, Table } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import { useMyTasks } from '../../api/learning'
import type { TaskItem, TaskPath, TaskPathCourse, UpcomingSession } from '../../api/types'
import DueDate from '../../components/DueDate'
import PageHeader from '../../components/PageHeader'
import ProgressCell from '../../components/ProgressCell'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { ENROLLMENT_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'

/**
 * FR03-12: nhiệm vụ được giao — chương trình (tiến độ theo khóa, công nhận kết quả cũ — BR-16), khóa/lớp giao riêng,
 * buổi học sắp tới. Chỉ dữ liệu của chính mình. Chương trình quá hạn, sắp tới hạn đứng trước.
 */
export default function MyTasksPage() {
  const { data, isLoading, error, refetch } = useMyTasks()
  return (
    <div className="bravo-stack">
      <PageHeader title="Nhiệm vụ được giao" />
      {isLoading && <Card><Skeleton active /></Card>}
      {error && <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />}
      {data && (
        <>
          {data.paths.length === 0 && data.items.length === 0 && (
            <Card><Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Bạn chưa được giao chương trình hay khóa học nào." /></Card>
          )}
          {[...data.paths].sort(byUrgency).map((p) => <PathCard key={p.trainingAssignmentId} p={p} />)}
          {data.items.length > 0 && <AssignedItems items={data.items} />}
          {data.sessions.length > 0 && <Sessions sessions={data.sessions} />}
        </>
      )}
    </div>
  )
}

/** Chưa hoàn thành trước, trong đó hạn gần nhất (kể cả đã qua) trước; không hạn sau cùng. */
const byUrgency = (a: TaskPath, b: TaskPath) =>
  Number(a.isCompleted) - Number(b.isCompleted) || (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')

function Sessions({ sessions }: { sessions: UpcomingSession[] }) {
  const columns: ColumnsType<UpcomingSession> = [
    { title: 'Thời gian', width: 190, render: (_, s) => <span className="bravo-nowrap">{fmtDateTime(s.startTime)} – {fmtDateTime(s.endTime).slice(11)}</span> },
    {
      title: 'Buổi học',
      render: (_, s) => (
        <>
          <Link to={`/learn/${s.enrollmentId}`}>{s.activityTitle}</Link>
          <div className="bravo-sub">Lớp {s.classCode} · {s.courseName}{s.preparation && ` · Chuẩn bị: ${s.preparation}`}</div>
        </>
      ),
    },
    {
      title: 'Địa điểm', width: 260,
      render: (_, s) => (
        <>
          {s.location && <div><EnvironmentOutlined aria-hidden /> {s.location}</div>}
          {s.meetingUrl && <a href={s.meetingUrl} target="_blank" rel="noreferrer"><LinkOutlined aria-hidden /> Link học trực tuyến</a>}
        </>
      ),
    },
  ]
  return (
    <Card title="Buổi học 30 ngày tới">
      <Table rowKey="sessionId" size="small" pagination={false} columns={columns} dataSource={sessions} scroll={{ x: 650 }} />
    </Card>
  )
}

function PathCard({ p }: { p: TaskPath }) {
  const navigate = useNavigate()
  const columns: ColumnsType<TaskPathCourse> = [
    { title: 'STT', width: 56, align: 'right', render: (_, c) => c.sortOrder },
    {
      title: 'Khóa học',
      render: (_, c) => (
        <>
          {c.currentEnrollmentId ? <Link to={`/learn/${c.currentEnrollmentId}`}>{c.code} – {c.name}</Link> : <>{c.code} – {c.name}</>}
          <div className="bravo-sub">
            {[deliveryMode(c.deliveryMode), c.classCode && `Lớp ${c.classCode}`, !c.isRequired && 'tự chọn', c.prerequisiteCode && `học sau ${c.prerequisiteCode}`]
              .filter(Boolean).join(' · ')}
          </div>
        </>
      ),
    },
    {
      title: 'Tiến độ', width: 180,
      render: (_, c) => (c.isPassed ? '—' : c.currentEnrollmentId ? <ProgressCell value={c.currentProgress} /> : '—'),
    },
    {
      title: 'Trạng thái', width: 240,
      render: (_, c) => c.isPassed ? (
        <>
          <StatusTag tone="success">Đạt{c.passedAt ? ` ${fmtDate(c.passedAt)}` : ''}</StatusTag>
          {c.isRecognizedFromOther && <div className="bravo-sub">Công nhận kết quả đã có</div>}
        </>
      ) : (
        <>
          {c.currentEnrollmentId && <LabelTag map={ENROLLMENT_STATUS} code={c.currentStatus} />}
          {c.waiting && <div className="bravo-sub">{c.waiting}</div>}
        </>
      ),
    },
    {
      title: 'Thao tác', width: 110, align: 'right',
      render: (_, c) => c.currentEnrollmentId
        ? <Button size="small" aria-label={`${c.currentStatus === 'NOT_STARTED' ? 'Bắt đầu' : 'Học tiếp'} ${c.code}`} onClick={() => navigate(`/learn/${c.currentEnrollmentId}`)}>{c.currentStatus === 'NOT_STARTED' ? 'Bắt đầu' : 'Học tiếp'}</Button>
        : !c.isPassed && c.deliveryMode === 'BLENDED'
          ? <Button size="small" aria-label={`Xem lớp của ${c.code}`} onClick={() => navigate(`/explore/${c.courseId}`)}>Xem lớp</Button>
          : null,
    },
  ]
  return (
    <Card title={`${p.code} – ${p.name}`}
      extra={p.isCompleted ? <StatusTag tone="success">Hoàn thành</StatusTag> : <span>{p.dueDate && 'Hạn '}<DueDate date={p.dueDate} overdue={p.isOverdue} none="Không hạn" /></span>}>
      <div className="bravo-filter-bar">
        <ProgressCell value={p.percent} done={p.isCompleted} width={220} />
        <span className="bravo-sub">Đã đạt {p.passedRequiredCount}/{p.requiredCount} khóa bắt buộc · giao ngày {fmtDateTime(p.assignedAt).slice(0, 10)}</span>
      </div>
      <Table rowKey="courseId" size="small" pagination={false} columns={columns} dataSource={p.courses} scroll={{ x: 760 }} />
    </Card>
  )
}

function AssignedItems({ items }: { items: TaskItem[] }) {
  const navigate = useNavigate()
  const openable = (t: TaskItem) => !!t.enrollmentId && t.enrollmentStatus !== 'WITHDRAWN' && t.enrollmentStatus !== 'CANCELLED'
  const label = (t: TaskItem) => (t.enrollmentStatus === 'COMPLETED' ? 'Xem lại' : t.enrollmentStatus === 'NOT_STARTED' ? 'Bắt đầu' : 'Học tiếp')
  const columns: ColumnsType<TaskItem> = [
    {
      title: 'Khóa học, lớp',
      render: (_, t) => (
        <>
          {openable(t) ? <Link to={`/learn/${t.enrollmentId}`}>{t.code} – {t.name}</Link> : <>{t.code} – {t.name}</>}
          <div className="bravo-sub">{deliveryMode(t.deliveryMode)}{t.classCode && ` · Lớp ${t.classCode}`}</div>
        </>
      ),
    },
    { title: 'Hạn', width: 200, render: (_, t) => <DueDate date={t.dueDate} overdue={t.isOverdue} none="Không hạn" /> },
    { title: 'Tiến độ', width: 180, render: (_, t) => (t.enrollmentStatus ? <ProgressCell value={t.progressPercent} done={t.enrollmentStatus === 'COMPLETED'} /> : '—') },
    { title: 'Trạng thái', width: 130, render: (_, t) => (t.enrollmentStatus ? <LabelTag map={ENROLLMENT_STATUS} code={t.enrollmentStatus} /> : 'Chưa có ghi danh') },
    {
      title: 'Thao tác', width: 110, align: 'right',
      render: (_, t) => openable(t)
        && <Button size="small" aria-label={`${label(t)} ${t.code}`} onClick={() => navigate(`/learn/${t.enrollmentId}`)}>{label(t)}</Button>,
    },
  ]
  return (
    <Card title="Khóa học và lớp giao riêng">
      <Table rowKey="trainingAssignmentId" size="small" pagination={false} columns={columns} dataSource={items} scroll={{ x: 760 }} />
    </Card>
  )
}
