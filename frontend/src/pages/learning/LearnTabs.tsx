import { useNavigate } from 'react-router-dom'
import { Button, Card, Descriptions, Spin, Typography } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import { boardPath, useForumBoard, type BoardKey } from '../../api/forum'
import type { LearnActivity, LearnEnrollment, LearnSession, LearnView } from '../../api/types'
import DueDate from '../../components/DueDate'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { fmtScore } from '../../lib/format'
import { ACTIVITY_TYPES, ATTENDANCE_STATUS, ENROLLMENT_STATUS, RESULT_STATUS, SESSION_STATUS, deliveryMode } from '../../lib/labels'
import dayjs, { fmtDate, fmtDateTime } from '../../lib/time'
import { BoardStatus } from '../forum/shared'

type Open = (activityId: number) => void
const activitiesOf = (v: LearnView) => v.modules.flatMap((m) => m.activities)
const isDone = (a: LearnActivity) => a.progress.status === 'COMPLETED'

/** Điều kiện hoàn thành của một hoạt động, đúng quy tắc máy chủ áp dụng. */
function requirement(a: LearnActivity) {
  switch (a.activityType) {
    case 'VIDEO': return `Xem từ ${a.minWatchPercent ?? 90}% thời lượng`
    case 'DOCUMENT': return a.requireReadConfirm ? 'Đọc và bấm xác nhận' : 'Mở tài liệu'
    case 'QUIZ': return `Đạt từ ${a.passScore ?? 0}/100 điểm`
    case 'ASSIGNMENT': return `Được chấm từ ${a.passScore ?? 0}/100 điểm`
    case 'SESSION': return a.requireAttendance ? 'Được điểm danh có mặt' : 'Buổi học đã diễn ra'
    default: return ''
  }
}

const ActivityLink = ({ a, onOpen }: { a: LearnActivity; onOpen: Open }) =>
  <Button type="link" className="bravo-inline-link" onClick={() => onOpen(a.activityId)}>{a.title}</Button>

/** Tổng quan: mục tiêu, thông tin lượt học, việc bắt buộc còn thiếu. */
export function OverviewTab({ view, onOpen }: { view: LearnView; onOpen: Open }) {
  const e = view.enrollment
  const missing = activitiesOf(view).filter((a) => a.isRequired && !isDone(a))
  const text = (v?: string | null) => <Typography.Paragraph style={{ whiteSpace: 'pre-line', marginBottom: 0 }}>{v}</Typography.Paragraph>
  return (
    <div className="bravo-stack">
      <Card size="small" title="Thông tin khóa đào tạo">
        <Descriptions size="small" column={{ xs: 1, md: 2, xl: 2, xxl: 2 }}>
          <Descriptions.Item label="Hình thức">{deliveryMode(e.deliveryMode)}</Descriptions.Item>
          <Descriptions.Item label="Phiên bản đang học">{e.versionNo}</Descriptions.Item>
          {e.classCode && <Descriptions.Item label="Lớp">{e.classCode} – {e.className}</Descriptions.Item>}
          {e.classStart && <Descriptions.Item label="Thời gian lớp">{fmtDate(e.classStart)} – {fmtDate(e.classEnd)}</Descriptions.Item>}
          <Descriptions.Item label="Ghi danh">{fmtDateTime(e.enrolledAt)} · {e.source === 'SELF' ? 'tự đăng ký' : 'được giao'}</Descriptions.Item>
          <Descriptions.Item label="Hạn hoàn thành"><DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" /></Descriptions.Item>
          {e.estimatedHours != null && <Descriptions.Item label="Thời lượng dự kiến">{Number(e.estimatedHours)} giờ</Descriptions.Item>}
          {e.targetAudience && <Descriptions.Item label="Phù hợp với">{e.targetAudience}</Descriptions.Item>}
        </Descriptions>
      </Card>
      {e.objectives && <Card size="small" title="Mục tiêu">{text(e.objectives)}</Card>}
      {e.description && <Card size="small" title="Mô tả">{text(e.description)}</Card>}
      <Card size="small" title={`Việc bắt buộc còn lại (${missing.length})`}>
        {missing.length === 0
          ? <div className="bravo-sub">Bạn đã xong mọi hoạt động bắt buộc.</div>
          : <ul className="bravo-plain-list">
            {missing.map((a) => (
              <li key={a.activityId}>
                <div><ActivityLink a={a} onOpen={onOpen} /></div>
                <div className="bravo-sub">{ACTIVITY_TYPES[a.activityType]} · {requirement(a)}{a.lockReason && ` · ${a.lockReason}`}</div>
              </li>
            ))}
          </ul>}
      </Card>
    </div>
  )
}

/** Lịch học: chỉ khóa Blended. */
export function SessionsTab({ view, onOpen }: { view: LearnView; onOpen: Open }) {
  const rows = activitiesOf(view).flatMap((a) => a.sessions.map((s) => ({ ...s, activity: a })))
    .sort((x, y) => x.startTime.localeCompare(y.startTime))
  const columns: ColumnsType<LearnSession & { activity: LearnActivity }> = [
    { title: 'Thời gian', width: 170, render: (_, s) => <>{fmtDateTime(s.startTime)} – {fmtDateTime(s.endTime).slice(11)}</> },
    {
      title: 'Buổi học',
      render: (_, s) => <><ActivityLink a={s.activity} onOpen={onOpen} />{s.preparation && <div className="bravo-sub">Chuẩn bị: {s.preparation}</div>}</>,
    },
    { title: 'Giảng viên', width: 160, dataIndex: 'instructorName' },
    {
      title: 'Địa điểm', width: 190,
      render: (_, s) => <>
        {s.location && <div><EnvironmentOutlined aria-hidden /> {s.location}</div>}
        {s.meetingUrl && <a href={s.meetingUrl} target="_blank" rel="noreferrer"><LinkOutlined aria-hidden /> Tham gia trực tuyến</a>}
        {!s.location && !s.meetingUrl && '—'}
      </>,
    },
    { title: 'Trạng thái', width: 130, render: (_, s) => <LabelTag map={SESSION_STATUS} code={s.status} /> },
    { title: 'Điểm danh', width: 120, render: (_, s) => (s.attendanceStatus ? <LabelTag map={ATTENDANCE_STATUS} code={s.attendanceStatus} /> : '—') },
  ]
  return (
    <Card>
      <DataTable rowKey="sessionId" columns={columns} dataSource={rows} pagination={false} scroll={{ x: 960 }}
        locale={{ emptyText: 'Lớp chưa xếp lịch buổi học.' }} />
    </Card>
  )
}

/** Trạng thái một bài kiểm tra/bài tập đối với người học. */
function assessmentState(a: LearnActivity) {
  if (isDone(a)) return <StatusTag tone="success">Đạt</StatusTag>
  if (a.assessment?.isWaiting) return <StatusTag tone="warning">Chờ chấm</StatusTag>
  if (a.progress.bestScore != null) return <StatusTag tone="error">Chưa đạt</StatusTag>
  if (a.lockReason) return <StatusTag>Đang khóa</StatusTag>
  return <StatusTag>{a.assessment?.count ? 'Đang làm' : a.activityType === 'QUIZ' ? 'Chưa làm' : 'Chưa nộp'}</StatusTag>
}

export function AssessmentTab({ view, onOpen }: { view: LearnView; onOpen: Open }) {
  const rows = activitiesOf(view).filter((a) => a.assessment)
  const today = dayjs().format('YYYY-MM-DD')
  const columns: ColumnsType<LearnActivity> = [
    {
      title: 'Bài đánh giá',
      render: (_, a) => <><ActivityLink a={a} onOpen={onOpen} />
        <div className="bravo-sub">{ACTIVITY_TYPES[a.activityType]}{!a.isRequired && ' · tự chọn'}{a.lockReason && ` · ${a.lockReason}`}</div></>,
    },
    {
      title: 'Hạn nộp', width: 180,
      render: (_, a) => <DueDate date={a.assessment?.dueDate} overdue={!!a.assessment?.dueDate && a.assessment.dueDate < today && !a.assessment.count} none="Không hạn" />,
    },
    {
      title: 'Đã làm, nộp', width: 170,
      render: (_, a) => (a.assessment?.count
        ? <>{a.assessment.count}{a.activityType === 'QUIZ' && a.maxAttempts ? `/${a.maxAttempts}` : ''} lần<div className="bravo-sub">{fmtDateTime(a.assessment.lastAt)}</div></>
        : '—'),
    },
    { title: 'Điểm cao nhất', width: 120, align: 'right', render: (_, a) => (a.progress.bestScore == null ? '—' : fmtScore(a.progress.bestScore)) },
    { title: 'Điểm đạt', width: 90, align: 'right', render: (_, a) => fmtScore(a.passScore ?? 0) },
    { title: 'Trạng thái', width: 120, render: (_, a) => assessmentState(a) },
  ]
  return (
    <Card>
      <DataTable rowKey="activityId" columns={columns} dataSource={rows} pagination={false} scroll={{ x: 880 }}
        locale={{ emptyText: 'Khóa đào tạo không có bài kiểm tra hay bài tập.' }} />
    </Card>
  )
}

function BoardRow({ label, board }: { label: string; board: BoardKey }) {
  const { data, isLoading, error } = useForumBoard(board)
  const navigate = useNavigate()
  return (
    <li className="bravo-work-item">
      <div>
        <div>{label}</div>
        <div className="bravo-sub">
          {isLoading ? <Spin size="small" /> : error || !data ? (error as Error)?.message ?? 'Không mở được diễn đàn.'
            : <><BoardStatus board={data} /> {data.topicCount} chủ đề{data.lastActivityAt && ` · hoạt động cuối ${fmtDateTime(data.lastActivityAt)}`}</>}
        </div>
      </div>
      <Button disabled={!data} aria-label={`Mở ${label.toLowerCase()}`} onClick={() => navigate(boardPath(board))}>Mở</Button>
    </li>
  )
}

export function ForumTab({ e }: { e: LearnEnrollment }) {
  return (
    <Card>
      <ul className="bravo-plain-list">
        <BoardRow label="Diễn đàn chung của khóa" board={{ courseId: e.courseId, classId: null }} />
        {e.classId && <BoardRow label={`Diễn đàn lớp ${e.classCode}`} board={{ courseId: e.courseId, classId: e.classId }} />}
      </ul>
    </Card>
  )
}

/** Kết quả: hệ thống công nhận khi đủ hoạt động bắt buộc, hoặc QLĐT chốt; người học không tự xác nhận. */
export function ResultTab({ view }: { view: LearnView }) {
  const e = view.enrollment
  const required = activitiesOf(view).filter((a) => a.isRequired)
  const columns: ColumnsType<LearnActivity> = [
    { title: 'Hoạt động bắt buộc', render: (_, a) => <>{a.title}<div className="bravo-sub">{ACTIVITY_TYPES[a.activityType]}</div></> },
    { title: 'Điều kiện', width: 270, render: (_, a) => requirement(a) },
    { title: 'Điểm', width: 80, align: 'right', render: (_, a) => (a.progress.bestScore == null ? '—' : fmtScore(a.progress.bestScore)) },
    { title: 'Đáp ứng', width: 170, render: (_, a) => (isDone(a) ? <><StatusTag tone="success">Đã đạt</StatusTag><div className="bravo-sub">{fmtDateTime(a.progress.completedAt)}</div></> : <StatusTag>Chưa đạt</StatusTag>) },
  ]
  return (
    <div className="bravo-stack">
      <Card size="small" title="Kết quả khóa đào tạo">
        <Descriptions size="small" column={{ xs: 1, md: 2, xl: 2, xxl: 2 }}>
          <Descriptions.Item label="Trạng thái"><LabelTag map={ENROLLMENT_STATUS} code={e.status} /></Descriptions.Item>
          <Descriptions.Item label="Kết quả">{e.result ? <LabelTag map={RESULT_STATUS} code={e.result} /> : 'Chưa có'}</Descriptions.Item>
          <Descriptions.Item label="Điểm tổng">{e.finalScore == null ? 'Chưa có' : `${fmtScore(e.finalScore)} (trung bình điểm cao nhất các bài)`}</Descriptions.Item>
          <Descriptions.Item label="Ngày hoàn thành">{e.completedAt ? fmtDateTime(e.completedAt) : '—'}</Descriptions.Item>
          {e.finalizedAt && <Descriptions.Item label="Chốt kết quả">{fmtDateTime(e.finalizedAt)}</Descriptions.Item>}
        </Descriptions>
        {!e.result && e.canRecord && <div className="bravo-sub">Hệ thống tự công nhận khi bạn xong mọi hoạt động bắt buộc.</div>}
      </Card>
      <Card size="small" title={`Điều kiện đạt (${e.completedRequiredCount}/${e.requiredCount})`}>
        <DataTable size="small" rowKey="activityId" columns={columns} dataSource={required} pagination={false} scroll={{ x: 720 }} />
      </Card>
    </div>
  )
}
