import { useNavigate, Link } from 'react-router-dom'
import { Button, Card, Segmented, Select, Spin, Typography } from 'antd'
import EmptyState from '../../components/EmptyState'
import { useMyCourses, type MyCoursesFilter } from '../../api/learning'
import type { MyCourseItem } from '../../api/types'
import CourseCover from '../../components/CourseCover'
import DueDate from '../../components/DueDate'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import ProgressCell from '../../components/ProgressCell'
import { LabelTag } from '../../components/StatusTag'
import { DELIVERY_OPTIONS, ENROLLMENT_STATUS } from '../../lib/labels'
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

/** FR04-01, FR04-07: khóa đào tạo của tôi theo trạng thái, hình thức, nguồn (được giao / tự đăng ký), có tiến độ. */
export default function MyCoursesPage() {
  const { filter: f, patch, clear, active } = useListFilter<MyCoursesFilter & { page?: number; pageSize?: number }>({ status: 'ACTIVE', page: 1 })
  const { data, isFetching } = useMyCourses({ status: f.status, mode: f.mode, source: f.source, q: f.q })
  const navigate = useNavigate()
  const empty = active ? 'Không có khóa đào tạo phù hợp bộ lọc.' : 'Bạn không có khóa nào đang học.'

  return (
    <>
      <PageHeader title="Khóa đào tạo của tôi" />
      <FilterBar active={active} onClear={clear}>
        <Segmented options={TABS} value={f.status ?? ''} aria-label="Trạng thái" onChange={(v) => patch({ status: v || undefined })} />
        <SearchBox label="Tìm khóa đào tạo" placeholder="Mã hoặc tên khóa" width={220} value={f.q} onSearch={(q) => patch({ q })} />
        <Select allowClear placeholder="Hình thức" aria-label="Hình thức" style={{ width: 140 }} options={DELIVERY_OPTIONS} value={f.mode} onChange={(mode) => patch({ mode })} />
        <Select allowClear placeholder="Nguồn" aria-label="Nguồn" style={{ width: 140 }} value={f.source} onChange={(source) => patch({ source })}
          options={[{ value: 'ASSIGNED', label: 'Được giao' }, { value: 'SELF', label: 'Tự đăng ký' }]} />
      </FilterBar>
      <Spin spinning={isFetching}>
        {data?.length === 0 && (
          <Card><EmptyState kind="course" description={empty}>{!active && <Button onClick={() => navigate('/explore')}>Khám phá khóa đào tạo</Button>}</EmptyState></Card>
        )}
        <ul className="bravo-card-grid">
          {data?.map((e) => (
            <li key={e.enrollmentId}>
              <Card className="bravo-course-card" size="small" cover={<CourseCover courseId={e.courseId} categoryId={e.categoryId} categoryName={e.categoryName} deliveryMode={e.deliveryMode} />}>
                <Typography.Title level={2} className="bravo-card-title">
                  {canOpen(e) ? <Link to={`/learn/${e.enrollmentId}`}>{e.courseName}</Link> : e.courseName}
                </Typography.Title>
                <div className="bravo-sub">{e.courseCode} · {e.classCode && `Lớp ${e.classCode} · `}<span>{e.sourceLabel}</span></div>
                <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} />
                <div className="bravo-list-line">
                  {e.completedAt ? <span>Hoàn thành {fmtDateTime(e.completedAt).slice(0, 10)}</span> : <span>{e.dueDate && 'Hạn '}<DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" /></span>}
                  {e.status !== 'IN_PROGRESS' && e.status !== 'COMPLETED' && <LabelTag map={ENROLLMENT_STATUS} code={e.status} />}
                </div>
                {e.lockReason && <div className="bravo-sub">{e.lockReason}</div>}
                {canOpen(e) && <Button block disabled={!!e.lockReason} aria-label={`${actionOf(e)} ${e.courseCode}`} onClick={() => navigate(`/learn/${e.enrollmentId}`)}>{actionOf(e)}</Button>}
              </Card>
            </li>
          ))}
        </ul>
      </Spin>
    </>
  )
}
