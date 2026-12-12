import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, InputNumber, Modal, Select, Space, Table, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { useCourses, useCreateCourse, usePendingReviews, type CourseFilter } from '../../api/courses'
import { fmtDateTime } from '../../lib/time'
import type { CourseListItem, CreateCourseRequest } from '../../api/types'
import { useMe } from '../../api/auth'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { instructorNames } from '../../lib/format'
import { COURSE_STATUS, DELIVERY_HINT, DELIVERY_OPTIONS, VERSION_STATUS, deliveryMode } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import { CategorySelect } from './CategoriesPage'

/**
 * Danh sách khóa học. QLĐT thấy mọi khóa và tạo khóa mới; GV chỉ thấy khóa được phân công (máy chủ lọc).
 * Dùng cho cả /manage/courses và /teach/courses.
 */
export default function CoursesPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<CourseFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = useCourses(filter)
  const { data: me } = useMe()
  const navigate = useNavigate()
  const isTm = me?.roles.includes('TM')

  const columns: ColumnsType<CourseListItem> = [
    { title: 'Mã', dataIndex: 'code', width: 110 },
    {
      title: 'Tên khóa học',
      render: (_, c) => (
        <>
          <Link to={`/courses/${c.courseId}`}>{c.name}</Link>
          <div className="bravo-sub">{c.categoryName}</div>
        </>
      ),
    },
    { title: 'Hình thức', dataIndex: 'deliveryMode', width: 110, render: deliveryMode },
    {
      title: 'Phiên bản mới nhất',
      width: 170,
      render: (_, c) => <Space size={8}>{`v${c.latestVersionNo}`}<LabelTag map={VERSION_STATUS} code={c.latestVersionStatus} /></Space>,
    },
    { title: 'Đang xuất bản', width: 120, render: (_, c) => (c.publishedVersionNo ? `v${c.publishedVersionNo}` : '—') },
    {
      title: 'Giảng viên',
      responsive: ['lg'],
      render: (_, c) => instructorNames(c.instructors),
    },
    { title: 'Trạng thái', dataIndex: 'status', width: 140, render: (v) => <LabelTag map={COURSE_STATUS} code={v} />, responsive: ['xl'] },
  ]

  return (
    <>
      <PageHeader title={isTm ? 'Khóa học và duyệt' : 'Khóa học phụ trách'}
        actions={isTm && <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Tạo khóa học</Button>} />
      {isTm && <PendingReviews />}
      <Card>
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm khóa học" placeholder="Mã hoặc tên khóa" value={filter.q} onSearch={(q) => patch({ q })} />
        <CategorySelect style={{ width: 220 }} placeholder="Danh mục" value={filter.categoryId} onChange={(v) => patch({ categoryId: v })} />
        <Select placeholder="Hình thức" aria-label="Hình thức" allowClear style={{ width: 150 }} options={DELIVERY_OPTIONS} value={filter.deliveryMode}
          onChange={(v) => patch({ deliveryMode: v })} />
      </FilterBar>
      <Table
        rowKey="courseId"
        size="middle"
        loading={isFetching}
        columns={columns}
        dataSource={data?.items}
        scroll={{ x: 900 }}
        locale={{ emptyText: active ? 'Không có khóa học phù hợp bộ lọc.' : 'Chưa có khóa học nào.' }}
        onRow={(c) => ({ onDoubleClick: () => navigate(`/courses/${c.courseId}`) })}
        pagination={pager(filter, data?.total, 'khóa học', setPage)}
      />
      </Card>
      {creating && <CreateCourseModal onClose={() => setCreating(false)} />}
    </>
  )
}

function CreateCourseModal({ onClose }: { onClose: () => void }) {
  const [form] = Form.useForm<CreateCourseRequest>()
  const create = useCreateCourse()
  const navigate = useNavigate()
  const { message } = App.useApp()
  return (
    <Modal open title="Tạo khóa học" okText="Tạo khóa học" onOk={form.submit} confirmLoading={create.isPending}
      onCancel={onClose} destroyOnHidden width={640}>
      <Typography.Paragraph type="secondary">
        Khóa mới có phiên bản 1 ở trạng thái Nháp; chỉ ghi danh được sau khi xuất bản.
      </Typography.Paragraph>
      <Form form={form} layout="vertical" initialValues={{ deliveryMode: 'SELF_PACED' }}
        onFinish={(v) => create.mutate(v, {
          onSuccess: (c) => {
            message.success(`Đã tạo khóa ${c.code}`)
            navigate(`/courses/${c.courseId}`)
          },
        })}>
        <Space.Compact block>
          <Form.Item name="code" label="Mã khóa" rules={[{ required: true, max: 30 }]} style={{ width: 180, marginRight: 8 }}>
            <Input placeholder="VD: ERP-102" />
          </Form.Item>
          <Form.Item name="name" label="Tên khóa học" rules={[{ required: true, max: 250 }]} style={{ flex: 1 }}>
            <Input />
          </Form.Item>
        </Space.Compact>
        <Space.Compact block>
          <Form.Item name="categoryId" label="Danh mục" rules={[{ required: true, message: 'Chọn danh mục' }]} style={{ flex: 1, marginRight: 8 }}>
            <CategorySelect />
          </Form.Item>
          <Form.Item name="deliveryMode" label="Hình thức" rules={[{ required: true }]} style={{ flex: 1 }} extra={DELIVERY_HINT}>
            <Select options={DELIVERY_OPTIONS} />
          </Form.Item>
        </Space.Compact>
        <Space.Compact block>
          <Form.Item name="estimatedHours" label="Thời lượng dự kiến (giờ)" style={{ flex: 1, marginRight: 8 }}>
            <InputNumber min={0.1} max={9999} step={0.5} style={{ width: '100%' }} />
          </Form.Item>
          <Form.Item name="defaultCompletionDays" label="Thời hạn hoàn thành mặc định (ngày)" style={{ flex: 1 }}>
            <InputNumber min={1} max={3650} style={{ width: '100%' }} />
          </Form.Item>
        </Space.Compact>
        <Form.Item name="description" label="Mô tả"><Input.TextArea rows={2} /></Form.Item>
        <Form.Item name="objectives" label="Mục tiêu"><Input.TextArea rows={2} /></Form.Item>
        <Form.Item name="targetAudience" label="Đối tượng" rules={[{ max: 500 }]}><Input /></Form.Item>
      </Form>
    </Modal>
  )
}

/** Phiên bản chờ QLĐT duyệt (AD01 bước 11), cũ nhất trước. */
function PendingReviews() {
  const { data } = usePendingReviews()
  if (!data?.length) return null
  return (
    <Card size="small" style={{ marginBottom: 16 }} title={`Phiên bản chờ duyệt (${data.length})`}>
      <Table
        rowKey="courseVersionId"
        size="small"
        pagination={false}
        dataSource={data}
        columns={[
          { title: 'Khóa', render: (_, r) => <Link to={`/courses/${r.courseId}/versions/${r.courseVersionId}`}>{r.courseCode} – {r.courseName}</Link> },
          { title: 'Bản', dataIndex: 'versionNo', width: 60, render: (v) => `v${v}` },
          { title: 'Hình thức', dataIndex: 'deliveryMode', width: 110, render: deliveryMode, responsive: ['md'] },
          { title: 'Người gửi', dataIndex: 'submittedBy', width: 160 },
          { title: 'Gửi lúc', dataIndex: 'submittedAt', width: 140, render: fmtDateTime },
        ]}
      />
    </Card>
  )
}
