import { useNavigate, Link } from 'react-router-dom'
import { Button, Card } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import type { TaskPath, TaskPathCourse } from '../../api/types'
import DueDate from '../../components/DueDate'
import ProgressCell from '../../components/ProgressCell'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { ENROLLMENT_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'

/** Chưa hoàn thành trước, trong đó hạn gần nhất (kể cả đã qua) trước; không hạn sau cùng. */
export const byUrgency = (a: TaskPath, b: TaskPath) =>
  Number(a.isCompleted) - Number(b.isCompleted) || (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')

/** Một chương trình được giao: tiến độ theo khóa bắt buộc được công nhận (BR-16) và bảng khóa theo thứ tự. */
export default function PathCard({ p }: { p: TaskPath }) {
  const navigate = useNavigate()
  const columns: ColumnsType<TaskPathCourse> = [
    { title: 'STT', width: 56, align: 'right', render: (_, c) => c.sortOrder },
    {
      title: 'Khóa đào tạo',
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
        ? <Button size="small" disabled={c.isLocked} title={c.isLocked ? c.waiting ?? undefined : undefined} aria-label={`${c.currentStatus === 'NOT_STARTED' ? 'Bắt đầu' : 'Học tiếp'} ${c.code}`} onClick={() => navigate(`/learn/${c.currentEnrollmentId}`)}>{c.currentStatus === 'NOT_STARTED' ? 'Bắt đầu' : 'Học tiếp'}</Button>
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
      <DataTable rowKey="courseId" size="small" pagination={false} columns={columns} dataSource={p.courses} scroll={{ x: 760 }} />
    </Card>
  )
}
