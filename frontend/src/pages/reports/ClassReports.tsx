import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Button, Card, Col, Drawer, Row, Select, Skeleton, Space, Statistic } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { fmtDate, fmtDateTime } from '../../lib/time'
import { useClassReport, useClassReports, type ClassReportFilter } from '../../api/reports'
import type { ClassLearnerRow, ClassReportRow } from '../../api/types'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar from '../../components/FilterBar'
import { DateRange } from '../../components/FilterSelects'
import { LabelTag } from '../../components/StatusTag'
import { RateBar } from '../../components/charts'
import { fmtRate, fmtScore } from '../../lib/format'
import { CLASS_STATUS, ENROLLMENT_STATUS, optionsOf } from '../../lib/labels'
import ExportButtons from './ExportButtons'

/**
 * FR06-04 Báo cáo lớp: QLĐT mọi lớp (tab trong /manage/reports), GV lớp được phân công (tab trong /teach/reports — máy chủ lọc phạm vi).
 * Tỷ lệ tham dự tính trên buổi có yêu cầu điểm danh đã diễn ra (KPI-05).
 */
export default function ClassReports() {
  const [filter, setFilter] = useState<ClassReportFilter>({})
  const active = Object.values(filter).some((v) => v != null)
  return (
    <Card>
      <FilterBar active={active} onClear={() => setFilter({})} extra={<Space><ExportButtons path="/api/reports/classes/export" params={filter} detail="chi tiết học viên" /></Space>}>
        <DateRange label="Lớp diễn ra trong khoảng" from={filter.from} to={filter.to} onChange={(from, to) => setFilter({ ...filter, from, to })} />
        <Select allowClear style={{ width: 180 }} placeholder="Mọi trạng thái" aria-label="Trạng thái" value={filter.status}
          onChange={(v) => setFilter({ ...filter, status: v })} options={optionsOf(CLASS_STATUS)} />
      </FilterBar>
      <ClassReportTable filter={filter} onClear={() => setFilter({})} />
    </Card>
  )
}

/** Bảng lớp theo bộ lọc, bấm tên để xem từng học viên. */
export function ClassReportTable({ filter, onClear }: { filter: ClassReportFilter; onClear: () => void }) {
  const [classId, setClassId] = useState<number>()
  const { data = [], isFetching } = useClassReports(filter)
  const columns: ColumnsType<ClassReportRow> = [
    {
      title: 'Lớp', width: 230, fixed: 'left',
      render: (_, c) => (
        <>
          <Button type="link" className="bravo-inline-link" onClick={() => setClassId(c.classId)}>{c.classCode} – {c.className}</Button>
          <div className="bravo-sub">{c.courseCode} – {c.courseName} · bản {c.versionNo}</div>
        </>
      ),
    },
    { title: 'Thời gian', width: 175, render: (_, c) => <><div className="bravo-nowrap">{fmtDate(c.startDate)} – {fmtDate(c.endDate)}</div><LabelTag map={CLASS_STATUS} code={c.status} /></> },
    { title: 'Giảng viên', width: 120, dataIndex: 'instructors', render: (v: string) => v || <span className="bravo-sub">Chưa phân công</span> },
    {
      title: 'Học viên / sức chứa', width: 100, align: 'right',
      render: (_, c) => <>{c.capacity ? `${c.learners}/${c.capacity}` : c.learners}<div className="bravo-sub">{c.sessionCount} buổi{!c.capacity && ', không giới hạn'}</div></>,
    },
    { title: 'Tham dự', width: 120, render: (_, c) => <RateBar value={c.attendanceRate} width={40} /> },
    {
      title: 'Hoàn thành', width: 130,
      render: (_, c) => <><RateBar value={c.completionRate} width={40} /><div className="bravo-sub">{c.completed} đạt{c.closed > 0 && `, ${c.closed} đã chốt chưa đạt`}</div></>,
    },
    { title: 'Điểm TB', width: 70, dataIndex: 'averageScore', align: 'right', render: fmtScore },
    { title: 'Chờ chấm', width: 80, dataIndex: 'pendingGrading', align: 'right' },
  ]
  return (
    <>
      <DataTable size="small" rowKey="classId" loading={isFetching} dataSource={data} columns={columns} scroll={{ x: 1025 }}
        pagination={{ pageSize: 20, hideOnSinglePage: true, showSizeChanger: false }}
        locale={emptyTable(Object.values(filter).some((v) => v != null), onClear, 'Chưa có lớp nào.', 'Không có lớp phù hợp bộ lọc.')} />
      <ClassReportDrawer classId={classId} onClose={() => setClassId(undefined)} />
    </>
  )
}

function ClassReportDrawer({ classId, onClose }: { classId?: number; onClose: () => void }) {
  const { data, isLoading } = useClassReport(classId)
  const columns: ColumnsType<ClassLearnerRow> = [
    { title: 'Học viên', fixed: 'left', render: (_, l) => <>{l.fullName}<div className="bravo-sub">{[l.employeeCode, l.departmentName].filter(Boolean).join(' · ')}</div></> },
    { title: 'Trạng thái', render: (_, l) => <LabelTag map={ENROLLMENT_STATUS} code={l.status} /> },
    { title: 'Tiến độ', dataIndex: 'progressPercent', align: 'right', render: fmtRate },
    { title: 'Tham dự', align: 'right', render: (_, l) => (l.sessionsRequired ? `${l.sessionsAttended}/${l.sessionsRequired}` : '—') },
    { title: 'Vắng', dataIndex: 'sessionsAbsent', align: 'right' },
    { title: 'Tỷ lệ tham dự', align: 'right', render: (_, l) => fmtRate(l.attendanceRate) },
    { title: 'Điểm TB các bài', dataIndex: 'assessmentAverage', align: 'right', render: fmtScore },
    { title: 'Chờ chấm', dataIndex: 'pendingGrading', align: 'right' },
    { title: 'Điểm tổng kết', dataIndex: 'finalScore', align: 'right', render: fmtScore },
    { title: 'Hoàn thành lúc', dataIndex: 'completedAt', render: (v?: string) => fmtDateTime(v) || '—' },
  ]
  const s = data?.summary
  return (
    <Drawer open={!!classId} onClose={onClose} width="min(1000px, 100vw)" destroyOnHidden
      title={s ? `Báo cáo lớp ${s.classCode} – ${s.courseCode}` : 'Báo cáo lớp'}
      extra={classId && (
        <Space>
          <Link to={`/classes/${classId}`}>Mở trang lớp</Link>
          <ExportButtons path={`/api/reports/classes/${classId}/export`} />
        </Space>
      )}>
      {isLoading || !data || !s ? <Skeleton active /> : (
        <div className="bravo-stack">
          <Row gutter={[16, 16]}>
            <Col xs={12} md={6}><Statistic title="Học viên" value={s.learners} /></Col>
            <Col xs={12} md={6}><Statistic title="Hoàn thành" value={s.completed} /><span className="bravo-sub">{fmtRate(s.completionRate)} học viên</span></Col>
            <Col xs={12} md={6}><Statistic title="Tham dự" value={fmtRate(s.attendanceRate)} /><span className="bravo-sub">{s.attendanceAttended} / {s.attendanceRequired} lượt</span></Col>
            <Col xs={12} md={6}><Statistic title="Bài chờ chấm" value={s.pendingGrading} /></Col>
          </Row>
          <DataTable size="small" rowKey="enrollmentId" dataSource={data.learners} columns={columns} pagination={false} scroll={{ x: 1000 }} />
        </div>
      )}
    </Drawer>
  )
}
