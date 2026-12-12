import { useState } from 'react'
import { Alert, App, Button, Space, Spin, Switch, Table, Tooltip, Typography } from 'antd'
import EmptyState from '../../components/EmptyState'
import type { ColumnsType } from 'antd/es/table'
import { CheckCircleFilled, ClockCircleOutlined, LockOutlined, MinusCircleOutlined, SyncOutlined } from '@ant-design/icons'
import { useClassTracking, useFinalizeClass } from '../../api/blended'
import type { ClassDetail, TrackingActivity, TrackingCell, TrackingLearner } from '../../api/types'
import ActivityIcon from '../../components/ActivityIcon'
import ProgressCell from '../../components/ProgressCell'
import { LabelTag } from '../../components/StatusTag'
import { fmtScore } from '../../lib/format'
import { ACTIVITY_TYPES, ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'

/**
 * Theo dõi học viên × hoạt động của lớp (FR04-16) và chốt kết quả (FR04-19). GV lớp xem; QLĐT chốt khi lớp đã kết thúc và
 * không còn bài chờ chấm — người chưa đủ điều kiện chuyển "Không đạt", không tự đánh dấu mọi người đạt.
 */
export default function TrackingTab({ cls }: { cls: ClassDetail }) {
  const { data, isLoading, error } = useClassTracking(cls.classId)
  const finalize = useFinalizeClass(cls.classId)
  const { message, modal } = App.useApp()
  const [onlyMissing, setOnlyMissing] = useState(false)

  if (isLoading) return <Spin />
  if (error || !data) return <Alert type="error" showIcon message={error?.message ?? 'Không tải được dữ liệu theo dõi'} />

  const failing = data.learners.filter((l) => l.status === 'NOT_STARTED' || l.status === 'IN_PROGRESS')
  const confirm = () => modal.confirm({
    title: `Chốt kết quả lớp ${data.classCode}?`,
    width: 560,
    content: (
      <>
        <p>
          Hệ thống xét lại từng học viên theo dữ liệu đã ghi nhận. Người đủ điều kiện được công nhận hoàn thành;
          <strong> {data.willFailCount} người</strong> còn thiếu yêu cầu bắt buộc sẽ chuyển “Không đạt” và nhận thông báo. Không hoàn tác được.
        </p>
        {failing.length > 0 && (
          <ul style={{ paddingLeft: 20, maxHeight: 220, overflow: 'auto' }}>
            {failing.map((l) => <li key={l.enrollmentId}><strong>{l.fullName}</strong>: {l.missing.join('; ')}</li>)}
          </ul>
        )}
      </>
    ),
    okText: 'Chốt kết quả', okButtonProps: { danger: true },
    onOk: () => finalize.mutateAsync().then((t) => message.success(
      `Đã chốt: ${t.learners.filter((l) => l.status === 'COMPLETED').length} đạt, ${t.learners.filter((l) => l.status === 'CLOSED').length} không đạt`)),
  })

  const rows = onlyMissing ? data.learners.filter((l) => l.missing.length > 0) : data.learners
  const columns: ColumnsType<TrackingLearner> = [
    {
      title: 'Học viên', fixed: 'left', width: 200,
      render: (_, l) => (
        <>
          {l.fullName}
          <div className="bravo-sub">{l.employeeCode}{l.departmentName ? ` · ${l.departmentName}` : ''}</div>
        </>
      ),
    },
    ...data.activities.map((a) => ({
      key: `a${a.activityId}`,
      width: 130,
      title: <ActivityTitle a={a} />,
      render: (_: unknown, l: TrackingLearner) => <Cell a={a} cell={l.cells.find((c) => c.activityId === a.activityId)} />,
    })),
    {
      title: 'Tiến độ', width: 150, sorter: (a, b) => a.progressPercent - b.progressPercent,
      render: (_, l) => <ProgressCell value={l.progressPercent} done={l.status === 'COMPLETED'} />,
    },
    {
      title: 'Kết quả', width: 150, fixed: 'right',
      render: (_, l) => (
        <>
          <LabelTag map={ENROLLMENT_STATUS} code={l.status} />
          {l.finalScore != null && <div className="bravo-sub">Điểm tổng hợp {fmtScore(l.finalScore)}</div>}
          {l.missing.length > 0 && (
            <Tooltip title={<ul style={{ margin: 0, paddingLeft: 16 }}>{l.missing.map((m) => <li key={m}>{m}</li>)}</ul>}>
              <div className="bravo-sub" tabIndex={0} style={{ textDecoration: 'underline dotted' }}>Còn thiếu {l.missing.length} yêu cầu</div>
            </Tooltip>
          )}
        </>
      ),
    },
  ]

  return (
    <div className="bravo-stack">
      {data.finalized ? (
        <Alert type="success" showIcon icon={<LockOutlined />} message={`Đã chốt kết quả bởi ${data.finalizedByName ?? '—'} lúc ${fmtDateTime(data.finalizedAt)}`}
          description="Kết quả học viên đã cố định; điểm danh không sửa được nữa." />
      ) : cls.canManage && (
        <Alert type={data.canFinalize ? 'info' : 'warning'} showIcon
          message={data.canFinalize ? `Sẵn sàng chốt kết quả: ${data.willFailCount} học viên chưa đủ điều kiện sẽ chuyển "Không đạt"` : 'Chưa chốt được kết quả'}
          description={data.finalizeIssues.length > 0 && <ul style={{ margin: 0, paddingLeft: 20 }}>{data.finalizeIssues.map((m) => <li key={m}>{m}</li>)}</ul>}
          action={<Button danger disabled={!data.canFinalize} loading={finalize.isPending} onClick={confirm}>Chốt kết quả</Button>} />
      )}
      {data.warnings.length > 0 && !data.finalized && (
        <Alert type="warning" showIcon message="Lưu ý trước khi chốt"
          description={<ul style={{ margin: 0, paddingLeft: 20 }}>{data.warnings.map((m) => <li key={m}>{m}</li>)}</ul>} />
      )}
      <Space wrap size={8}>
        <Switch id="only-missing" checked={onlyMissing} onChange={setOnlyMissing} /> <label htmlFor="only-missing">Chỉ học viên còn thiếu yêu cầu</label>
        <Typography.Text type="secondary">
          Hoàn thành {data.learners.filter((l) => l.status === 'COMPLETED').length}/{data.learners.length}
        </Typography.Text>
      </Space>
      {data.learners.length === 0 ? <EmptyState kind="people" description="Lớp chưa có học viên." /> : (
        <Table rowKey="enrollmentId" size="small" columns={columns} dataSource={rows}
          locale={{ emptyText: 'Không có học viên nào còn thiếu yêu cầu.' }}
          scroll={{ x: 500 + data.activities.length * 130 }} pagination={{ pageSize: 30, hideOnSinglePage: true }} />
      )}
    </div>
  )
}

function ActivityTitle({ a }: { a: TrackingActivity }) {
  return (
    <Tooltip title={`${a.moduleTitle} › ${a.title} (${ACTIVITY_TYPES[a.activityType] ?? a.activityType}${a.isRequired ? ', bắt buộc' : ', tùy chọn'}${a.passScore != null ? `, đạt ≥ ${a.passScore}` : ''})`}>
      <Space size={4} tabIndex={0} style={{ fontWeight: a.isRequired ? 600 : 400 }}>
        <ActivityIcon type={a.activityType} />
        <span style={{ display: 'inline-block', maxWidth: 90, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', verticalAlign: 'bottom' }}>
          {a.title}
        </span>
        {!a.isRequired && <Typography.Text type="secondary">*</Typography.Text>}
      </Space>
    </Tooltip>
  )
}

function Cell({ a, cell }: { a: TrackingActivity; cell?: TrackingCell }) {
  if (!cell) return null
  const icon = cell.status === 'COMPLETED' ? <CheckCircleFilled aria-label="Hoàn thành" style={{ color: 'var(--bravo-success)' }} />
    : cell.pending ? <ClockCircleOutlined aria-label="Chờ xử lý" style={{ color: 'var(--bravo-warning)' }} />
      : cell.status === 'IN_PROGRESS' ? <SyncOutlined aria-label="Đang học" style={{ color: 'var(--bravo-info)' }} />
        : <MinusCircleOutlined aria-label="Chưa bắt đầu" style={{ color: 'var(--bravo-border-control)' }} />
  return (
    <>
      <Space size={4}>
        {icon}
        {cell.score != null && fmtScore(cell.score)}
      </Space>
      {cell.detail && <div className="bravo-sub">{a.activityType === 'VIDEO' ? `Đã xem ${cell.detail}` : cell.detail}</div>}
    </>
  )
}
