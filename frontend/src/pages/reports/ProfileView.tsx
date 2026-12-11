import { useState } from 'react'
import { Card, Col, Descriptions, Empty, Progress, Row, Segmented, Space, Statistic, Table, Tag, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { useTrainingProfile } from '../../api/reports'
import type { ProfileEnrollment, ProfilePath } from '../../api/types'
import StatusTag from '../../components/StatusTag'
import { fmtScore } from '../../components/charts'
import { fmtDate, fmtDateTime } from '../../lib/time'
import { ExportButton } from './shared'

const MODE: Record<string, string> = { SELF_PACED: 'Self-paced', BLENDED: 'Blended' }

/**
 * FR06-05 Hồ sơ đào tạo cá nhân: mọi lần ghi danh (mỗi phiên bản/lần học một dòng — kết quả cũ không bị ghi đè), nguồn, kết quả,
 * ngày hoàn thành; và các chương trình được giao. `userId` trống = hồ sơ của chính mình.
 */
export default function ProfileView({ userId }: { userId?: number }) {
  const { data, isLoading, error } = useTrainingProfile(userId)
  const [view, setView] = useState<'all' | 'done' | 'active' | 'other'>('all')
  if (error) return <Empty description={(error as Error).message} />
  if (!data) return <Card loading={isLoading} variant="borderless" />
  const s = data.summary
  const list = data.enrollments.filter((e) =>
    view === 'all' ? true
      : view === 'done' ? e.status === 'COMPLETED'
        : view === 'active' ? ['NOT_STARTED', 'IN_PROGRESS'].includes(e.status)
          : ['CLOSED', 'WITHDRAWN', 'CANCELLED'].includes(e.status))
  const cols: ColumnsType<ProfileEnrollment> = [
    {
      title: 'Khóa học',
      render: (_, e) => (
        <>
          <b>{e.courseCode}</b> {e.courseName}
          <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{MODE[e.deliveryMode]} · bản {e.versionNo}{e.classCode ? ` · lớp ${e.classCode}` : ''}</Typography.Text></div>
        </>
      ),
    },
    { title: 'Nguồn', dataIndex: 'sourceLabel', width: 170 },
    { title: 'Ghi danh', dataIndex: 'enrolledAt', width: 110, render: (v: string) => fmtDateTime(v).slice(0, 10) },
    { title: 'Hạn', dataIndex: 'dueDate', width: 110, render: (v: string | null, e) => <>{fmtDate(v)}{e.isOverdue && <div><Tag color="red">Quá hạn</Tag></div>}</> },
    { title: 'Trạng thái', width: 170, render: (_, e) => <StatusTag code={e.status} /> },
    { title: 'Tiến độ', width: 130, render: (_, e) => <Progress percent={Number(e.progressPercent)} size="small" /> },
    { title: 'Kết quả', width: 110, render: (_, e) => <><StatusTag code={e.result} />{e.finalScore != null && <div>{fmtScore(e.finalScore)} điểm</div>}</> },
    { title: 'Hoàn thành', dataIndex: 'completedAt', width: 140, render: fmtDateTime },
  ]
  const pathCols: ColumnsType<ProfilePath> = [
    { title: 'Chương trình', render: (_, p) => <><b>{p.code}</b> {p.name}</> },
    { title: 'Ngày giao', dataIndex: 'assignedAt', render: (v: string) => fmtDateTime(v).slice(0, 10) },
    { title: 'Hạn', dataIndex: 'dueDate', render: fmtDate },
    {
      title: 'Khóa bắt buộc đạt', width: 220,
      render: (_, p) => <Progress size="small" percent={p.requiredCount ? Math.round((p.passedRequired * 100) / p.requiredCount) : 0}
        format={() => `${p.passedRequired}/${p.requiredCount}`} status={p.isCompleted ? 'success' : p.isOverdue ? 'exception' : 'active'} />,
    },
    { title: 'Trạng thái', render: (_, p) => (p.isCompleted ? <Tag color="success">Hoàn thành</Tag> : p.isOverdue ? <Tag color="red">Quá hạn</Tag> : <Tag color="processing">Đang thực hiện</Tag>) },
  ]
  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Descriptions size="small" column={{ xs: 1, md: 3 }} items={[
        { label: 'Nhân viên', children: <b>{data.fullName}</b> },
        { label: 'Mã nhân viên', children: data.employeeCode },
        { label: 'Phòng ban', children: data.departmentName ?? '—' },
        { label: 'Chức danh', children: data.positionName ?? '—' },
      ]} />
      <Row gutter={[16, 16]}>
        <Col xs={12} md={4}><Statistic title="Lượt học" value={s.total} /></Col>
        <Col xs={12} md={4}><Statistic title="Hoàn thành" value={s.completed} /></Col>
        <Col xs={12} md={4}><Statistic title="Đang học" value={s.active} /></Col>
        <Col xs={12} md={4}><Statistic title="Chưa đạt" value={s.closed} /></Col>
        <Col xs={12} md={4}><Statistic title="Điểm TB" value={fmtScore(s.averageScore)} /></Col>
        <Col xs={12} md={4}><Statistic title="Giờ đã hoàn thành" value={Number(s.completedHours).toLocaleString('vi-VN')} /></Col>
      </Row>
      <Space wrap>
        <Segmented value={view} onChange={(v) => setView(v as typeof view)} options={[
          { value: 'all', label: `Tất cả (${data.enrollments.length})` },
          { value: 'done', label: 'Hoàn thành' },
          { value: 'active', label: 'Đang học' },
          { value: 'other', label: 'Chưa đạt / đã rút' },
        ]} />
        <ExportButton path={userId ? `/api/reports/learners/${userId}/profile/export` : '/api/my/profile/export'} />
        {s.overdue > 0 && <Typography.Text type="danger">{s.overdue} khóa đang quá hạn</Typography.Text>}
      </Space>
      <Table size="small" rowKey="enrollmentId" dataSource={list} columns={cols} scroll={{ x: 1000 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true }} locale={{ emptyText: 'Chưa có lượt học nào' }} />
      <Typography.Title level={5} style={{ margin: 0 }}>Chương trình đào tạo được giao</Typography.Title>
      <Table size="small" rowKey="trainingAssignmentId" dataSource={data.paths} columns={pathCols} pagination={false}
        locale={{ emptyText: 'Chưa được giao chương trình nào' }} />
    </Space>
  )
}
