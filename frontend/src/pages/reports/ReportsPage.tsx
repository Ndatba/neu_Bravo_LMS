import { useState, type ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Button, Card, Col, Row, Select, Table, Tabs, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { qs } from '../../api/http'
import {
  useBatchReport, useDashboard, useDeploymentReport, useDepartmentReport, usePathReport, useResultReport, type ReportFilter,
} from '../../api/reports'
import type {
  BatchReportRow, DashboardView, DeploymentRow, DepartmentRow, PathRow, ResultRow,
} from '../../api/types'
import FilterBar from '../../components/FilterBar'
import { CourseSelect, InstructorSelect, PathSelect } from '../../components/FilterSelects'
import { KpiRow } from '../../components/KpiCard'
import { DepartmentSelect } from '../../components/OrgSelects'
import PageHeader from '../../components/PageHeader'
import PeriodSelect from '../../components/PeriodSelect'
import { LabelTag } from '../../components/StatusTag'
import { CHART, GroupedBarChart, RateBar } from '../../components/charts'
import { fmtScore } from '../../lib/format'
import { BATCH_STATE, CLASS_STATUS, CONTENT_TYPES, DELIVERY_OPTIONS, PATH_STATUS, deliveryMode, optionsOf } from '../../lib/labels'
import { useListFilter } from '../../lib/listFilter'
import { fmtDate, fmtDateTime } from '../../lib/time'
import { MaybeOff, StatusBreakdown, periodText, totalRowClass } from './shared'
import { ClassReportTable } from './ClassReports'
import CourseResultDrawer from './CourseResultDrawer'
import ExportButtons from './ExportButtons'

const n = (v?: number | null) => (v ?? 0).toLocaleString('vi-VN')

type Filter = ReportFilter & { page?: number; instructorId?: number; status?: string }
type TabKey = 'overview' | 'deployment' | 'results' | 'departments' | 'paths' | 'classes'

const COMMON: (keyof Filter)[] = ['from', 'to', 'departmentId', 'courseId', 'deliveryMode']

/** Mỗi tab: API xuất, phần chi tiết, các bộ lọc áp dụng được; `off` nêu lý do của bộ lọc chung không áp dụng. */
const TABS: Record<TabKey, { label: string; path: string; detail: string; keys: (keyof Filter)[]; off?: Partial<Record<'departmentId' | 'courseId' | 'deliveryMode', string>> }> = {
  overview: { label: 'Tổng quan', path: 'dashboard', detail: 'chi tiết từng ghi danh', keys: COMMON },
  deployment: { label: 'Triển khai', path: 'deployment', detail: 'chi tiết từng ghi danh', keys: COMMON },
  results: { label: 'Kết quả học tập', path: 'results', detail: 'chi tiết từng ghi danh', keys: COMMON },
  departments: { label: 'Phòng ban', path: 'departments', detail: 'chi tiết từng ghi danh', keys: COMMON },
  paths: {
    label: 'Chương trình đào tạo', path: 'paths', detail: 'chi tiết từng lượt giao', keys: ['from', 'to', 'departmentId', 'learningPathId'],
    off: {
      courseId: 'Tiến độ chương trình tính trên mọi khóa bắt buộc nên không lọc theo một khóa.',
      deliveryMode: 'Một chương trình có thể gồm cả khóa tự học và khóa đào tạo kết hợp nên không lọc theo hình thức.',
    },
  },
  classes: {
    label: 'Lớp', path: 'classes', detail: 'chi tiết học viên', keys: ['from', 'to', 'courseId', 'instructorId', 'status'],
    off: {
      departmentId: 'Báo cáo lớp tính trên toàn bộ học viên của lớp, không tách theo phòng ban.',
      deliveryMode: 'Lớp chỉ có ở hình thức học kết hợp.',
    },
  },
}

const pick = (f: Filter, keys: (keyof Filter)[]): Filter => Object.fromEntries(keys.map((k) => [k, f[k]]))

/**
 * F06 Báo cáo cho QLĐT (/manage/reports): Tổng quan (KPI-01 → KPI-06), Triển khai (FR06-01), Kết quả (FR06-02),
 * Phòng ban và Chương trình (FR06-03), Lớp (FR06-04). Hồ sơ nhân viên là trang riêng (/manage/profiles).
 * Bộ lọc và tab nằm trên URL; nút xuất luôn theo tab và bộ lọc đang xem (FR06-06).
 */
export default function ReportsPage() {
  const { filter: f, patch, clear, active } = useListFilter<Filter>({})
  const [params, setParams] = useSearchParams()
  const raw = params.get('tab') as TabKey
  const tab: TabKey = TABS[raw] ? raw : 'overview'
  const def = TABS[tab]
  const filter = pick(f, def.keys)
  const off = def.off ?? {}
  const setTab = (key: string) => setParams((p) => {
    const next = new URLSearchParams(p)
    if (key === 'overview') next.delete('tab')
    else next.set('tab', key)
    return next
  }, { replace: true })
  return (
    <>
      <PageHeader title="Báo cáo thống kê" sub="Trạng thái học, kết quả và quá hạn lấy tại thời điểm xem, không phải số chốt cuối kỳ."
        actions={<ExportButtons path={`/api/reports/${def.path}/export`} params={filter} detail={def.detail} />} />
      <Tabs activeKey={tab} onChange={setTab} items={Object.entries(TABS).map(([key, t]) => ({ key, label: t.label }))} />
      <FilterBar active={active} onClear={clear}>
        <PeriodSelect from={f.from} to={f.to} onChange={(from, to) => patch({ from, to })} />
        <MaybeOff reason={off.departmentId}>
          <DepartmentSelect aria-label="Phòng ban" placeholder="Phòng ban" allowClear style={{ width: 190 }} disabled={!!off.departmentId}
            value={off.departmentId ? undefined : f.departmentId} onChange={(v) => patch({ departmentId: v })} />
        </MaybeOff>
        <MaybeOff reason={off.courseId}>
          <CourseSelect value={off.courseId ? undefined : f.courseId} onChange={(v) => patch({ courseId: v })} disabled={!!off.courseId} />
        </MaybeOff>
        <MaybeOff reason={off.deliveryMode}>
          <Select aria-label="Hình thức học" placeholder="Hình thức học" allowClear style={{ width: 170 }} disabled={!!off.deliveryMode}
            options={DELIVERY_OPTIONS} value={off.deliveryMode ? undefined : f.deliveryMode} onChange={(v) => patch({ deliveryMode: v })} />
        </MaybeOff>
        {tab === 'paths' && <PathSelect value={f.learningPathId} onChange={(v) => patch({ learningPathId: v })} />}
        {tab === 'classes' && <>
          <InstructorSelect value={f.instructorId} onChange={(v) => patch({ instructorId: v })} />
          <Select allowClear style={{ width: 160 }} placeholder="Trạng thái lớp" aria-label="Trạng thái lớp" value={f.status}
            onChange={(v) => patch({ status: v })} options={optionsOf(CLASS_STATUS)} />
        </>}
      </FilterBar>
      {tab === 'overview' && <Overview filter={filter} />}
      {tab === 'deployment' && <Deployment filter={filter} />}
      {tab === 'results' && <Results filter={filter} />}
      {tab === 'departments' && <Departments filter={filter} />}
      {tab === 'paths' && <Paths filter={filter} />}
      {tab === 'classes' && (
        <Card>
          <TableHead note={`${periodText(filter)}: lớp có thời gian diễn ra giao với kỳ. Tham dự chỉ tính các buổi có điểm danh đã diễn ra.`} />
          <ClassReportTable filter={filter} onClear={clear} />
        </Card>
      )}
    </>
  )
}

/** Dòng trên bảng: cách đếm bằng chữ phụ. */
function TableHead({ note, title }: { note?: ReactNode; title?: string }) {
  return (
    <div className="bravo-report-head">
      <div>
        {title && <Typography.Title level={2} className="bravo-card-title">{title}</Typography.Title>}
        {note && <span className="bravo-sub">{note}</span>}
      </div>
    </div>
  )
}

/** Danh sách ghi danh ứng với một dòng báo cáo: cùng kỳ, cùng phạm vi, chỉ lượt hợp lệ. */
const enrollmentsOf = (f: Filter, extra: object) => `/manage/enrollments${qs({
  status: 'VALID', enrolledFrom: f.from, enrolledTo: f.to, departmentId: f.departmentId, courseId: f.courseId, deliveryMode: f.deliveryMode, ...extra,
})}`

// ───────── Tổng quan ─────────

function Overview({ filter }: { filter: Filter }) {
  const { data, error, refetch, dataUpdatedAt } = useDashboard(filter)
  if (!data) return <KpiRow error={error} onRetry={() => refetch()} />
  return (
    <div className="bravo-stack">
      <div className="bravo-sub">
        {periodText(filter)} · {n(data.learners)} người học · {n(data.enrollments)} lượt ghi danh hợp lệ · dữ liệu lúc {fmtDateTime(new Date(dataUpdatedAt).toISOString())}.
        Một ghi danh dùng chung cho nhiều chương trình chỉ đếm một lần.
        {(filter.courseId || filter.deliveryMode) && ' Tỷ lệ hoàn thành chương trình không lọc theo khóa đào tạo và hình thức.'}
      </div>
      <KpiRow kpis={data.kpis} onRetry={() => refetch()} />
      <Row gutter={[16, 16]}>
        <Col xs={24} xl={14}>
          <Card size="small" title="Ghi danh và hoàn thành theo tháng">
            <MonthChart data={data} filter={filter} />
          </Card>
        </Col>
        <Col xs={24} xl={10}>
          <Card size="small" title="Trạng thái học">
            <StatusBreakdown data={data} />
            <Table size="small" style={{ marginTop: 16 }} pagination={false} rowKey="deliveryMode" dataSource={data.modes} locale={{ emptyText: 'Chưa có dữ liệu trong kỳ' }}
              columns={[
                { title: 'Hình thức', render: (_, m) => deliveryMode(m.deliveryMode) },
                { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
                { title: 'Hoàn thành', width: 160, render: (_, m) => <RateBar value={m.completionRate} width={60} /> },
              ]} />
          </Card>
        </Col>
        <Col xs={24} xl={12}>
          <Card size="small" title="Khóa đào tạo nhiều ghi danh nhất">
            <Table size="small" pagination={false} rowKey="courseId" dataSource={data.topCourses} locale={{ emptyText: 'Chưa có dữ liệu trong kỳ' }}
              columns={[
                { title: 'Khóa đào tạo', render: (_, c) => <Link to={enrollmentsOf(filter, { courseId: c.courseId })}>{c.courseCode} – {c.courseName}</Link> },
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
                { title: 'Hoàn thành', width: 180, render: (_, d) => <RateBar value={d.completionRate} width={80} /> },
              ]} />
          </Card>
        </Col>
      </Row>
    </div>
  )
}

function MonthChart({ data, filter }: { data: DashboardView; filter: Filter }) {
  const labels = data.months.map((m) => `${String(m.month).padStart(2, '0')}/${String(m.year).slice(2)}`)
  const first = data.months[0]
  // Máy chủ trả tối đa 12 tháng: kỳ dài hơn thì nói rõ biểu đồ chỉ có phần cuối kỳ
  const cut = !!filter.from && !!first && filter.from.slice(0, 7) < `${first.year}-${String(first.month).padStart(2, '0')}`
  const range = !filter.from ? `${data.months.length} tháng ${filter.to ? 'cuối kỳ' : 'gần nhất'}` : cut ? `${data.months.length} tháng cuối kỳ` : periodText(filter)
  return (
    <>
      <GroupedBarChart labels={labels} unit="lượt" series={[
        { name: 'Ghi danh mới', color: CHART.enrolled, values: data.months.map((m) => m.enrolled) },
        { name: 'Hoàn thành', color: CHART.done, values: data.months.map((m) => m.completed) },
      ]} />
      <div className="bravo-sub" style={{ marginTop: 8 }}>
        {range}, theo ngày phát sinh từng sự kiện: ghi danh theo ngày ghi danh, hoàn thành theo ngày hoàn thành.
      </div>
    </>
  )
}

// ───────── Triển khai (FR06-01) ─────────

function Deployment({ filter }: { filter: Filter }) {
  const { data, isFetching } = useDeploymentReport(filter)
  const batches = useBatchReport(filter)
  const rows = data ? [...data.rows, data.totals] : []
  const batchCols: ColumnsType<BatchReportRow> = [
    {
      title: 'Nội dung',
      render: (_, b) => <>{b.enrollments ? <Link to={`/manage/enrollments?batchId=${b.batchId}`}>{b.contentCode} – {b.contentName}</Link> : `${b.contentCode} – ${b.contentName}`}
        <div className="bravo-sub">{CONTENT_TYPES[b.contentType] ?? b.contentType}</div></>,
    },
    { title: 'Loại', width: 100, render: (_, b) => (b.mode === 'OPEN' ? 'Mở đăng ký' : 'Giao học') },
    { title: 'Đối tượng', width: 150, render: (_, b) => b.targetLabel ?? '—' },
    { title: 'Ngày tạo', width: 95, render: (_, b) => fmtDateTime(b.createdAt).slice(0, 10) },
    { title: 'Hạn', width: 115, render: (_, b) => b.mode === 'OPEN' ? (b.openUntil ? `Đăng ký đến ${fmtDateTime(b.openUntil).slice(0, 10)}` : 'Không giới hạn') : b.dueDate ? fmtDate(b.dueDate) : 'Không hạn' },
    { title: 'Nhân viên được giao', width: 95, align: 'right', render: (_, b) => b.people ?? '—' },
    { title: 'Lượt ghi danh tạo ra', width: 95, align: 'right', dataIndex: 'enrollments', render: n },
    { title: 'Hoàn thành', width: 130, render: (_, b) => <RateBar value={b.completionRate} width={50} /> },
    { title: 'Trạng thái', width: 125, render: (_, b) => <LabelTag map={BATCH_STATE} code={b.state} /> },
  ]
  const columns: ColumnsType<DeploymentRow> = [
    {
      title: 'Khóa đào tạo / lớp',
      render: (_, r) => r.courseId === 0 ? 'Tổng' : (
        <>
          <Link to={enrollmentsOf(filter, { courseId: r.courseId, classId: r.classId })}>{r.courseCode} – {r.courseName}</Link>
          <div className="bravo-sub">{deliveryMode(r.deliveryMode)}{r.classCode ? ` · Lớp ${r.classCode}` : ''}</div>
        </>
      ),
    },
    { title: 'Người học', dataIndex: 'learners', align: 'right', render: n },
    { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
    { title: 'Chưa bắt đầu', dataIndex: 'notStarted', align: 'right', render: n },
    { title: 'Đang học', dataIndex: 'inProgress', align: 'right', render: n },
    { title: 'Hoàn thành', dataIndex: 'completed', align: 'right', render: n },
    { title: 'Đã chốt, chưa đạt', dataIndex: 'closed', align: 'right', render: n },
    { title: 'Quá hạn', dataIndex: 'overdue', align: 'right', render: (v: number) => v ? <Typography.Text type="danger">{n(v)}</Typography.Text> : 0 },
    { title: 'Rút/Hủy', dataIndex: 'excluded', align: 'right', render: (v: number) => <Typography.Text type="secondary">{n(v)}</Typography.Text> },
    { title: 'Tỷ lệ hoàn thành', width: 170, render: (_, r) => <RateBar value={r.completionRate} width={70} /> },
  ]
  return (
    <div className="bravo-stack">
    <Card>
      <TableHead title="Theo đợt giao học và mở đăng ký" note={`${periodText(filter)}, theo ngày tạo đợt. Nhân viên đã có ghi danh từ trước thì dùng chung, nên số lượt tạo ra có thể ít hơn số người được giao.`} />
      <Table size="small" rowKey="batchId" loading={batches.isFetching} dataSource={batches.data} columns={batchCols} scroll={{ x: 1100 }}
        pagination={{ pageSize: 10, hideOnSinglePage: true, showSizeChanger: false }} locale={{ emptyText: 'Không có đợt nào trong phạm vi đã chọn.' }} />
    </Card>
    <Card>
      <TableHead title="Theo khóa đào tạo và lớp" note={`${periodText(filter)}, theo ngày ghi danh. Rút học và hủy không tính vào mẫu số; quá hạn là lượt chưa hoàn thành đã qua hạn.`} />
      <Table size="small" rowKey={(r) => `${r.courseId}-${r.classId ?? 0}`} loading={isFetching} dataSource={rows} columns={columns}
        pagination={false} scroll={{ x: 1100 }} rowClassName={(r) => totalRowClass(r.courseId === 0)} />
    </Card>
    </div>
  )
}

// ───────── Kết quả (FR06-02) ─────────

function Results({ filter }: { filter: Filter }) {
  const { data, isFetching } = useResultReport(filter)
  const [courseId, setCourseId] = useState<number>()
  const rows = data ? [...data.rows, data.totals] : []
  const columns: ColumnsType<ResultRow> = [
    {
      title: 'Khóa đào tạo',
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
      <TableHead note={`${periodText(filter)}. Tỷ lệ đạt là số lượt đạt trên số lượt đã có kết quả cuối cùng. Bấm tên khóa để xem chi tiết.`} />
      <Table size="small" rowKey="courseId" loading={isFetching} dataSource={rows} columns={columns} pagination={false} scroll={{ x: 900 }}
        rowClassName={(r) => totalRowClass(r.courseId === 0)} />
      <CourseResultDrawer courseId={courseId} filter={filter} onClose={() => setCourseId(undefined)} />
    </Card>
  )
}

// ───────── Phòng ban và chương trình (FR06-03) ─────────

function Departments({ filter }: { filter: Filter }) {
  const { data, isFetching } = useDepartmentReport(filter)
  const rows = data ? [...data.rows, data.totals] : []
  const deptCols: ColumnsType<DepartmentRow> = [
    { title: 'Phòng ban', width: 170, render: (_, d) => d.departmentId === 0 ? 'Tổng'
      : <Link title="Xem ghi danh, gồm cả phòng ban con" to={enrollmentsOf(filter, { departmentId: d.departmentId })}>{d.departmentName}</Link> },
    { title: 'Người học', dataIndex: 'learners', align: 'right', render: n },
    {
      title: 'Khóa đào tạo',
      children: [
        { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: n },
        { title: 'Hoàn thành', dataIndex: 'completed', align: 'right', render: n },
        { title: 'Quá hạn', dataIndex: 'overdue', align: 'right', render: n },
        { title: 'Tỷ lệ hoàn thành', width: 150, render: (_, d) => <RateBar value={d.completionRate} width={60} /> },
      ],
    },
    {
      title: 'Chương trình đào tạo',
      children: [
        { title: 'Lượt giao', dataIndex: 'pathAssigned', align: 'right', render: n },
        { title: 'Hoàn thành', dataIndex: 'pathCompleted', align: 'right', render: n },
        { title: 'Quá hạn', dataIndex: 'pathOverdue', align: 'right', render: n },
        { title: 'Tỷ lệ hoàn thành', width: 150, render: (_, d) => <RateBar value={d.pathCompletionRate} width={60} /> },
      ],
    },
  ]
  return (
    <Card>
      <TableHead note={`${periodText(filter)}. Hoàn thành khóa tính theo lượt ghi danh, kỳ theo ngày ghi danh; chương trình tính theo lượt giao, kỳ theo ngày giao. Phòng ban lấy theo hồ sơ hiện tại của nhân viên.${filter.courseId || filter.deliveryMode ? ' Các cột chương trình không lọc theo khóa đào tạo và hình thức.' : ''}`} />
      <Table size="small" bordered rowKey="departmentId" loading={isFetching} dataSource={rows} columns={deptCols} pagination={false}
        scroll={{ x: 1060 }} rowClassName={(r) => totalRowClass(r.departmentId === 0)} />
    </Card>
  )
}

function Paths({ filter }: { filter: Filter }) {
  const { data: paths, isFetching: loadingPaths } = usePathReport(filter)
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
    <Card>
      <TableHead note={`${periodText(filter)}, theo ngày giao. Khóa đã đạt từ một ghi danh khác vẫn được công nhận.`} />
      <Table size="small" rowKey="learningPathId" loading={loadingPaths} dataSource={pathRows} columns={pathCols} pagination={false}
        scroll={{ x: 900 }} rowClassName={(r) => totalRowClass(r.learningPathId === 0)} />
    </Card>
  )
}
