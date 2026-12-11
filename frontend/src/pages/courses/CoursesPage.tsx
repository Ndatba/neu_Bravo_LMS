import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, InputNumber, Modal, Select, Space, Table, Tag, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { useCourses, useCreateCourse, usePendingReviews, type CourseFilter } from '../../api/courses'
import { fmtDateTime } from '../../lib/time'
import type { CourseListItem, CreateCourseRequest } from '../../api/types'
import { useMe } from '../../api/auth'
import StatusTag from '../../components/StatusTag'
import { DELIVERY_OPTIONS, VERSION_STATUS } from '../../lib/labels'
import { CategorySelect } from './CategoriesPage'

/**
 * Danh sách khóa học. QLĐT thấy mọi khóa và tạo khóa mới; GV chỉ thấy khóa được phân công (máy chủ lọc).
 * Dùng cho cả /manage/courses và /teach/courses.
 */
export default function CoursesPage() {
  const [filter, setFilter] = useState<CourseFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = useCourses(filter)
  const { data: me } = useMe()
  const navigate = useNavigate()
  const isTm = me?.roles.includes('TM')
  const patch = (p: Partial<CourseFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  const columns: ColumnsType<CourseListItem> = [
    { title: 'Mã', dataIndex: 'code', width: 110 },
    {
      title: 'Tên khóa học',
      render: (_, c) => (
        <>
          <Typography.Link onClick={() => navigate(`/courses/${c.courseId}`)}>{c.name}</Typography.Link>
          <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{c.categoryName}</Typography.Text></div>
        </>
      ),
    },
    { title: 'Hình thức', dataIndex: 'deliveryMode', width: 170, render: (v) => <StatusTag code={v} /> },
    {
      title: 'Phiên bản mới nhất',
      width: 170,
      render: (_, c) => {
        const [label, color] = VERSION_STATUS[c.latestVersionStatus] ?? [c.latestVersionStatus, 'default']
        return <>v{c.latestVersionNo} <Tag color={color}>{label}</Tag></>
      },
    },
    { title: 'Đang xuất bản', width: 120, render: (_, c) => (c.publishedVersionNo ? `v${c.publishedVersionNo}` : '—') },
    {
      title: 'Giảng viên',
      responsive: ['lg'],
      render: (_, c) => c.instructors.map((i) => (
        <Tag key={i.userId} color={i.isPrimary ? 'blue' : undefined}>{i.fullName}{i.isPrimary ? ' (chính)' : ''}</Tag>
      )),
    },
    { title: 'Trạng thái', dataIndex: 'status', width: 140, render: (v) => <StatusTag code={v} />, responsive: ['xl'] },
  ]

  return (
    <Card
      title={isTm ? 'Khóa học' : 'Khóa học phụ trách'}
      extra={isTm && <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Tạo khóa học</Button>}
    >
      {isTm && <PendingReviews />}
      <Space wrap style={{ marginBottom: 16 }}>
        <Input.Search placeholder="Mã hoặc tên khóa" allowClear style={{ width: 240 }} onSearch={(q) => patch({ q: q || undefined })} />
        <CategorySelect style={{ width: 220 }} placeholder="Danh mục" onChange={(v) => patch({ categoryId: v })} />
        <Select placeholder="Hình thức" allowClear style={{ width: 190 }} options={DELIVERY_OPTIONS} onChange={(v) => patch({ deliveryMode: v })} />
      </Space>
      <Table
        rowKey="courseId"
        size="middle"
        loading={isFetching}
        columns={columns}
        dataSource={data?.items}
        scroll={{ x: 'max-content' }}
        onRow={(c) => ({ onDoubleClick: () => navigate(`/courses/${c.courseId}`) })}
        pagination={{
          current: filter.page, pageSize: filter.pageSize, total: data?.total, showSizeChanger: true,
          showTotal: (t) => `${t} khóa học`,
          onChange: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
        }}
      />
      {creating && <CreateCourseModal onClose={() => setCreating(false)} />}
    </Card>
  )
}

function CreateCourseModal({ onClose }: { onClose: () => void }) {
  const [form] = Form.useForm<CreateCourseRequest>()
  const create = useCreateCourse()
  const navigate = useNavigate()
  const { message } = App.useApp()
  return (
    <Modal open title="Tạo khóa học" okText="Tạo khóa học" onOk={form.submit} confirmLoading={create.isPending}
      onCancel={onClose} destroyOnClose width={640}>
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
          <Form.Item name="deliveryMode" label="Hình thức" rules={[{ required: true }]} style={{ flex: 1 }}>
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
  const navigate = useNavigate()
  if (!data?.length) return null
  return (
    <Card size="small" type="inner" style={{ marginBottom: 16, borderColor: '#faad14' }}
      title={<Space><Tag color="warning">{data.length}</Tag>Phiên bản chờ duyệt</Space>}>
      <Table
        rowKey="courseVersionId"
        size="small"
        pagination={false}
        dataSource={data}
        onRow={(r) => ({ onClick: () => navigate(`/courses/${r.courseId}/versions/${r.courseVersionId}`), style: { cursor: 'pointer' } })}
        columns={[
          { title: 'Khóa', render: (_, r) => <Typography.Link>{r.courseCode} — {r.courseName}</Typography.Link> },
          { title: 'Bản', dataIndex: 'versionNo', width: 60, render: (v) => `v${v}` },
          { title: 'Hình thức', dataIndex: 'deliveryMode', width: 170, render: (v) => <StatusTag code={v} />, responsive: ['md'] },
          { title: 'Người gửi', dataIndex: 'submittedBy', width: 160 },
          { title: 'Gửi lúc', dataIndex: 'submittedAt', width: 140, render: fmtDateTime },
        ]}
      />
    </Card>
  )
}
