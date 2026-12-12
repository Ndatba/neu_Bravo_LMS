import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Alert, Button, Card, DatePicker, Tabs } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { useSelfPacedReport, type ReportFilter } from '../../api/reports'
import type { SelfPacedRow } from '../../api/types'
import FilterBar from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { AimOutlined, CheckCircleOutlined, ClockCircleOutlined, EditOutlined, ReadOutlined, UserAddOutlined } from '@ant-design/icons'
import StatRow from '../../components/StatRow'
import { RateBar } from '../../components/charts'
import { fmtRate, fmtScore } from '../../lib/format'
import dayjs from '../../lib/time'
import ClassReports from './ClassReports'
import CourseResultDrawer from './CourseResultDrawer'
import { totalRowClass } from './shared'

/** GV-08 Báo cáo của giảng viên: lớp được phân công và khóa Self-paced phụ trách nội dung (máy chủ lọc phạm vi). */
export default function TeachReportsPage() {
  const [params, setParams] = useSearchParams()
  return (
    <>
      <PageHeader title="Báo cáo" />
      <Tabs className="bravo-route-tabs" aria-label="Loại báo cáo" destroyOnHidden
        activeKey={params.get('tab') === 'self-paced' ? 'self-paced' : 'classes'}
        onChange={(k) => setParams(k === 'classes' ? {} : { tab: k }, { replace: true })}
        items={[
          { key: 'classes', label: 'Lớp', children: <ClassReports /> },
          { key: 'self-paced', label: 'Khóa tự học', children: <SelfPacedReports /> },
        ]} />
    </>
  )
}

function SelfPacedReports() {
  const [filter, setFilter] = useState<Pick<ReportFilter, 'from' | 'to'>>({})
  const [courseId, setCourseId] = useState<number>()
  const { data, isFetching, error, refetch } = useSelfPacedReport(filter)
  const t = data?.totals
  const columns: ColumnsType<SelfPacedRow> = [
    {
      title: 'Khóa đào tạo',
      render: (_, r) => (r.courseId === 0 ? 'Tổng'
        : <>
          <Button type="link" className="bravo-inline-link" onClick={() => setCourseId(r.courseId)}>{r.courseCode} – {r.courseName}</Button>
          <div className="bravo-sub"><Link to={`/courses/${r.courseId}?tab=learners`} aria-label={`Học viên khóa ${r.courseCode}`}>Xem học viên</Link></div>
        </>),
    },
    { title: 'Ghi danh', width: 90, dataIndex: 'total', align: 'right' },
    { title: 'Chưa bắt đầu', width: 110, dataIndex: 'notStarted', align: 'right' },
    { title: 'Đang học', width: 90, dataIndex: 'inProgress', align: 'right' },
    { title: 'Hoàn thành', width: 100, dataIndex: 'completed', align: 'right' },
    { title: 'Quá hạn', width: 80, dataIndex: 'overdue', align: 'right', render: (v: number) => (v ? <span className="bravo-danger">{v}</span> : 0) },
    { title: 'Đạt / không đạt', width: 120, align: 'right', render: (_, r) => `${r.passed} / ${r.failed}` },
    { title: 'Điểm TB', width: 80, dataIndex: 'averageScore', align: 'right', render: fmtScore },
    { title: 'Chờ chấm', width: 90, dataIndex: 'pendingGrading', align: 'right' },
    { title: 'Tỷ lệ hoàn thành', width: 135, render: (_, r) => <RateBar value={r.completionRate} width={50} /> },
  ]
  if (error) return <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />
  return (
    <div className="bravo-stack">
      <StatRow stats={[
        { label: 'Lượt ghi danh', icon: <UserAddOutlined />, tone: 'blue', value: t?.total, note: 'Không tính rút học, hủy' },
        { label: 'Đang học', icon: <ReadOutlined />, tone: 'blue', value: t?.inProgress, note: t && `${t.notStarted} chưa bắt đầu` },
        { label: 'Hoàn thành', icon: <CheckCircleOutlined />, tone: 'teal', value: t?.completed, note: t && `${fmtRate(t.completionRate)} lượt ghi danh` },
        { label: 'Quá hạn', icon: <ClockCircleOutlined />, tone: 'neutral', value: t?.overdue, alarm: true },
        { label: 'Đã có kết quả', icon: <AimOutlined />, tone: 'teal', value: t && t.passed + t.failed, note: t && `${t.passed} đạt, ${t.failed} không đạt` },
        { label: 'Bài chờ chấm', icon: <EditOutlined />, tone: 'amber', value: t?.pendingGrading, to: '/teach/grading' },
      ]} />
      <Card>
        <FilterBar active={!!filter.from} onClear={() => setFilter({})}>
          <DatePicker.RangePicker format="DD/MM/YYYY" placeholder={['Ghi danh từ', 'đến ngày']}
            value={filter.from && filter.to ? [dayjs(filter.from), dayjs(filter.to)] : null}
            onChange={(r) => setFilter({ from: r?.[0]?.format('YYYY-MM-DD'), to: r?.[1]?.format('YYYY-MM-DD') })} />
        </FilterBar>
        <DataTable size="small" rowKey="courseId" loading={isFetching} columns={columns} pagination={false} scroll={{ x: 1030 }}
          dataSource={data?.rows.length ? [...data.rows, data.totals] : []} rowClassName={(r) => totalRowClass(r.courseId === 0)}
          locale={{ emptyText: 'Bạn chưa được phân công khóa tự học nào.' }} />
      </Card>
      <CourseResultDrawer courseId={courseId} filter={filter} canExport={false} onClose={() => setCourseId(undefined)} />
    </div>
  )
}
