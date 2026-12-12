import { useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { Button, Card, Col, Drawer, Row, Skeleton, Statistic, Table, Tabs, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import {
  useCourseResult, useDashboard, useDeploymentReport, useDepartmentReport, usePathReport, useResultReport, type ReportFilter,
} from '../../api/reports'
import type {
  ActivityResultRow, CourseResultLearner, DashboardView, DeploymentRow, DepartmentRow, PathRow, ResultRow,
} from '../../api/types'
import { KpiRow } from '../../components/KpiCard'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { GroupedBarChart, RateBar } from '../../components/charts'
import { fmtRate, fmtScore } from '../../lib/format'
import { ENROLLMENT_STATUS, PATH_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'
import { ExportButton, ReportFilterBar, totalRowClass } from './shared'
import ClassReports from './ClassReports'
import LearnerProfileTab from './LearnerProfileTab'

const n = (v?: number | null) => (v ?? 0).toLocaleString('vi-VN')

/**
 * F06 Báo cáo cho QLĐT (/manage/reports): Tổng quan (KPI-01 → KPI-06), Triển khai (FR06-01), Kết quả (FR06-02),
 * Phòng ban và chương trình (FR06-03), Lớp (FR06-04), Hồ sơ nhân viên (FR06-05). Mỗi bảng có nút xuất Excel theo bộ lọc (FR06-06).
 */
export default function ReportsPage() {
  const [filter, setFilter] = useState<ReportFilter>({})
  const [tab, setTab] = useState('overview')
  const showFilter = !['classes', 'profile'].includes(tab)
  return (
    <>
      <PageHeader title="Báo cáo đào tạo" />
      {showFilter && <ReportFilterBar value={filter} onChange={setFilter} />}
      <Tabs activeKey={tab} onChange={setTab} destroyOnHidden items={[
        { key: 'overview', label: 'Tổng quan', children: <Overview filter={filter} /> },
        { key: 'deployment', label: 'Triển khai', children: <Deployment filter={filter} /> },
        { key: 'results', label: 'Kết quả học tập', children: <Results filter={filter} /> },
        { key: 'departments', label: 'Phòng ban và chương trình', children: <Departments filter={filter} /> },
        { key: 'classes', label: 'Lớp', children: <ClassReports /> },
        { key: 'profile', label: 'Hồ sơ nhân viên', children: <LearnerProfileTab /> },
      ]} />
    </>
  )
}

/** Hàng trên bảng: cách đếm bằng chữ phụ bên trái, nút xuất bên phải. */
function TableHead({ note, title, children }: { note?: ReactNode; title?: string; children: ReactNode }) {
  return (
    <div className="bravo-report-head">
      <div>
        {title && <Typography.Title level={2} className="bravo-card-title">{title}</Typography.Title>}
        {note && <span className="bravo-sub">{note}</span>}
      </div>
      <div className="bravo-page-header-actions">{children}</div>
    </div>
  )
}

const periodText = (f: ReportFilter) => (f.from && f.to ? `Kỳ ${fmtDate(f.from)} – ${fmtDate(f.to)}` : 'Toàn bộ thời gian')

// ───────── Tổng quan ─────────

function Overview({ filter }: { filter: ReportFilter }) {
  const { data, error, refetch } = useDashboard(filter)
  if (!data) return <KpiRow error={error} onRetry={() => refetch()} />
  return (
    <div className="bravo-stack">
      <div className="bravo-sub">
        {periodText(filter)} · {n(data.learners)} người học · {n(data.enrollments)} lượt ghi danh hợp lệ. Một ghi danh dùng chung cho nhiều chương trình chỉ đếm một lần.
      </div>
      <KpiRow kpis={data.kpis} onRetry={() => refetch()} />
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={14}>
          <Card size="small" title="Ghi danh và hoàn thành theo tháng">
            <MonthChart data={data} />
          </Card>
        </Col>
        <Col xs={24} xl={10}>
          <Card size="small" title="Trạng thái ghi danh">
            <Table size="small" pagination={false} rowKey="status" dataSource={data.statuses}
              columns={[
                { title: 'Trạng thái', render: (_, s) => <LabelTag map={ENROLLMENT_STATUS} code={s.status} /> },
                { title: 'Lượt', dataIndex: 'count', align: 'right', render: n },
                { title: 'Tỷ lệ', width: 180, render: (_, s) => <RateBar value={data.enrollments ? Math.round((s.count * 1000) / data.enrollments) / 10 : null} width={90} /> },
              ]} />
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Card size="small" title="Khóa học nhiều ghi danh nhất">
            <Table size="small" pagination={false} rowKey="courseId" dataSource={data.topCourses} locale={{ emptyText: 'Chưa có dữ liệu trong kỳ' }}
              columns={[
                { title: 'Khóa học', render: (_, c) => <>{c.courseCode} – {c.courseName}</> },
                { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
                { title: 'Hoàn thành', width: 180, render: (_, c) => <RateBar value={c.completionRate} width={80} /> },
              ]} />
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Card size="small" title="Tỷ lệ hoàn thành theo phòng ban">
            <Table size="small" pagination={false} rowKey="departmentId" dataSource={data.departments} locale={{ emptyText: 'Chưa có dữ liệu trong kỳ' }}
              columns={[
                { title: 'Phòng ban', dataIndex: 'departmentName' },
                { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
                { title: 'Hoàn thành khóa', width: 180, render: (_, d) => <RateBar value={d.completionRate} width={80} /> },
              ]} />
          </Card>
        </Col>
      </Row>
    </div>
  )
}

function MonthChart({ data }: { data: DashboardView }) {
  const labels = data.months.map((m) => `${String(m.month).padStart(2, '0')}/${String(m.year).slice(2)}`)
  return (
    <GroupedBarChart labels={labels} unit="lượt" series={[
      { name: 'Ghi danh mới', values: data.months.map((m) => m.enrolled) },
      { name: 'Hoàn thành', values: data.months.map((m) => m.completed) },
    ]} />
  )
}

// ───────── Triển khai (FR06-01) ─────────

function Deployment({ filter }: { filter: ReportFilter }) {
  const { data, isFetching } = useDeploymentReport(filter)
  const rows = data ? [...data.rows, data.totals] : []
  const columns: ColumnsType<DeploymentRow> = [
    {
      title: 'Khóa học / lớp',
      render: (_, r) => r.courseId === 0 ? 'Tổng' : (
        <>
          {r.courseCode} – {r.courseName}
          <div className="bravo-sub">{deliveryMode(r.deliveryMode)}{r.classCode ? ` · Lớp ${r.classCode}` : ''}</div>
        </>
      ),
    },
    { title: 'Người học', dataIndex: 'learners', align: 'right', render: n },
    { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
    { title: 'Chưa bắt đầu', dataIndex: 'notStarted', align: 'right', render: n },
    { title: 'Đang học', dataIndex: 'inProgress', align: 'right', render: n },
    { title: 'Hoàn thành', dataIndex: 'completed', align: 'right', render: n },
    { title: 'Không đạt', dataIndex: 'closed', align: 'right', render: n },
    { title: 'Quá hạn', dataIndex: 'overdue', align: 'right', render: (v: number) => v ? <Typography.Text type="danger">{n(v)}</Typography.Text> : 0 },
    { title: 'Rút/Hủy', dataIndex: 'excluded', align: 'right', render: (v: number) => <Typography.Text type="secondary">{n(v)}</Typography.Text> },
    { title: 'Tỷ lệ hoàn thành', width: 170, render: (_, r) => <RateBar value={r.completionRate} width={70} /> },
  ]
  return (
    <Card>
      <TableHead note={`${periodText(filter)}, theo ngày ghi danh. Rút học và hủy không tính vào mẫu số; quá hạn là lượt chưa hoàn thành đã qua hạn.`}>
        <ExportButton path="/api/reports/deployment/export" params={filter} label="Xuất tổng hợp" />
        <ExportButton path="/api/reports/enrollments/export" params={filter} label="Xuất chi tiết ghi danh" />
      </TableHead>
      <Table size="small" rowKey={(r) => `${r.courseId}-${r.classId ?? 0}`} loading={isFetching} dataSource={rows} columns={columns}
        pagination={false} scroll={{ x: 1000 }} rowClassName={(r) => totalRowClass(r.courseId === 0)} />
    </Card>
  )
}

// ───────── Kết quả (FR06-02) ─────────

function Results({ filter }: { filter: ReportFilter }) {
  const { data, isFetching } = useResultReport(filter)
  const [courseId, setCourseId] = useState<number>()
  const rows = data ? [...data.rows, data.totals] : []
  const columns: ColumnsType<ResultRow> = [
    {
      title: 'Khóa học',
      render: (_, r) => r.courseId === 0 ? 'Tổng' : (
        <Button type="link" className="bravo-inline-link" onClick={() => setCourseId(r.courseId)}>{r.courseCode} – {r.courseName}</Button>
      ),
    },
    { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
    { title: 'Hoàn thành', dataIndex: 'completed', align: 'right', render: n },
    { title: 'Có kết quả', dataIndex: 'evaluated', align: 'right', render: n },
    { title: 'Đạt', dataIndex: 'passed', align: 'right', render: n },
    { title: 'Không đạt', dataIndex: 'failed', align: 'right', render: n },
    { title: 'Điểm TB', dataIndex: 'averageScore', align: 'right', render: fmtScore },
    { title: 'Tỷ lệ hoàn thành', width: 160, render: (_, r) => <RateBar value={r.completionRate} width={60} /> },
    { title: 'Tỷ lệ đạt', width: 160, render: (_, r) => <RateBar value={r.passRate} width={60} /> },
  ]
  return (
    <Card>
      <TableHead note={`${periodText(filter)}. Tỷ lệ đạt là số lượt đạt trên số lượt đã có kết quả cuối cùng. Bấm tên khóa để xem chi tiết.`}>
        <ExportButton path="/api/reports/results/export" params={filter} />
      </TableHead>
      <Table size="small" rowKey="courseId" loading={isFetching} dataSource={rows} columns={columns} pagination={false} scroll={{ x: 900 }}
        rowClassName={(r) => totalRowClass(r.courseId === 0)} />
      <CourseResultDrawer courseId={courseId} filter={filter} onClose={() => setCourseId(undefined)} />
    </Card>
  )
}

function CourseResultDrawer({ courseId, filter, onClose }: { courseId?: number; filter: ReportFilter; onClose: () => void }) {
  const { data, isLoading } = useCourseResult(courseId, filter)
  const actCols: ColumnsType<ActivityResultRow> = [
    { title: 'Hoạt động', render: (_, a) => <>{a.title}<div className="bravo-sub">Phiên bản {a.versionNo}{a.isRequired ? ' · bắt buộc' : ' · tự chọn'}</div></> },
    { title: 'Loại', dataIndex: 'activityType', render: (t: string) => (t === 'QUIZ' ? 'Bài kiểm tra' : 'Bài tập') },
    { title: 'Đã làm', align: 'right', render: (_, a) => `${a.attempted}/${a.learners}` },
    { title: 'Có điểm', dataIndex: 'scored', align: 'right' },
    { title: 'Điểm TB', dataIndex: 'averageScore', align: 'right', render: fmtScore },
    { title: 'Tỷ lệ đạt', align: 'right', render: (_, a) => fmtRate(a.passRate) },
    { title: 'Nộp muộn', dataIndex: 'late', align: 'right' },
  ]
  const learnerCols: ColumnsType<CourseResultLearner> = [
    { title: 'Học viên', render: (_, l) => <>{l.fullName}<div className="bravo-sub">{l.employeeCode}</div></> },
    { title: 'Phòng ban', dataIndex: 'departmentName' },
    { title: 'Phiên bản, lớp', render: (_, l) => `${l.versionNo}${l.classCode ? ` · ${l.classCode}` : ''}` },
    { title: 'Trạng thái', render: (_, l) => <><LabelTag map={ENROLLMENT_STATUS} code={l.status} />{l.isOverdue && <div className="bravo-sub bravo-danger">Quá hạn</div>}</> },
    { title: 'Tiến độ', dataIndex: 'progressPercent', align: 'right', render: fmtRate },
    { title: 'Điểm', dataIndex: 'finalScore', align: 'right', render: fmtScore },
    { title: 'Hoàn thành lúc', dataIndex: 'completedAt', render: (v?: string) => fmtDateTime(v) || '—' },
  ]
  return (
    <Drawer open={!!courseId} onClose={onClose} width="min(960px, 100vw)" destroyOnHidden
      title={data ? `Kết quả khóa ${data.courseCode} – ${data.courseName}` : 'Kết quả khóa học'}
      extra={courseId && <ExportButton path={`/api/reports/results/courses/${courseId}/export`} params={filter} />}>
      {isLoading || !data ? <Skeleton active /> : (
        <div className="bravo-stack">
          <Row gutter={[16, 16]}>
            <Col xs={12} md={6}><Statistic title="Ghi danh" value={data.summary.total} /></Col>
            <Col xs={12} md={6}><Statistic title="Tỷ lệ hoàn thành" value={fmtRate(data.summary.completionRate)} /></Col>
            <Col xs={12} md={6}><Statistic title="Tỷ lệ đạt" value={fmtRate(data.summary.passRate)} /></Col>
            <Col xs={12} md={6}><Statistic title="Điểm TB" value={fmtScore(data.summary.averageScore)} /></Col>
          </Row>
          <Typography.Title level={2} className="bravo-card-title">Bài kiểm tra và bài tập</Typography.Title>
          <Table size="small" rowKey="activityId" dataSource={data.activities} columns={actCols} pagination={false}
            locale={{ emptyText: 'Khóa không có bài kiểm tra hay bài tập.' }} />
          <Typography.Title level={2} className="bravo-card-title">Học viên</Typography.Title>
          <Table size="small" rowKey="enrollmentId" dataSource={data.learners} columns={learnerCols} pagination={{ pageSize: 20, hideOnSinglePage: true }} scroll={{ x: 800 }} />
        </div>
      )}
    </Drawer>
  )
}

// ───────── Phòng ban và chương trình (FR06-03) ─────────

function Departments({ filter }: { filter: ReportFilter }) {
  const { data, isFetching } = useDepartmentReport(filter)
  const { data: paths, isFetching: loadingPaths } = usePathReport(filter)
  const rows = data ? [...data.rows, data.totals] : []
  const deptCols: ColumnsType<DepartmentRow> = [
    { title: 'Phòng ban', width: 170, render: (_, d) => d.departmentId === 0 ? 'Tổng' : d.departmentName },
    { title: 'Người học', dataIndex: 'learners', align: 'right', render: n },
    { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
    { title: 'Hoàn thành khóa', dataIndex: 'completed', align: 'right', render: n },
    { title: 'Quá hạn', dataIndex: 'overdue', align: 'right', render: n },
    { title: 'Tỷ lệ hoàn thành khóa', width: 160, render: (_, d) => <RateBar value={d.completionRate} width={60} /> },
    { title: 'Giao chương trình', dataIndex: 'pathAssigned', align: 'right', render: n },
    { title: 'Hoàn thành chương trình', dataIndex: 'pathCompleted', align: 'right', render: n },
    { title: 'Chương trình quá hạn', dataIndex: 'pathOverdue', align: 'right', render: n },
    { title: 'Tỷ lệ hoàn thành chương trình', width: 170, render: (_, d) => <RateBar value={d.pathCompletionRate} width={60} /> },
  ]
  const pathRows = paths ? [...paths.rows, paths.totals] : []
  const pathCols: ColumnsType<PathRow> = [
    {
      title: 'Chương trình',
      render: (_, p) => p.learningPathId === 0 ? 'Tổng' : (
        <Link to={`/paths/${p.learningPathId}`}>{p.code} – {p.name}</Link>
      ),
    },
    { title: 'Trạng thái', render: (_, p) => <LabelTag map={PATH_STATUS} code={p.status || null} /> },
    { title: 'Khóa bắt buộc', dataIndex: 'requiredCourses', align: 'right', render: (v: number, p) => (p.learningPathId ? v : '') },
    { title: 'Lượt giao', dataIndex: 'assigned', align: 'right', render: n },
    { title: 'Hoàn thành', dataIndex: 'completed', align: 'right', render: n },
    { title: 'Đang thực hiện', dataIndex: 'inProgress', align: 'right', render: n },
    { title: 'Quá hạn', dataIndex: 'overdue', align: 'right', render: n },
    { title: 'Tỷ lệ hoàn thành', width: 170, render: (_, p) => <RateBar value={p.completionRate} width={70} /> },
  ]
  return (
    <div className="bravo-stack">
      <Card>
      <TableHead title="Theo phòng ban" note={`${periodText(filter)}. Hoàn thành khóa tính theo lượt ghi danh, kỳ theo ngày ghi danh; chương trình tính theo lượt giao, kỳ theo ngày giao.`}>
        <ExportButton path="/api/reports/departments/export" params={filter} />
      </TableHead>
      <Table size="small" rowKey="departmentId" loading={isFetching} dataSource={rows} columns={deptCols} pagination={false}
        scroll={{ x: 1280 }} rowClassName={(r) => totalRowClass(r.departmentId === 0)} />
      </Card>
      <Card>
      <TableHead title="Theo chương trình đào tạo" note="Khóa đã đạt từ một ghi danh khác vẫn được công nhận.">
        <ExportButton path="/api/reports/paths/export" params={filter} />
      </TableHead>
      <Table size="small" rowKey="learningPathId" loading={loadingPaths} dataSource={pathRows} columns={pathCols} pagination={false}
        scroll={{ x: 900 }} rowClassName={(r) => totalRowClass(r.learningPathId === 0)} />
      </Card>
    </div>
  )
}
