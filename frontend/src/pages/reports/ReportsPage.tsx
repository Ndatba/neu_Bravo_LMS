import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Alert, Card, Col, Drawer, Empty, Row, Space, Statistic, Table, Tabs, Tooltip, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { InfoCircleOutlined } from '@ant-design/icons'
import {
  useCourseResult, useDashboard, useDeploymentReport, useDepartmentReport, usePathReport, useResultReport, type ReportFilter,
} from '../../api/reports'
import type {
  ActivityResultRow, CourseResultLearner, DashboardView, DeploymentRow, DepartmentRow, KpiValue, PathRow, ResultRow,
} from '../../api/types'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { GroupedBarChart, RateBar, fmtRate, fmtScore } from '../../components/charts'
import { PATH_STATUS } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'
import { ExportButton, ReportFilterBar, totalRowClass } from './shared'
import ClassReports from './ClassReports'
import LearnerProfileTab from './LearnerProfileTab'

const MODE: Record<string, string> = { SELF_PACED: 'Self-paced', BLENDED: 'Blended' }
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
    <Card title="Báo cáo đào tạo">
      {showFilter && <ReportFilterBar value={filter} onChange={setFilter} />}
      <Tabs activeKey={tab} onChange={setTab} destroyOnHidden items={[
        { key: 'overview', label: 'Tổng quan', children: <Overview filter={filter} /> },
        { key: 'deployment', label: 'Triển khai', children: <Deployment filter={filter} /> },
        { key: 'results', label: 'Kết quả học tập', children: <Results filter={filter} /> },
        { key: 'departments', label: 'Phòng ban và chương trình', children: <Departments filter={filter} /> },
        { key: 'classes', label: 'Lớp', children: <ClassReports /> },
        { key: 'profile', label: 'Hồ sơ nhân viên', children: <LearnerProfileTab /> },
      ]} />
    </Card>
  )
}

// ───────── Tổng quan ─────────

function Overview({ filter }: { filter: ReportFilter }) {
  const { data, isLoading } = useDashboard(filter)
  if (!data) return <Card loading={isLoading} variant="borderless" />
  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Row gutter={[16, 16]}>
        {data.kpis.map((k) => (
          <Col key={k.code} xs={24} sm={12} xl={8}><KpiCard k={k} /></Col>
        ))}
      </Row>
      <Typography.Text type="secondary">
        {n(data.learners)} người học · {n(data.enrollments)} lượt ghi danh hợp lệ. Một ghi danh dùng chung cho nhiều chương trình chỉ đếm một lần.
      </Typography.Text>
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
                { title: 'Trạng thái', render: (_, s) => <StatusTag code={s.status} /> },
                { title: 'Lượt', dataIndex: 'count', align: 'right', render: n },
                { title: 'Tỷ lệ', align: 'right', width: 180, render: (_, s) => <RateBar value={data.enrollments ? Math.round((s.count * 1000) / data.enrollments) / 10 : null} width={90} /> },
              ]} />
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Card size="small" title="Khóa học nhiều ghi danh nhất">
            <Table size="small" pagination={false} rowKey="courseId" dataSource={data.topCourses} locale={{ emptyText: <Empty description="Chưa có ghi danh" /> }}
              columns={[
                { title: 'Khóa học', render: (_, c) => <><b>{c.courseCode}</b> {c.courseName}</> },
                { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
                { title: 'Hoàn thành', width: 180, render: (_, c) => <RateBar value={c.completionRate} width={80} /> },
              ]} />
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Card size="small" title="Tỷ lệ hoàn thành theo phòng ban">
            <Table size="small" pagination={false} rowKey="departmentId" dataSource={data.departments} locale={{ emptyText: <Empty description="Chưa có ghi danh" /> }}
              columns={[
                { title: 'Phòng ban', dataIndex: 'departmentName' },
                { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
                { title: 'Hoàn thành khóa', width: 180, render: (_, d) => <RateBar value={d.completionRate} width={80} /> },
              ]} />
          </Card>
        </Col>
      </Row>
    </Space>
  )
}

function KpiCard({ k }: { k: KpiValue }) {
  const isCount = k.code === 'KPI-01'
  return (
    <Card size="small">
      <Statistic
        title={<Space size={4}>{k.code} · {k.name}<Tooltip title={k.definition}><InfoCircleOutlined /></Tooltip></Space>}
        value={isCount ? n(k.numerator) : fmtRate(k.rate)}
      />
      {!isCount && (
        <Typography.Text type="secondary" style={{ fontSize: 12 }}>
          {k.denominator === 0 ? 'Chưa có dữ liệu trong kỳ' : `${n(k.numerator)} / ${n(k.denominator)}`}
        </Typography.Text>
      )}
    </Card>
  )
}

function MonthChart({ data }: { data: DashboardView }) {
  const labels = data.months.map((m) => `${String(m.month).padStart(2, '0')}/${String(m.year).slice(2)}`)
  return (
    <GroupedBarChart labels={labels} series={[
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
      render: (_, r) => r.courseId === 0 ? <b>Tổng</b> : (
        <>
          <b>{r.courseCode}</b> {r.courseName}
          <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{MODE[r.deliveryMode]}{r.classCode ? ` · lớp ${r.classCode}` : ''}</Typography.Text></div>
        </>
      ),
    },
    { title: 'Người học', dataIndex: 'learners', align: 'right', render: n },
    { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
    { title: 'Chưa bắt đầu', dataIndex: 'notStarted', align: 'right', render: n },
    { title: 'Đang học', dataIndex: 'inProgress', align: 'right', render: n },
    { title: 'Hoàn thành', dataIndex: 'completed', align: 'right', render: n },
    { title: 'Chưa đạt', dataIndex: 'closed', align: 'right', render: n },
    { title: 'Quá hạn', dataIndex: 'overdue', align: 'right', render: (v: number) => v ? <Typography.Text type="danger">{n(v)}</Typography.Text> : 0 },
    { title: 'Rút/Hủy', dataIndex: 'excluded', align: 'right', render: (v: number) => <Typography.Text type="secondary">{n(v)}</Typography.Text> },
    { title: 'Hoàn thành', width: 170, render: (_, r) => <RateBar value={r.completionRate} width={70} /> },
  ]
  return (
    <>
      <Space style={{ marginBottom: 12 }} wrap>
        <ExportButton path="/api/reports/deployment/export" params={filter} label="Xuất tổng hợp" />
        <ExportButton path="/api/reports/enrollments/export" params={filter} label="Xuất chi tiết ghi danh" />
        <Typography.Text type="secondary">Kỳ lọc theo ngày ghi danh. Rút học/Hủy không tính vào mẫu số; quá hạn = đang học/chưa bắt đầu đã qua hạn.</Typography.Text>
      </Space>
      <Table size="small" rowKey={(r) => `${r.courseId}-${r.classId ?? 0}`} loading={isFetching} dataSource={rows} columns={columns}
        pagination={false} scroll={{ x: 1000 }} rowClassName={(r) => totalRowClass(r.courseId === 0)} />
    </>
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
      render: (_, r) => r.courseId === 0 ? <b>Tổng</b> : (
        <Typography.Link onClick={() => setCourseId(r.courseId)}><b>{r.courseCode}</b> {r.courseName}</Typography.Link>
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
    <>
      <Space style={{ marginBottom: 12 }} wrap>
        <ExportButton path="/api/reports/results/export" params={filter} />
        <Typography.Text type="secondary">Tỷ lệ đạt = Đạt / số lượt đã có kết quả cuối cùng (Đạt hoặc chốt Không đạt). Bấm tên khóa để xem chi tiết.</Typography.Text>
      </Space>
      <Table size="small" rowKey="courseId" loading={isFetching} dataSource={rows} columns={columns} pagination={false} scroll={{ x: 900 }}
        rowClassName={(r) => totalRowClass(r.courseId === 0)} />
      <CourseResultDrawer courseId={courseId} filter={filter} onClose={() => setCourseId(undefined)} />
    </>
  )
}

function CourseResultDrawer({ courseId, filter, onClose }: { courseId?: number; filter: ReportFilter; onClose: () => void }) {
  const { data, isLoading } = useCourseResult(courseId, filter)
  const actCols: ColumnsType<ActivityResultRow> = [
    { title: 'Hoạt động', render: (_, a) => <>{a.title} <Typography.Text type="secondary">(bản {a.versionNo}{a.isRequired ? ', bắt buộc' : ''})</Typography.Text></> },
    { title: 'Loại', dataIndex: 'activityType', render: (t: string) => (t === 'QUIZ' ? 'Quiz' : 'Bài tập') },
    { title: 'Đã làm', align: 'right', render: (_, a) => `${a.attempted}/${a.learners}` },
    { title: 'Có điểm', dataIndex: 'scored', align: 'right' },
    { title: 'Điểm TB', dataIndex: 'averageScore', align: 'right', render: fmtScore },
    { title: 'Tỷ lệ đạt', align: 'right', render: (_, a) => fmtRate(a.passRate) },
    { title: 'Nộp muộn', dataIndex: 'late', align: 'right' },
  ]
  const learnerCols: ColumnsType<CourseResultLearner> = [
    { title: 'Học viên', render: (_, l) => <>{l.fullName} <Typography.Text type="secondary">{l.employeeCode}</Typography.Text></> },
    { title: 'Phòng ban', dataIndex: 'departmentName' },
    { title: 'Bản/lớp', render: (_, l) => `bản ${l.versionNo}${l.classCode ? ` · ${l.classCode}` : ''}` },
    { title: 'Trạng thái', render: (_, l) => <><StatusTag code={l.status} />{l.isOverdue && <Typography.Text type="danger"> quá hạn</Typography.Text>}</> },
    { title: 'Tiến độ', dataIndex: 'progressPercent', align: 'right', render: (v: number) => `${v}%` },
    { title: 'Điểm', dataIndex: 'finalScore', align: 'right', render: fmtScore },
    { title: 'Hoàn thành lúc', dataIndex: 'completedAt', render: fmtDateTime },
  ]
  return (
    <Drawer open={!!courseId} onClose={onClose} width="min(960px, 100vw)" destroyOnHidden
      title={data ? `Kết quả khóa ${data.courseCode} – ${data.courseName}` : 'Kết quả khóa học'}
      extra={courseId && <ExportButton path={`/api/reports/results/courses/${courseId}/export`} params={filter} />}>
      {isLoading || !data ? <Card loading variant="borderless" /> : (
        <Space direction="vertical" size={16} style={{ width: '100%' }}>
          <Row gutter={16}>
            <Col span={6}><Statistic title="Ghi danh" value={data.summary.total} /></Col>
            <Col span={6}><Statistic title="Tỷ lệ hoàn thành" value={fmtRate(data.summary.completionRate)} /></Col>
            <Col span={6}><Statistic title="Tỷ lệ đạt" value={fmtRate(data.summary.passRate)} /></Col>
            <Col span={6}><Statistic title="Điểm TB" value={fmtScore(data.summary.averageScore)} /></Col>
          </Row>
          <Typography.Title level={5}>Quiz và bài tập</Typography.Title>
          <Table size="small" rowKey="activityId" dataSource={data.activities} columns={actCols} pagination={false}
            locale={{ emptyText: 'Khóa không có quiz/bài tập' }} />
          <Typography.Title level={5}>Học viên</Typography.Title>
          <Table size="small" rowKey="enrollmentId" dataSource={data.learners} columns={learnerCols} pagination={{ pageSize: 20 }} scroll={{ x: 800 }} />
        </Space>
      )}
    </Drawer>
  )
}

// ───────── Phòng ban và chương trình (FR06-03) ─────────

function Departments({ filter }: { filter: ReportFilter }) {
  const navigate = useNavigate()
  const { data, isFetching } = useDepartmentReport(filter)
  const { data: paths, isFetching: loadingPaths } = usePathReport(filter)
  const rows = data ? [...data.rows, data.totals] : []
  const deptCols: ColumnsType<DepartmentRow> = [
    { title: 'Phòng ban', render: (_, d) => d.departmentId === 0 ? <b>Tổng</b> : d.departmentName },
    { title: 'Người học', dataIndex: 'learners', align: 'right', render: n },
    { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
    { title: 'Hoàn thành khóa', dataIndex: 'completed', align: 'right', render: n },
    { title: 'Quá hạn', dataIndex: 'overdue', align: 'right', render: n },
    { title: 'Tỷ lệ HT khóa', width: 160, render: (_, d) => <RateBar value={d.completionRate} width={60} /> },
    { title: 'Giao chương trình', dataIndex: 'pathAssigned', align: 'right', render: n },
    { title: 'HT chương trình', dataIndex: 'pathCompleted', align: 'right', render: n },
    { title: 'CT quá hạn', dataIndex: 'pathOverdue', align: 'right', render: n },
    { title: 'Tỷ lệ HT chương trình', width: 170, render: (_, d) => <RateBar value={d.pathCompletionRate} width={60} /> },
  ]
  const pathRows = paths ? [...paths.rows, paths.totals] : []
  const pathCols: ColumnsType<PathRow> = [
    {
      title: 'Chương trình',
      render: (_, p) => p.learningPathId === 0 ? <b>Tổng</b> : (
        <Typography.Link onClick={() => navigate(`/paths/${p.learningPathId}`)}><b>{p.code}</b> {p.name}</Typography.Link>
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
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Alert type="info" showIcon message="Hoàn thành khóa tính theo lượt ghi danh (kỳ theo ngày ghi danh); hoàn thành chương trình tính theo lượt giao (kỳ theo ngày giao) — khóa đạt từ ghi danh khác vẫn được công nhận (BR-16)." />
      <Space><ExportButton path="/api/reports/departments/export" params={filter} label="Xuất theo phòng ban" /></Space>
      <Table size="small" rowKey="departmentId" loading={isFetching} dataSource={rows} columns={deptCols} pagination={false}
        scroll={{ x: 1100 }} rowClassName={(r) => totalRowClass(r.departmentId === 0)} />
      <Space><Typography.Title level={5} style={{ margin: 0 }}>Chương trình đào tạo</Typography.Title>
        <ExportButton path="/api/reports/paths/export" params={filter} label="Xuất theo chương trình" /></Space>
      <Table size="small" rowKey="learningPathId" loading={loadingPaths} dataSource={pathRows} columns={pathCols} pagination={false}
        scroll={{ x: 900 }} rowClassName={(r) => totalRowClass(r.learningPathId === 0)} />
    </Space>
  )
}
