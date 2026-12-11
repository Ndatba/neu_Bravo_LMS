import { useNavigate } from 'react-router-dom'
import { Alert, Button, Card, Empty, List, Progress, Space, Spin, Table, Tag, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { CheckCircleTwoTone, EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import { useMyTasks } from '../../api/learning'
import type { TaskItem, TaskPath, TaskPathCourse, UpcomingSession } from '../../api/types'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'

/**
 * FR03-12: nhiệm vụ được giao — chương trình (tiến độ theo khóa, công nhận kết quả cũ — BR-16), khóa/lớp giao riêng,
 * buổi học sắp tới. Chỉ dữ liệu của chính mình.
 */
export default function MyTasksPage() {
  const { data, isLoading } = useMyTasks()
  if (isLoading) return <Spin />
  if (!data) return null
  const empty = data.paths.length === 0 && data.items.length === 0
  return (
    <Space direction="vertical" size="middle" style={{ width: '100%' }}>
      {data.sessions.length > 0 && <Sessions sessions={data.sessions} />}
      {empty && <Empty description="Bạn chưa được giao chương trình hay khóa học nào" />}
      {data.paths.map((p) => <PathCard key={p.trainingAssignmentId} p={p} />)}
      {data.items.length > 0 && <AssignedItems items={data.items} />}
    </Space>
  )
}

function Sessions({ sessions }: { sessions: UpcomingSession[] }) {
  const navigate = useNavigate()
  return (
    <Card size="small" title="Buổi học sắp tới (30 ngày)">
      <List size="small" dataSource={sessions} renderItem={(s) => (
        <List.Item actions={[<Button key="go" type="link" onClick={() => navigate(`/learn/${s.enrollmentId}`)}>Chi tiết</Button>]}>
          <List.Item.Meta
            title={<span>{fmtDateTime(s.startTime)}–{fmtDateTime(s.endTime).slice(11)} · {s.activityTitle}</span>}
            description={<Space wrap size={[12, 0]}>
              <span>Lớp {s.classCode} – {s.courseName}</span>
              {s.location && <span><EnvironmentOutlined /> {s.location}</span>}
              {s.meetingUrl && <a href={s.meetingUrl} target="_blank" rel="noreferrer"><LinkOutlined /> Link học trực tuyến</a>}
              {s.preparation && <span>Chuẩn bị: {s.preparation}</span>}
            </Space>} />
        </List.Item>
      )} />
    </Card>
  )
}

function PathCard({ p }: { p: TaskPath }) {
  const navigate = useNavigate()
  const columns: ColumnsType<TaskPathCourse> = [
    { title: '#', width: 40, render: (_, c) => c.sortOrder },
    {
      title: 'Khóa học',
      render: (_, c) => (
        <>
          <Typography.Text strong>{c.code}</Typography.Text> – {c.name}
          <div><Space wrap size={4}>
            <StatusTag code={c.deliveryMode} />
            {!c.isRequired && <Tag>Tự chọn</Tag>}
            {c.prerequisiteCode && <Tag>Sau {c.prerequisiteCode}</Tag>}
            {c.classCode && <Tag>Lớp {c.classCode}</Tag>}
          </Space></div>
        </>
      ),
    },
    {
      title: 'Tình trạng',
      width: 260,
      render: (_, c) => c.isPassed
        ? <Space direction="vertical" size={0}>
            <span><CheckCircleTwoTone twoToneColor="#52c41a" /> Đạt {c.passedAt && fmtDate(c.passedAt)}</span>
            {c.isRecognizedFromOther && <Typography.Text type="secondary" style={{ fontSize: 12 }}>Công nhận kết quả đã có</Typography.Text>}
          </Space>
        : c.currentEnrollmentId
          ? <Space direction="vertical" size={0} style={{ width: '100%' }}>
              <LabelTag map={ENROLLMENT_STATUS} code={c.currentStatus} />
              <Progress percent={Number(c.currentProgress ?? 0)} size="small" />
              {c.waiting && <Typography.Text type="secondary" style={{ fontSize: 12 }}>{c.waiting}</Typography.Text>}
            </Space>
          : <Typography.Text type="secondary">{c.waiting}</Typography.Text>,
    },
    {
      width: 110,
      render: (_, c) => c.currentEnrollmentId
        ? <Button size="small" type="primary" ghost onClick={() => navigate(`/learn/${c.currentEnrollmentId}`)}>{c.currentStatus === 'NOT_STARTED' ? 'Bắt đầu' : 'Học tiếp'}</Button>
        : !c.isPassed && c.deliveryMode === 'BLENDED'
          ? <Button size="small" onClick={() => navigate(`/explore/${c.courseId}`)}>Xem lớp</Button>
          : null,
    },
  ]
  return (
    <Card
      title={<Space wrap><span>{p.code} – {p.name}</span>{p.isCompleted && <Tag color="success">Hoàn thành chương trình</Tag>}</Space>}
      extra={<Typography.Text type={p.isOverdue ? 'danger' : 'secondary'}>
        {p.dueDate ? `Hạn ${fmtDate(p.dueDate)}${p.isOverdue ? ' – quá hạn' : ''}` : 'Không hạn'}
      </Typography.Text>}
    >
      <Space direction="vertical" style={{ width: '100%' }}>
        <Space wrap>
          <Progress type="circle" size={56} percent={Number(p.percent)} status={p.isCompleted ? 'success' : p.isOverdue ? 'exception' : 'normal'} />
          <span>Đã đạt {p.passedRequiredCount}/{p.requiredCount} khóa bắt buộc · giao ngày {fmtDateTime(p.assignedAt).slice(0, 10)}</span>
        </Space>
        {p.isOverdue && !p.isCompleted && <Alert type="error" showIcon message="Chương trình đã quá hạn hoàn thành" />}
        <Table rowKey="courseId" size="small" pagination={false} columns={columns} dataSource={p.courses} scroll={{ x: 600 }} />
      </Space>
    </Card>
  )
}

function AssignedItems({ items }: { items: TaskItem[] }) {
  const navigate = useNavigate()
  const columns: ColumnsType<TaskItem> = [
    {
      title: 'Khóa/lớp được giao',
      render: (_, t) => (
        <>
          <Typography.Text strong>{t.code}</Typography.Text> – {t.name}
          <div><Space size={4}><StatusTag code={t.deliveryMode} />{t.classCode && <Tag>Lớp {t.classCode}</Tag>}</Space></div>
        </>
      ),
    },
    { title: 'Hạn', width: 130, render: (_, t) => <Typography.Text type={t.isOverdue ? 'danger' : undefined}>{t.dueDate ? fmtDate(t.dueDate) : '—'}{t.isOverdue && ' (quá hạn)'}</Typography.Text> },
    {
      title: 'Tình trạng',
      width: 220,
      render: (_, t) => t.enrollmentStatus
        ? <Space direction="vertical" size={0} style={{ width: '100%' }}>
            <LabelTag map={ENROLLMENT_STATUS} code={t.enrollmentStatus} />
            {t.enrollmentStatus !== 'COMPLETED' && <Progress percent={Number(t.progressPercent ?? 0)} size="small" />}
          </Space>
        : <Typography.Text type="secondary">Chưa có ghi danh</Typography.Text>,
    },
    {
      width: 110,
      render: (_, t) => t.enrollmentId && t.enrollmentStatus !== 'WITHDRAWN' && t.enrollmentStatus !== 'CANCELLED'
        ? <Button size="small" type="primary" ghost onClick={() => navigate(`/learn/${t.enrollmentId}`)}>{t.enrollmentStatus === 'COMPLETED' ? 'Xem lại' : 'Học'}</Button>
        : null,
    },
  ]
  return (
    <Card title="Khóa học và lớp được giao">
      <Table rowKey="trainingAssignmentId" size="small" pagination={false} columns={columns} dataSource={items} scroll={{ x: 600 }} />
    </Card>
  )
}
