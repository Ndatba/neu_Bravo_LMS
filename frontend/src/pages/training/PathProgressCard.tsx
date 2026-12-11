import { useMemo, useState } from 'react'
import { Card, Col, Input, Progress, Row, Segmented, Space, Statistic, Table, Tag, Tooltip, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { usePathProgress } from '../../api/blended'
import type { PathDetail, PathProgressCell, PathProgressLearner } from '../../api/types'
import { ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'

type Filter = 'all' | 'done' | 'doing' | 'overdue'

/**
 * FR04-20: tiến độ chương trình theo từng người được giao. Mỗi chương trình tính độc lập từ ghi danh Đạt cùng khóa (BR-16) —
 * khóa được công nhận từ ghi danh khác (tự học, chương trình khác) có nhãn riêng.
 */
export default function PathProgressCard({ path }: { path: PathDetail }) {
  const { data, isLoading } = usePathProgress(path.learningPathId)
  const [filter, setFilter] = useState<Filter>('all')
  const [kw, setKw] = useState('')

  const rows = useMemo(() => (data?.learners ?? []).filter((l) => {
    if (filter === 'done' && !l.isCompleted) return false
    if (filter === 'doing' && l.isCompleted) return false
    if (filter === 'overdue' && !(l.isOverdue && !l.isCompleted)) return false
    const k = kw.trim().toLowerCase()
    return !k || l.fullName.toLowerCase().includes(k) || l.employeeCode.toLowerCase().includes(k)
  }), [data, filter, kw])

  const columns: ColumnsType<PathProgressLearner> = [
    {
      title: 'Nhân viên', fixed: 'left', width: 220,
      render: (_, l) => (
        <>
          <div><strong>{l.fullName}</strong></div>
          <Typography.Text type="secondary" style={{ fontSize: 12 }}>{l.employeeCode}{l.departmentName ? ` · ${l.departmentName}` : ''}</Typography.Text>
        </>
      ),
    },
    {
      title: 'Giao / hạn', width: 150,
      render: (_, l) => (
        <>
          <div>{fmtDateTime(l.assignedAt).slice(0, 10)}</div>
          <div>
            {l.dueDate ? `Hạn ${fmtDate(l.dueDate)}` : 'Không hạn'}
            {l.isOverdue && !l.isCompleted && <Tag color="error" style={{ marginLeft: 4 }}>Quá hạn</Tag>}
          </div>
        </>
      ),
    },
    {
      title: 'Tiến độ', width: 170, sorter: (a, b) => a.percent - b.percent,
      render: (_, l) => (
        <Tooltip title={`${l.passedRequired}/${data?.requiredCount ?? 0} khóa bắt buộc đã đạt`}>
          <Progress percent={l.percent} size="small" status={l.isCompleted ? 'success' : l.isOverdue ? 'exception' : 'active'} />
        </Tooltip>
      ),
    },
    ...(data?.courses ?? []).map((c) => ({
      title: (
        <Tooltip title={c.name}>
          <span>{c.code}{!c.isRequired && <Typography.Text type="secondary"> (tự chọn)</Typography.Text>}</span>
        </Tooltip>
      ),
      key: `c${c.courseId}`,
      width: 170,
      render: (_: unknown, l: PathProgressLearner) => <CourseCell cell={l.courses.find((x) => x.courseId === c.courseId)} />,
    })),
  ]

  return (
    <Card title="Tiến độ của nhân viên được giao">
      <Row gutter={16} style={{ marginBottom: 16 }}>
        <Col xs={8} md={4}><Statistic title="Được giao" value={data?.learnerCount ?? 0} /></Col>
        <Col xs={8} md={4}><Statistic title="Hoàn thành" value={data?.completedCount ?? 0} valueStyle={{ color: '#389e0d' }} /></Col>
        <Col xs={8} md={4}><Statistic title="Quá hạn" value={data?.overdueCount ?? 0} valueStyle={{ color: data?.overdueCount ? '#cf1322' : undefined }} /></Col>
      </Row>
      <Space wrap style={{ marginBottom: 12 }}>
        <Segmented<Filter> value={filter} onChange={setFilter} options={[
          { value: 'all', label: 'Tất cả' }, { value: 'doing', label: 'Chưa hoàn thành' },
          { value: 'done', label: 'Hoàn thành' }, { value: 'overdue', label: 'Quá hạn' },
        ]} />
        <Input.Search allowClear placeholder="Tìm tên hoặc mã nhân viên" style={{ width: 260 }} onSearch={setKw} onChange={(e) => !e.target.value && setKw('')} />
      </Space>
      <Table rowKey="trainingAssignmentId" size="small" loading={isLoading} columns={columns} dataSource={rows}
        scroll={{ x: 560 + (data?.courses.length ?? 0) * 170 }} pagination={{ pageSize: 20, hideOnSinglePage: true }}
        locale={{ emptyText: 'Không có nhân viên phù hợp' }} />
      <Typography.Paragraph type="secondary" style={{ marginTop: 8, marginBottom: 0 }}>
        Khóa bắt buộc tính đạt khi nhân viên có một ghi danh Đạt cùng khóa (mọi phiên bản), không phụ thuộc ghi danh do chương trình nào tạo.
        “Công nhận từ ghi danh khác”: kết quả lấy từ tự học hoặc chương trình khác.
      </Typography.Paragraph>
    </Card>
  )
}

function CourseCell({ cell }: { cell?: PathProgressCell }) {
  if (!cell) return null
  if (cell.isPassed) {
    return (
      <Space direction="vertical" size={0}>
        <Tag color="success">Đạt{cell.passedAt ? ` ${fmtDateTime(cell.passedAt).slice(0, 10)}` : ''}</Tag>
        {cell.isRecognizedFromOther && <Typography.Text type="secondary" style={{ fontSize: 12 }}>Công nhận từ ghi danh khác</Typography.Text>}
      </Space>
    )
  }
  if (!cell.currentEnrollmentId) return <Typography.Text type="secondary">Chưa ghi danh</Typography.Text>
  const [label, color] = ENROLLMENT_STATUS[cell.currentStatus ?? ''] ?? ['Đang học', 'processing']
  return (
    <Space direction="vertical" size={0}>
      <Tag color={color}>{label}</Tag>
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>{Number(cell.currentProgress ?? 0).toLocaleString('vi-VN')}%</Typography.Text>
    </Space>
  )
}
