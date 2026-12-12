import { Link } from 'react-router-dom'
import { Card, Col, Empty, Pagination, Row, Select, Space, Spin, Switch, Typography } from 'antd'
import { useCatalog, type CatalogFilter } from '../../api/learning'
import type { CatalogItem } from '../../api/types'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import StatusTag from '../../components/StatusTag'
import { CategorySelect } from '../courses/CategoriesPage'
import { DELIVERY_OPTIONS, deliveryMode } from '../../lib/labels'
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
  deliveryMode(c.deliveryMode), c.estimatedHours != null && `${c.estimatedHours.toLocaleString('vi-VN')} giờ`, `${c.activityCount} hoạt động`,
  c.defaultCompletionDays != null && `học trong ${c.defaultCompletionDays} ngày`,
].filter(Boolean).join(' · ')

/** FR03-06: khám phá khóa học đang công bố; lọc theo danh mục, hình thức, chỉ khóa đang mở cho tôi. */
export default function ExplorePage() {
  const { filter, patch, clear, active, setPage } = useListFilter<CatalogFilter>({ page: 1, pageSize: 12, openOnly: false })
  const { data, isFetching } = useCatalog(filter)

  return (
    <>
      <PageHeader title="Khám phá khóa học" />
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm khóa học" placeholder="Tìm theo mã, tên, mô tả" value={filter.q} onSearch={(q) => patch({ q })} />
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
          <Card><Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={active ? 'Không có khóa học phù hợp bộ lọc.' : 'Chưa có khóa học nào được công bố.'} /></Card>
        )}
        <Row gutter={[16, 16]}>
          {data?.items.map((c) => (
            <Col key={c.courseId} xs={24} sm={12} xl={8}>
              <Card className="bravo-row-link bravo-course-card" size="small">
                <div className="bravo-list-line">
                  <span className="bravo-sub">{c.code} · {c.categoryName}</span>
                  <RegisterStateTag c={c} />
                </div>
                <Typography.Title level={2} className="bravo-card-title">
                  <Link className="bravo-stretch" to={`/explore/${c.courseId}`}>{c.name}</Link>
                </Typography.Title>
                <div className="bravo-clamp-2">{c.description || 'Chưa có mô tả.'}</div>
                <div className="bravo-sub">
                  {infoOf(c)}{c.openForMe && c.openUntil && ` · đăng ký đến ${fmtDateTime(c.openUntil).slice(0, 10)}`}
                </div>
              </Card>
            </Col>
          ))}
        </Row>
      </Spin>
      {data && data.total > data.pageSize && (
        <Pagination align="end" style={{ marginTop: 16 }} current={data.page} pageSize={data.pageSize} total={data.total} showSizeChanger={false}
          showTotal={(t) => `${t} khóa học`} onChange={setPage} />
      )}
    </>
  )
}
