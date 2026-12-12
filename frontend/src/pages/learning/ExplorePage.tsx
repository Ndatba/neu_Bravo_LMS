import { Link } from 'react-router-dom'
import { Card, Pagination, Select, Space, Spin, Switch, Typography } from 'antd'
import EmptyState from '../../components/EmptyState'
import { useCatalog, type CatalogFilter } from '../../api/learning'
import type { CatalogItem } from '../../api/types'
import CourseCover from '../../components/CourseCover'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import StatusTag from '../../components/StatusTag'
import { CategorySelect } from '../courses/CategoriesPage'
import { DELIVERY_OPTIONS } from '../../lib/labels'
import { useListFilter } from '../../lib/listFilter'
import { fmtDateTime } from '../../lib/time'

/** Một nhãn tình trạng của khóa đối với tôi: đang học, đã hoàn thành, mở đăng ký hay chưa mở. */
export function RegisterStateTag({ c }: { c: CatalogItem }) {
  if (c.mine.activeEnrollmentId) return <StatusTag tone="processing">Đang học</StatusTag>
  if (c.mine.passedAt) return <StatusTag tone="success">Đã hoàn thành</StatusTag>
  if (c.openForMe) return <StatusTag tone="success">Mở đăng ký</StatusTag>
  if (c.openClassCount > 0) return <StatusTag tone="success">{c.openClassCount} lớp mở đăng ký</StatusTag>
  return <StatusTag>Chưa mở đăng ký</StatusTag>
}

const infoOf = (c: CatalogItem) => [
  c.code, `${c.activityCount} hoạt động`,
  c.defaultCompletionDays != null && `học trong ${c.defaultCompletionDays} ngày`,
].filter(Boolean).join(' · ')

/** FR03-06: khám phá khóa đào tạo đang công bố; lọc theo danh mục, hình thức, chỉ khóa đang mở cho tôi. */
export default function ExplorePage() {
  const { filter, patch, clear, active, setPage } = useListFilter<CatalogFilter>({ page: 1, pageSize: 12, openOnly: false })
  const { data, isFetching } = useCatalog(filter)

  return (
    <>
      <PageHeader title="Khám phá khóa đào tạo" />
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm khóa đào tạo" placeholder="Tìm theo mã, tên, mô tả" value={filter.q} onSearch={(q) => patch({ q })} />
        <CategorySelect style={{ width: 220 }} placeholder="Danh mục" value={filter.categoryId} onChange={(categoryId) => patch({ categoryId })} />
        <Select allowClear placeholder="Hình thức" aria-label="Hình thức" style={{ width: 150 }} options={DELIVERY_OPTIONS} value={filter.mode}
          onChange={(mode) => patch({ mode })} />
        <Space size={8}>
          <Switch id="open-only" checked={filter.openOnly} onChange={(openOnly) => patch({ openOnly })} />
          <label htmlFor="open-only">Chỉ khóa đang mở đăng ký cho tôi</label>
        </Space>
      </FilterBar>

      <Spin spinning={isFetching}>
        {data && data.items.length === 0 && (
          <Card><EmptyState kind={active ? 'search' : 'course'} description={active ? 'Không có khóa đào tạo phù hợp bộ lọc.' : 'Chưa có khóa đào tạo nào được công bố.'} /></Card>
        )}
        <ul className="bravo-card-grid">
          {data?.items.map((c) => (
            <li key={c.courseId}>
              <Card className="bravo-row-link bravo-course-card" size="small" cover={<CourseCover courseId={c.courseId} categoryId={c.categoryId} categoryName={c.categoryName} deliveryMode={c.deliveryMode} hours={c.estimatedHours} />}>
                <Typography.Title level={2} className="bravo-card-title">
                  <Link className="bravo-stretch" to={`/explore/${c.courseId}`}>{c.name}</Link>
                </Typography.Title>
                {c.description && <div className="bravo-clamp-2">{c.description}</div>}
                <div className="bravo-sub">
                  {infoOf(c)}{c.openForMe && c.openUntil && ` · đăng ký đến ${fmtDateTime(c.openUntil).slice(0, 10)}`}
                </div>
                <div><RegisterStateTag c={c} /></div>
              </Card>
            </li>
          ))}
        </ul>
      </Spin>
      {data && data.total > data.pageSize && (
        <Pagination align="end" style={{ marginTop: 16 }} current={data.page} pageSize={data.pageSize} total={data.total} showSizeChanger={false}
          showTotal={(t) => `${t} khóa đào tạo`} onChange={setPage} />
      )}
    </>
  )
}
