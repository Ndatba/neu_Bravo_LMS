import { useNavigate, Link } from 'react-router-dom'
import { Button, Card, Grid, Segmented, Select, Spin, Table } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { useMyCourses, type MyCoursesFilter } from '../../api/learning'
import type { MyCourseItem } from '../../api/types'
import DueDate from '../../components/DueDate'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import ProgressCell from '../../components/ProgressCell'
import { LabelTag } from '../../components/StatusTag'
import { DELIVERY_OPTIONS, ENROLLMENT_STATUS, deliveryMode } from '../../lib/labels'
import { useListFilter } from '../../lib/listFilter'
import { fmtDateTime } from '../../lib/time'

const TABS = [
  { value: 'ACTIVE', label: 'Đang học' },
  { value: 'DONE', label: 'Đã kết thúc' },
  { value: 'ENDED', label: 'Đã rút/hủy' },
  { value: '', label: 'Tất cả' },
]
const canOpen = (e: MyCourseItem) => e.status !== 'WITHDRAWN' && e.status !== 'CANCELLED'
const actionOf = (e: MyCourseItem) => (e.status === 'NOT_STARTED' ? 'Bắt đầu học' : e.status === 'IN_PROGRESS' ? 'Học tiếp' : 'Xem lại')
const contextOf = (e: MyCourseItem) => deliveryMode(e.deliveryMode) + (e.classCode ? ` · Lớp ${e.classCode}` : '')

/** Hạn khi đang học, ngày hoàn thành khi đã xong. */
function TimeCell({ e }: { e: MyCourseItem }) {
  if (e.completedAt) return <span className="bravo-nowrap">Hoàn thành {fmtDateTime(e.completedAt).slice(0, 10)}</span>
  return <DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" />
}

/** FR04-01, FR04-07: khóa học của tôi theo trạng thái, hình thức, nguồn (được giao / tự đăng ký), có tiến độ. */
export default function MyCoursesPage() {
  const { filter: f, patch, clear, active } = useListFilter<MyCoursesFilter & { page?: number; pageSize?: number }>({ status: 'ACTIVE', page: 1 })
  const { data, isFetching } = useMyCourses({ status: f.status, mode: f.mode, source: f.source, q: f.q })
  const wide = Grid.useBreakpoint().md !== false
  const navigate = useNavigate()
  const empty = active ? 'Không có khóa học phù hợp bộ lọc.' : 'Bạn không có khóa nào đang học. Xem Khám phá khóa học để đăng ký.'

  const button = (e: MyCourseItem) => canOpen(e) && (
    <Button size={wide ? 'small' : 'middle'} aria-label={`${actionOf(e)} ${e.courseCode}`} onClick={() => navigate(`/learn/${e.enrollmentId}`)}>{actionOf(e)}</Button>
  )
  const name = (e: MyCourseItem) => canOpen(e)
    ? <Link to={`/learn/${e.enrollmentId}`}>{e.courseCode} – {e.courseName}</Link> : <>{e.courseCode} – {e.courseName}</>

  const columns: ColumnsType<MyCourseItem> = [
    { title: 'Khóa học', render: (_, e) => <>{name(e)}<div className="bravo-sub">{contextOf(e)}</div></> },
    { title: 'Nguồn', width: 160, render: (_, e) => e.sourceLabel },
    { title: 'Hạn', width: 180, render: (_, e) => <TimeCell e={e} /> },
    { title: 'Tiến độ', width: 160, render: (_, e) => <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} /> },
    { title: 'Học gần nhất', width: 150, responsive: ['xxl'], render: (_, e) => fmtDateTime(e.lastAccessAt) || '—' },
    { title: 'Trạng thái', width: 130, render: (_, e) => <LabelTag map={ENROLLMENT_STATUS} code={e.status} /> },
    { title: 'Thao tác', width: 120, align: 'right', render: (_, e) => button(e) },
  ]

  return (
    <>
      <PageHeader title="Khóa học của tôi" />
      <Card>
        <FilterBar active={active} onClear={clear}>
          <Segmented options={TABS} value={f.status ?? ''} aria-label="Trạng thái" onChange={(v) => patch({ status: v || undefined })} />
          <SearchBox label="Tìm khóa học" placeholder="Mã hoặc tên khóa" width={220} value={f.q} onSearch={(q) => patch({ q })} />
          <Select allowClear placeholder="Hình thức" aria-label="Hình thức" style={{ width: 140 }} options={DELIVERY_OPTIONS} value={f.mode} onChange={(mode) => patch({ mode })} />
          <Select allowClear placeholder="Nguồn" aria-label="Nguồn" style={{ width: 140 }} value={f.source} onChange={(source) => patch({ source })}
            options={[{ value: 'ASSIGNED', label: 'Được giao' }, { value: 'SELF', label: 'Tự đăng ký' }]} />
        </FilterBar>
        {wide ? (
          <Table rowKey="enrollmentId" size="middle" loading={isFetching} columns={columns} dataSource={data} locale={{ emptyText: empty }}
            scroll={{ x: 900 }} pagination={{ pageSize: 20, hideOnSinglePage: true }} />
        ) : (
          <Spin spinning={isFetching}>
            {data?.length === 0 && <div className="bravo-sub">{empty}</div>}
            <ul className="bravo-plain-list">
              {data?.map((e) => (
                <li key={e.enrollmentId}>
                  <div>{name(e)}</div>
                  <div className="bravo-sub">{contextOf(e)} · {e.sourceLabel}</div>
                  <div className="bravo-list-line"><TimeCell e={e} /><LabelTag map={ENROLLMENT_STATUS} code={e.status} /></div>
                  <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} />
                  {button(e)}
                </li>
              ))}
            </ul>
          </Spin>
        )}
      </Card>
    </>
  )
}
