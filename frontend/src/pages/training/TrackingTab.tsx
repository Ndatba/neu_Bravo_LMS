import { useState } from 'react'
import { Alert, App, Button, Empty, Progress, Space, Spin, Switch, Table, Tag, Tooltip, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { CheckCircleFilled, ClockCircleOutlined, LockOutlined, MinusCircleOutlined, SyncOutlined } from '@ant-design/icons'
import { useClassTracking, useFinalizeClass } from '../../api/blended'
import type { ClassDetail, TrackingActivity, TrackingCell, TrackingLearner } from '../../api/types'
import ActivityIcon from '../../components/ActivityIcon'
import { LabelTag } from '../../components/StatusTag'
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
          <strong> {data.willFailCount} người</strong> còn thiếu yêu cầu bắt buộc sẽ chuyển <Tag color="warning">Không đạt</Tag>
          và nhận thông báo. Không hoàn tác được.
        </p>
        {failing.length > 0 && (
          <ul style={{ paddingLeft: 20, maxHeight: 220, overflow: 'auto' }}>
            {failing.map((l) => <li key={l.enrollmentId}><strong>{l.fullName}</strong>: {l.missing.join('; ')}</li>)}
          </ul>
        )}
      </>
    ),
    okText: 'Chốt kết quả', okButtonProps: { danger: true }, cancelText: 'Hủy',
    onOk: () => finalize.mutateAsync().then((t) => message.success(
      `Đã chốt: ${t.learners.filter((l) => l.status === 'COMPLETED').length} đạt, ${t.learners.filter((l) => l.status === 'CLOSED').length} không đạt`)),
  })

  const rows = onlyMissing ? data.learners.filter((l) => l.missing.length > 0) : data.learners
  const columns: ColumnsType<TrackingLearner> = [
    {
      title: 'Học viên', fixed: 'left', width: 200,
      render: (_, l) => (
        <>
          <div><strong>{l.fullName}</strong></div>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>{l.employeeCode}{l.departmentName ? ` · ${l.departmentName}` : ''}</Typography.Text>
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
      title: 'Tiến độ', width: 120, sorter: (a, b) => a.progressPercent - b.progressPercent,
      render: (_, l) => <Progress percent={Number(l.progressPercent)} size="small" status={l.status === 'COMPLETED' ? 'success' : l.status === 'CLOSED' ? 'exception' : 'normal'} />,
    },
    {
      title: 'Kết quả', width: 150, fixed: 'right',
      render: (_, l) => (
        <Space direction="vertical" size={0}>
          <LabelTag map={ENROLLMENT_STATUS} code={l.status} />
          {l.finalScore != null && <Typography.Text type="secondary" style={{ fontSize: 12 }}>Điểm tổng hợp {Number(l.finalScore).toLocaleString('vi-VN')}</Typography.Text>}
          {l.missing.length > 0 && (
            <Tooltip title={<ul style={{ margin: 0, paddingLeft: 16 }}>{l.missing.map((m) => <li key={m}>{m}</li>)}</ul>}>
              <Typography.Text type="warning" style={{ fontSize: 12, cursor: 'help' }}>Còn thiếu {l.missing.length} yêu cầu</Typography.Text>
            </Tooltip>
          )}
        </Space>
      ),
    },
  ]

  return (
    <Space direction="vertical" size={12} style={{ width: '100%' }}>
      {data.finalized ? (
        <Alert type="success" showIcon icon={<LockOutlined />} message={`Đã chốt kết quả bởi ${data.finalizedByName ?? '—'} lúc ${fmtDateTime(data.finalizedAt)}`}
          description="Kết quả học viên đã cố định; điểm danh không sửa được nữa." />
      ) : cls.canManage && (
        <Alert type={data.canFinalize ? 'info' : 'warning'} showIcon
          message={data.canFinalize ? `Sẵn sàng chốt kết quả — ${data.willFailCount} học viên chưa đủ điều kiện sẽ chuyển "Không đạt"` : 'Chưa chốt được kết quả'}
          description={data.finalizeIssues.length > 0 && <ul style={{ margin: 0, paddingLeft: 20 }}>{data.finalizeIssues.map((m) => <li key={m}>{m}</li>)}</ul>}
          action={<Button type="primary" danger disabled={!data.canFinalize} loading={finalize.isPending} onClick={confirm}>Chốt kết quả</Button>} />
      )}
      {data.warnings.length > 0 && !data.finalized && (
        <Alert type="warning" showIcon message="Lưu ý trước khi chốt"
          description={<ul style={{ margin: 0, paddingLeft: 20 }}>{data.warnings.map((m) => <li key={m}>{m}</li>)}</ul>} />
      )}
      <Space wrap>
        <Switch checked={onlyMissing} onChange={setOnlyMissing} /> <span>Chỉ học viên còn thiếu yêu cầu</span>
        <Typography.Text type="secondary">
          · Hoàn thành {data.learners.filter((l) => l.status === 'COMPLETED').length}/{data.learners.length}
        </Typography.Text>
      </Space>
      {data.learners.length === 0 ? <Empty description="Lớp chưa có học viên" /> : (
        <Table rowKey="enrollmentId" size="small" bordered columns={columns} dataSource={rows}
          scroll={{ x: 470 + data.activities.length * 130 }} pagination={{ pageSize: 30, hideOnSinglePage: true }} />
      )}
    </Space>
  )
}

function ActivityTitle({ a }: { a: TrackingActivity }) {
  return (
    <Tooltip title={`${a.moduleTitle} › ${a.title} (${ACTIVITY_TYPES[a.activityType] ?? a.activityType}${a.isRequired ? ', bắt buộc' : ', tùy chọn'}${a.passScore != null ? `, đạt ≥ ${a.passScore}` : ''})`}>
      <Space size={4} style={{ fontWeight: a.isRequired ? 600 : 400 }}>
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
  const icon = cell.status === 'COMPLETED' ? <CheckCircleFilled style={{ color: '#52c41a' }} />
    : cell.pending ? <ClockCircleOutlined style={{ color: '#1677ff' }} />
      : cell.status === 'IN_PROGRESS' ? <SyncOutlined style={{ color: '#faad14' }} />
        : <MinusCircleOutlined style={{ color: '#bfbfbf' }} />
  return (
    <Space direction="vertical" size={0}>
      <Space size={4}>
        {icon}
        {cell.score != null && <strong>{Number(cell.score).toLocaleString('vi-VN')}</strong>}
      </Space>
      {cell.detail && (
        <Typography.Text type={cell.pending ? undefined : 'secondary'} style={{ fontSize: 12 }}>
          {a.activityType === 'VIDEO' ? `Đã xem ${cell.detail}` : cell.detail}
        </Typography.Text>
      )}
    </Space>
  )
}
