import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Button, Card, Col, Empty, Input, Progress, Row, Segmented, Select, Space, Spin, Tag, Typography } from 'antd'
import { useMyCourses, type MyCoursesFilter } from '../../api/learning'
import type { MyCourseItem } from '../../api/types'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { DELIVERY_OPTIONS, ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'

const TABS = [
  { value: 'ACTIVE', label: 'Đang học' },
  { value: 'DONE', label: 'Đã kết thúc' },
  { value: 'ENDED', label: 'Đã rút/hủy' },
  { value: '', label: 'Tất cả' },
]

/** FR04-01, FR04-07: khóa học của tôi theo trạng thái, hình thức, nguồn (được giao / tự đăng ký), có tiến độ. */
export default function MyCoursesPage() {
  const [filter, setFilter] = useState<MyCoursesFilter>({ status: 'ACTIVE' })
  const { data, isFetching } = useMyCourses(filter)
  const patch = (p: Partial<MyCoursesFilter>) => setFilter((f) => ({ ...f, ...p }))

  return (
    <Space direction="vertical" size="middle" style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap>
          <Segmented options={TABS} value={filter.status ?? ''} onChange={(v) => patch({ status: v as string })} />
          <Select allowClear placeholder="Hình thức" style={{ width: 190 }} options={DELIVERY_OPTIONS} value={filter.mode} onChange={(mode) => patch({ mode })} />
          <Select allowClear placeholder="Nguồn" style={{ width: 150 }} value={filter.source} onChange={(source) => patch({ source })}
            options={[{ value: 'ASSIGNED', label: 'Được giao' }, { value: 'SELF', label: 'Tự đăng ký' }]} />
          <Input.Search allowClear placeholder="Tìm khóa học" style={{ width: 220 }} onSearch={(q) => patch({ q })} />
        </Space>
      </Card>
      <Spin spinning={isFetching}>
        {data && data.length === 0 && <Empty description="Chưa có khóa học nào ở mục này" />}
        <Row gutter={[16, 16]}>
          {data?.map((e) => <Col key={e.enrollmentId} xs={24} md={12} xl={8}><CourseCard e={e} /></Col>)}
        </Row>
      </Spin>
    </Space>
  )
}

function CourseCard({ e }: { e: MyCourseItem }) {
  const navigate = useNavigate()
  const learnable = !['WITHDRAWN', 'CANCELLED'].includes(e.status)
  const action = e.status === 'NOT_STARTED' ? 'Bắt đầu học' : e.status === 'IN_PROGRESS' ? 'Học tiếp' : 'Xem lại'
  return (
    <Card style={{ height: '100%' }} title={<Typography.Text strong>{e.courseCode}</Typography.Text>}
      extra={<LabelTag map={ENROLLMENT_STATUS} code={e.status} />}
      actions={learnable ? [<Button key="go" type="link" onClick={() => navigate(`/learn/${e.enrollmentId}`)}>{action}</Button>] : undefined}>
      <Typography.Title level={5} style={{ marginTop: 0 }}>{e.courseName}</Typography.Title>
      <Space wrap size={[6, 6]}>
        <StatusTag code={e.deliveryMode} />
        <Tag color={e.source === 'SELF' ? 'default' : 'blue'}>{e.sourceLabel}</Tag>
        {e.classCode && <Tag>Lớp {e.classCode}</Tag>}
        {e.result && <StatusTag code={e.result} />}
      </Space>
      <Progress percent={Number(e.progressPercent)} size="small" style={{ marginTop: 12 }}
        status={e.status === 'COMPLETED' ? 'success' : e.isOverdue ? 'exception' : 'normal'} />
      <Typography.Text type={e.isOverdue ? 'danger' : 'secondary'} style={{ fontSize: 13 }}>
        {e.completedAt ? `Hoàn thành ${fmtDateTime(e.completedAt)}`
          : e.dueDate ? `Hạn ${fmtDate(e.dueDate)}${e.isOverdue ? ' – quá hạn' : ''}` : 'Không giới hạn thời gian'}
        {e.lastAccessAt && !e.completedAt && ` · học gần nhất ${fmtDateTime(e.lastAccessAt)}`}
      </Typography.Text>
    </Card>
  )
}
