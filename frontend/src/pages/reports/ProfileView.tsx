import { useState } from 'react'
import { Alert, Button, Card, Col, Descriptions, Row, Segmented, Skeleton, Space, Statistic } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { useTrainingProfile } from '../../api/reports'
import type { ProfileEnrollment, ProfilePath } from '../../api/types'
import DueDate from '../../components/DueDate'
import FilterBar from '../../components/FilterBar'
import ProgressCell from '../../components/ProgressCell'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { fmtScore } from '../../lib/format'
import { ENROLLMENT_STATUS, RESULT_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'
import { useActiveRole } from '../../auth/activeRole'
import EnrollmentDrawer from '../training/EnrollmentDrawer'
import ExportButtons from './ExportButtons'

const EXCLUDED = ['WITHDRAWN', 'CANCELLED']

/**
 * FR06-05 Hồ sơ đào tạo cá nhân: mọi lần ghi danh (mỗi phiên bản/lần học một dòng — kết quả cũ không bị ghi đè), nguồn, kết quả,
 * ngày hoàn thành; và các chương trình được giao. `userId` trống = hồ sơ của chính mình.
 */
export default function ProfileView({ userId }: { userId?: number }) {
  const { data, error, refetch } = useTrainingProfile(userId)
  const [view, setView] = useState<'valid' | 'done' | 'active' | 'closed' | 'excluded'>('valid')
  const [viewing, setViewing] = useState<number>()
  // QLĐT xem hồ sơ người khác mở được chi tiết từng ghi danh; nhân viên mở trang học từ "Khóa đào tạo của tôi"
  const canOpen = useActiveRole() === 'TM' && !!userId
  if (error) return <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />
  if (!data) return <Card><Skeleton active /></Card>
  const s = data.summary
  const list = data.enrollments.filter((e) =>
    view === 'excluded' ? EXCLUDED.includes(e.status)
      : view === 'done' ? e.status === 'COMPLETED'
        : view === 'active' ? ['NOT_STARTED', 'IN_PROGRESS'].includes(e.status)
          : view === 'closed' ? e.status === 'CLOSED' : !EXCLUDED.includes(e.status))
  const excluded = data.enrollments.filter((e) => EXCLUDED.includes(e.status)).length
  const cols: ColumnsType<ProfileEnrollment> = [
    {
      title: 'Khóa đào tạo',
      width: 260,
      render: (_, e) => (
        <>
          {canOpen
            ? <Button type="link" className="bravo-inline-link" onClick={() => setViewing(e.enrollmentId)}>{e.courseCode} – {e.courseName}</Button>
            : `${e.courseCode} – ${e.courseName}`}
          <div className="bravo-sub">{deliveryMode(e.deliveryMode)} · Phiên bản {e.versionNo}{e.classCode ? ` · Lớp ${e.classCode}` : ''}</div>
        </>
      ),
    },
    { title: 'Nguồn', dataIndex: 'sourceLabel', width: 160 },
    { title: 'Ghi danh', dataIndex: 'enrolledAt', width: 110, render: (v: string) => fmtDateTime(v).slice(0, 10) },
    { title: 'Hạn hoàn thành', width: 190, render: (_, e) => <DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" /> },
    { title: 'Trạng thái học', width: 150, render: (_, e) => <LabelTag map={ENROLLMENT_STATUS} code={e.status} /> },
    { title: 'Tiến độ', width: 130, render: (_, e) => <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} /> },
    { title: 'Kết quả', width: 110, render: (_, e) => e.result ? <><LabelTag map={RESULT_STATUS} code={e.result} />{e.finalScore != null && <div className="bravo-sub">{fmtScore(e.finalScore)} điểm</div>}</> : <span className="bravo-sub">Chưa có</span> },
    { title: 'Ngày hoàn thành', dataIndex: 'completedAt', width: 150, render: (v?: string) => fmtDateTime(v) || '—' },
  ]
  const pathCols: ColumnsType<ProfilePath> = [
    { title: 'Chương trình', render: (_, p) => <>{p.code} – {p.name}</> },
    { title: 'Ngày giao', dataIndex: 'assignedAt', render: (v: string) => fmtDateTime(v).slice(0, 10) },
    { title: 'Hạn hoàn thành', render: (_, p) => <DueDate date={p.dueDate} overdue={p.isOverdue} none="Không hạn" /> },
    {
      title: 'Khóa bắt buộc đạt', width: 220,
      render: (_, p) => (
        <>
          <ProgressCell value={p.requiredCount ? (p.passedRequired * 100) / p.requiredCount : 0} done={p.isCompleted} />
          <div className="bravo-sub">{p.passedRequired}/{p.requiredCount} khóa</div>
        </>
      ),
    },
    { title: 'Trạng thái', render: (_, p) => (p.isCompleted ? <StatusTag tone="success">Hoàn thành</StatusTag> : <StatusTag tone="processing">Đang thực hiện</StatusTag>) },
  ]
  return (
    <div className="bravo-stack">
      <Card>
      <Descriptions size="small" column={{ xs: 1, md: 3 }} items={[
        { label: 'Nhân viên', children: data.fullName },
        { label: 'Mã nhân viên', children: data.employeeCode },
        { label: 'Phòng ban', children: data.departmentName ?? '—' },
        { label: 'Chức danh', children: data.positionName ?? '—' },
      ]} />
      <Row gutter={[16, 16]} style={{ marginTop: 8 }}>
        <Col xs={12} md={4}><Statistic title="Lượt học" value={s.total} /></Col>
        <Col xs={12} md={4}><Statistic title="Hoàn thành" value={s.completed} /></Col>
        <Col xs={12} md={4}><Statistic title="Đang học" value={s.active} /></Col>
        <Col xs={12} md={4}><Statistic title="Đã chốt, chưa đạt" value={s.closed} /></Col>
        <Col xs={12} md={4}><Statistic title="Điểm TB" value={fmtScore(s.averageScore)} /></Col>
        <Col xs={12} md={4}><Statistic title="Giờ đã hoàn thành" value={Number(s.completedHours).toLocaleString('vi-VN')} /></Col>
      </Row>
      </Card>
      <Card title="Lịch sử khóa đào tạo" extra={<Space><ExportButtons path={userId ? `/api/reports/learners/${userId}/profile/export` : '/api/my/profile/export'} /></Space>}>
      <FilterBar>
        <Segmented aria-label="Lọc lượt học" value={view} onChange={(v) => setView(v as typeof view)} options={[
          { value: 'valid', label: `Hợp lệ (${data.enrollments.length - excluded})` },
          { value: 'active', label: 'Chưa hoàn thành' },
          { value: 'done', label: 'Hoàn thành' },
          { value: 'closed', label: 'Đã chốt, chưa đạt' },
          { value: 'excluded', label: `Đã rút, đã hủy (${excluded})` },
        ]} />
        {s.overdue > 0 && <span className="bravo-danger">{s.overdue} khóa đang quá hạn</span>}
        {view === 'excluded' && <span className="bravo-sub">Không tính vào số lượt học ở trên.</span>}
      </FilterBar>
      <DataTable size="small" rowKey="enrollmentId" dataSource={list} columns={cols} scroll={{ x: 1290 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }} locale={{ emptyText: view === 'valid' ? 'Chưa có lượt học nào.' : 'Không có lượt học ở nhóm này.' }} />
      </Card>
      <Card title="Chương trình đào tạo được giao">
      <DataTable size="small" rowKey="trainingAssignmentId" dataSource={data.paths} columns={pathCols} pagination={false}
        locale={{ emptyText: 'Chưa được giao chương trình nào.' }} scroll={{ x: 760 }} />
      </Card>
      {canOpen && <EnrollmentDrawer id={viewing} onClose={() => setViewing(undefined)} />}
    </div>
  )
}
