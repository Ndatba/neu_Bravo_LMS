import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Card, Col, DatePicker, Drawer, Row, Select, Space, Statistic, Table, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import dayjs, { fmtDate, fmtDateTime } from '../../lib/time'
import { useClassReport, useClassReports, type ClassReportFilter } from '../../api/reports'
import type { ClassLearnerRow, ClassReportRow } from '../../api/types'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { RateBar, fmtRate, fmtScore } from '../../components/charts'
import { CLASS_STATUS } from '../../lib/labels'
import { ExportButton } from './shared'

/**
 * FR06-04 Báo cáo lớp: QLĐT mọi lớp (tab trong /manage/reports), GV lớp được phân công (/teach/reports — máy chủ lọc phạm vi).
 * Tỷ lệ tham dự tính trên buổi có yêu cầu điểm danh đã diễn ra (KPI-05).
 */
export default function ClassReports({ title }: { title?: string }) {
  const [filter, setFilter] = useState<ClassReportFilter>({})
  const [classId, setClassId] = useState<number>()
  const { data = [], isFetching } = useClassReports(filter)
  const columns: ColumnsType<ClassReportRow> = [
    {
      title: 'Lớp',
      render: (_, c) => (
        <>
          <Typography.Link strong onClick={() => setClassId(c.classId)}>{c.classCode}</Typography.Link> – {c.className}
          <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{c.courseCode} {c.courseName}</Typography.Text></div>
        </>
      ),
    },
    { title: 'Trạng thái', width: 130, render: (_, c) => <LabelTag map={CLASS_STATUS} code={c.status} /> },
    { title: 'Thời gian', width: 190, render: (_, c) => `${fmtDate(c.startDate)} – ${fmtDate(c.endDate)}` },
    { title: 'Học viên', align: 'right', render: (_, c) => (c.capacity ? `${c.learners}/${c.capacity}` : c.learners) },
    { title: 'Hoàn thành', dataIndex: 'completed', align: 'right' },
    { title: 'Chưa đạt', dataIndex: 'closed', align: 'right' },
    { title: 'Tham dự', width: 170, render: (_, c) => <RateBar value={c.attendanceRate} width={60} /> },
    { title: 'Điểm TB', dataIndex: 'averageScore', align: 'right', render: fmtScore },
    { title: 'Chờ chấm', dataIndex: 'pendingGrading', align: 'right', render: (v: number) => (v ? <Typography.Text type="warning">{v}</Typography.Text> : 0) },
    { title: 'Hoàn thành', width: 170, render: (_, c) => <RateBar value={c.completionRate} width={60} /> },
  ]
  const body = (
    <>
      <Space wrap style={{ marginBottom: 12 }}>
        <DatePicker.RangePicker format="DD/MM/YYYY" placeholder={['Lớp diễn ra từ', 'đến']}
          value={filter.from && filter.to ? [dayjs(filter.from), dayjs(filter.to)] : null}
          onChange={(r) => setFilter({ ...filter, from: r?.[0]?.format('YYYY-MM-DD'), to: r?.[1]?.format('YYYY-MM-DD') })} />
        <Select allowClear style={{ width: 180 }} placeholder="Mọi trạng thái" value={filter.status}
          onChange={(v) => setFilter({ ...filter, status: v })}
          options={Object.entries(CLASS_STATUS).map(([value, [label]]) => ({ value, label }))} />
        <ExportButton path="/api/reports/classes/export" params={filter} />
      </Space>
      <Table size="small" rowKey="classId" loading={isFetching} dataSource={data} columns={columns} scroll={{ x: 1150 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true }} locale={{ emptyText: 'Không có lớp nào' }} />
      <ClassReportDrawer classId={classId} onClose={() => setClassId(undefined)} />
    </>
  )
  return title ? <Card title={title}>{body}</Card> : body
}

function ClassReportDrawer({ classId, onClose }: { classId?: number; onClose: () => void }) {
  const navigate = useNavigate()
  const { data, isLoading } = useClassReport(classId)
  const columns: ColumnsType<ClassLearnerRow> = [
    { title: 'Học viên', fixed: 'left', render: (_, l) => <>{l.fullName}<div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{l.employeeCode} · {l.departmentName}</Typography.Text></div></> },
    { title: 'Trạng thái', render: (_, l) => <StatusTag code={l.status} /> },
    { title: 'Tiến độ', dataIndex: 'progressPercent', align: 'right', render: (v: number) => `${v}%` },
    { title: 'Tham dự', align: 'right', render: (_, l) => (l.sessionsRequired ? `${l.sessionsAttended}/${l.sessionsRequired}` : '—') },
    { title: 'Vắng', dataIndex: 'sessionsAbsent', align: 'right' },
    { title: 'Tỷ lệ tham dự', align: 'right', render: (_, l) => fmtRate(l.attendanceRate) },
    { title: 'Điểm TB quiz/bài tập', dataIndex: 'assessmentAverage', align: 'right', render: fmtScore },
    { title: 'Chờ chấm', dataIndex: 'pendingGrading', align: 'right' },
    { title: 'Điểm tổng kết', dataIndex: 'finalScore', align: 'right', render: fmtScore },
    { title: 'Hoàn thành lúc', dataIndex: 'completedAt', render: fmtDateTime },
  ]
  const s = data?.summary
  return (
    <Drawer open={!!classId} onClose={onClose} width="min(1000px, 100vw)" destroyOnHidden
      title={s ? `Báo cáo lớp ${s.classCode} – ${s.courseCode}` : 'Báo cáo lớp'}
      extra={classId && (
        <Space>
          <Typography.Link onClick={() => navigate(`/classes/${classId}`)}>Mở trang lớp</Typography.Link>
          <ExportButton path={`/api/reports/classes/${classId}/export`} />
        </Space>
      )}>
      {isLoading || !data || !s ? <Card loading variant="borderless" /> : (
        <Space direction="vertical" size={16} style={{ width: '100%' }}>
          <Row gutter={16}>
            <Col xs={12} md={6}><Statistic title="Học viên" value={s.learners} /></Col>
            <Col xs={12} md={6}><Statistic title="Hoàn thành" value={`${s.completed} (${fmtRate(s.completionRate)})`} /></Col>
            <Col xs={12} md={6}><Statistic title="Tham dự" value={fmtRate(s.attendanceRate)}
              suffix={<Typography.Text type="secondary" style={{ fontSize: 12 }}>{s.attendanceAttended}/{s.attendanceRequired}</Typography.Text>} /></Col>
            <Col xs={12} md={6}><Statistic title="Bài chờ chấm" value={s.pendingGrading} /></Col>
          </Row>
          <Table size="small" rowKey="enrollmentId" dataSource={data.learners} columns={columns} pagination={false} scroll={{ x: 1000 }} />
        </Space>
      )}
    </Drawer>
  )
}
