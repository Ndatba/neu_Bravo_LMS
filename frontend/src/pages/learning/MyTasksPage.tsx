import { Link, useNavigate } from 'react-router-dom'
import { Alert, Button, Card, Skeleton } from 'antd'
import DataTable from '../../components/DataTable'
import EmptyState from '../../components/EmptyState'
import type { ColumnsType } from 'antd/es/table'
import { EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import { useMyTasks } from '../../api/learning'
import type { TaskItem, UpcomingSession } from '../../api/types'
import DueDate from '../../components/DueDate'
import PageHeader from '../../components/PageHeader'
import ProgressCell from '../../components/ProgressCell'
import { LabelTag } from '../../components/StatusTag'
import PathCard, { byUrgency } from './PathCard'
import { ENROLLMENT_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'

/**
 * FR03-12: nhiệm vụ được giao — chương trình (tiến độ theo khóa, công nhận kết quả cũ — BR-16), khóa/lớp giao riêng,
 * buổi học sắp tới. Chỉ dữ liệu của chính mình. Chương trình quá hạn, sắp tới hạn đứng trước.
 */
export default function MyTasksPage() {
  const { data, isLoading, error, refetch } = useMyTasks()
  return (
    <div className="bravo-stack">
      <PageHeader title="Nhiệm vụ được giao" parents={[['Tổng quan', '/']]} />
      {isLoading && <Card><Skeleton active /></Card>}
      {error && <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />}
      {data && (
        <>
          {data.paths.length === 0 && data.items.length === 0 && (
            <Card><EmptyState kind="course" description="Bạn chưa được giao chương trình hay khóa đào tạo nào." /></Card>
          )}
          {[...data.paths].sort(byUrgency).map((p) => <PathCard key={p.trainingAssignmentId} p={p} />)}
          {data.items.length > 0 && <AssignedItems items={data.items} />}
          {data.sessions.length > 0 && <Sessions sessions={data.sessions} />}
        </>
      )}
    </div>
  )
}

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
      <DataTable rowKey="sessionId" size="small" pagination={false} columns={columns} dataSource={sessions} scroll={{ x: 650 }} />
    </Card>
  )
}

function AssignedItems({ items }: { items: TaskItem[] }) {
  const navigate = useNavigate()
  const openable = (t: TaskItem) => !!t.enrollmentId && t.enrollmentStatus !== 'WITHDRAWN' && t.enrollmentStatus !== 'CANCELLED'
  const label = (t: TaskItem) => (t.enrollmentStatus === 'COMPLETED' ? 'Xem lại' : t.enrollmentStatus === 'NOT_STARTED' ? 'Bắt đầu' : 'Học tiếp')
  const columns: ColumnsType<TaskItem> = [
    {
      title: 'Khóa đào tạo, lớp',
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
    <Card title="Khóa đào tạo và lớp giao riêng">
      <DataTable rowKey="trainingAssignmentId" size="small" pagination={false} columns={columns} dataSource={items} scroll={{ x: 760 }} />
    </Card>
  )
}
