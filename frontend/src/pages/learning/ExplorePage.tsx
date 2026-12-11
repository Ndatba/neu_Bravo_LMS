import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Card, Col, Empty, Input, Pagination, Row, Select, Space, Spin, Switch, Tag, Typography } from 'antd'
import { ClockCircleOutlined, TeamOutlined } from '@ant-design/icons'
import { useCatalog, type CatalogFilter } from '../../api/learning'
import type { CatalogItem } from '../../api/types'
import StatusTag from '../../components/StatusTag'
import { CategorySelect } from '../courses/CategoriesPage'
import { DELIVERY_OPTIONS } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'

/** Nhãn tình trạng đăng ký của khóa đối với tôi. */
export function RegisterStateTag({ c }: { c: CatalogItem }) {
  if (c.mine.activeEnrollmentId) return <Tag color="processing">Đang học{c.mine.activeClassCode ? ` · ${c.mine.activeClassCode}` : ''}</Tag>
  if (c.openForMe) return <Tag color="success">Mở đăng ký</Tag>
  if (c.openClassCount > 0) return <Tag color="success">{c.openClassCount} lớp mở đăng ký</Tag>
  return <Tag>Chưa mở đăng ký cho bạn</Tag>
}

/** FR03-06: khám phá khóa học đang công bố; lọc theo danh mục, hình thức, chỉ khóa đang mở cho tôi. */
export default function ExplorePage() {
  const [filter, setFilter] = useState<CatalogFilter>({ page: 1, pageSize: 12, openOnly: false })
  const { data, isFetching } = useCatalog(filter)
  const navigate = useNavigate()
  const patch = (p: Partial<CatalogFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  return (
    <Space direction="vertical" size="middle" style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap>
          <Input.Search allowClear placeholder="Tìm theo mã, tên, mô tả" style={{ width: 260 }} onSearch={(q) => patch({ q })} />
          <CategorySelect style={{ width: 220 }} placeholder="Danh mục" value={filter.categoryId} onChange={(categoryId) => patch({ categoryId })} />
          <Select allowClear placeholder="Hình thức" style={{ width: 200 }} options={DELIVERY_OPTIONS} value={filter.mode}
            onChange={(mode) => patch({ mode })} />
          <Space>
            <Switch checked={filter.openOnly} onChange={(openOnly) => patch({ openOnly })} />
            <span>Chỉ khóa đang mở đăng ký cho tôi</span>
          </Space>
        </Space>
      </Card>

      <Spin spinning={isFetching}>
        {data && data.items.length === 0 && <Empty description="Không có khóa học phù hợp" />}
        <Row gutter={[16, 16]}>
          {data?.items.map((c) => (
            <Col key={c.courseId} xs={24} sm={12} xl={8}>
              <Card hoverable style={{ height: '100%' }} onClick={() => navigate(`/explore/${c.courseId}`)}
                title={<Typography.Text strong>{c.code}</Typography.Text>} extra={<StatusTag code={c.deliveryMode} />}>
                <Typography.Title level={5} style={{ marginTop: 0 }}>{c.name}</Typography.Title>
                <Typography.Paragraph type="secondary" ellipsis={{ rows: 2 }}>{c.description || 'Chưa có mô tả.'}</Typography.Paragraph>
                <Space wrap size={[8, 4]}>
                  <Tag>{c.categoryName}</Tag>
                  {c.estimatedHours != null && <span><ClockCircleOutlined /> {c.estimatedHours} giờ</span>}
                  <span>{c.activityCount} hoạt động</span>
                  {c.defaultCompletionDays != null && <span>· học trong {c.defaultCompletionDays} ngày</span>}
                </Space>
                <div style={{ marginTop: 12 }}>
                  <Space wrap>
                    <RegisterStateTag c={c} />
                    {c.mine.passedAt && <Tag color="success">Đã hoàn thành {fmtDateTime(c.mine.passedAt).slice(0, 10)}</Tag>}
                    {c.openForMe && c.openUntil && <Typography.Text type="secondary"><TeamOutlined /> hạn đăng ký {fmtDateTime(c.openUntil)}</Typography.Text>}
                  </Space>
                </div>
              </Card>
            </Col>
          ))}
        </Row>
      </Spin>
      {data && data.total > data.pageSize && (
        <Pagination align="end" current={data.page} pageSize={data.pageSize} total={data.total}
          onChange={(page) => setFilter((f) => ({ ...f, page }))} />
      )}
    </Space>
  )
}
