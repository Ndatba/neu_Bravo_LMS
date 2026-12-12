import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, InputNumber, Modal, Select, Space, Typography } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { useCourses, useCreateCourse, type CourseFilter } from '../../api/courses'
import type { CourseListItem, CreateCourseRequest } from '../../api/types'
import { useActiveRole } from '../../auth/activeRole'
import { COURSE_TABS } from '../../lib/sections'
import RouteTabs from '../../components/RouteTabs'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { FilterField, SearchBox, countSet } from '../../components/FilterBar'
import { InstructorSelect } from '../../components/FilterSelects'
import PageHeader from '../../components/PageHeader'
import RowActions from '../../components/RowActions'
import { LabelTag } from '../../components/StatusTag'
import { instructorNames, shortInstructors } from '../../lib/format'
import { COURSE_STATUS, DELIVERY_HINT, DELIVERY_OPTIONS, VERSION_STATUS, deliveryMode, optionsOf } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import { CategorySelect } from './CategoriesPage'

/**
 * Danh sách khóa đào tạo. QLĐT thấy mọi khóa và tạo khóa mới; GV chỉ thấy khóa được phân công (máy chủ lọc).
 * Dùng cho cả /manage/courses và /teach/courses.
 */
export default function CoursesPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<CourseFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = useCourses(filter)
  const navigate = useNavigate()
  const isTm = useActiveRole() === 'TM'

  const columns: ColumnsType<CourseListItem> = [
    { title: 'Mã', dataIndex: 'code', width: 100 },
    {
      title: 'Tên khóa đào tạo',
      render: (_, c) => (
        <>
          <Link to={`/courses/${c.courseId}`}>{c.name}</Link>
          <div className="bravo-sub">{c.categoryName}</div>
        </>
      ),
    },
    { title: 'Hình thức', dataIndex: 'deliveryMode', width: 140, render: deliveryMode },
    {
      title: 'Phiên bản mới nhất',
      width: 170,
      render: (_, c) => <Space size={8}>{`v${c.latestVersionNo}`}<LabelTag map={VERSION_STATUS} code={c.latestVersionStatus} /></Space>,
    },
    {
      title: 'Phiên bản xuất bản', width: 110,
      render: (_, c) => (c.publishedVersionId
        ? <Link to={`/courses/${c.courseId}/versions/${c.publishedVersionId}`}>v{c.publishedVersionNo}</Link>
        : <span className="bravo-sub">Chưa có</span>),
    },
    {
      title: 'Giảng viên nội dung', width: 150,
      render: (_, c) => <span title={instructorNames(c.instructors)} className={c.instructors.length ? undefined : 'bravo-sub'}>{shortInstructors(c.instructors)}</span>,
    },
    { title: 'Trạng thái khóa', dataIndex: 'status', width: 140, render: (v) => <LabelTag map={COURSE_STATUS} code={v} /> },
    ...(isTm ? [{
      title: 'Thao tác', width: 88, align: 'right' as const, fixed: 'right' as const,
      render: (_: unknown, c: CourseListItem) => {
        const live = c.status === 'ACTIVE'
        const to = `/courses/${c.courseId}`
        const working = c.latestVersionStatus === 'DRAFT' || c.latestVersionStatus === 'PENDING'
        const selfPaced = c.deliveryMode === 'SELF_PACED'
        return (
          <RowActions name={c.code} actions={[
            { label: 'Xem chi tiết', to },
            working && { label: c.latestVersionStatus === 'DRAFT' ? `Soạn nội dung v${c.latestVersionNo}` : `Xem duyệt v${c.latestVersionNo}`, to: `${to}/versions/${c.latestVersionId}` },
            { label: 'Sửa thông tin', to, state: { dialog: 'info' } },
            { label: 'Phân công giảng viên', to, state: { dialog: 'instructors' } },
            !working && live && { label: 'Tạo phiên bản mới', to, state: { dialog: 'version' } },
            live && !!c.publishedVersionId && (selfPaced
              ? { label: 'Giao học', to: `/manage/assign/new?kind=COURSE&courseId=${c.courseId}` }
              : { label: 'Tạo lớp', to: '/manage/classes', state: { create: c.publishedVersionId } }),
            { label: 'Xem ghi danh', to: `/manage/enrollments?courseId=${c.courseId}` },
            !selfPaced && { label: 'Xem lớp', to: `/manage/classes?courseId=${c.courseId}` },
            live
              ? { label: 'Ngừng hoạt động', danger: true, to, state: { dialog: 'archive' } }
              : { label: 'Khôi phục hoạt động', to },
          ]} />
        )
      },
    }] : []),
  ]

  return (
    <>
      <PageHeader title={isTm ? 'Khóa đào tạo' : 'Khóa đào tạo phụ trách'}
        actions={isTm && <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Tạo khóa đào tạo</Button>} />
      {isTm && <RouteTabs label="Khóa đào tạo" tabs={COURSE_TABS} />}
      <Card>
      <FilterBar active={active} onClear={clear} moreCount={countSet(filter.latestStatus, filter.instructorId) + (filter.hasPublished === undefined ? 0 : 1)}
        more={<>
          <FilterField label="Phiên bản mới nhất">
            <Select allowClear aria-label="Trạng thái phiên bản mới nhất" placeholder="Mọi trạng thái" options={optionsOf(VERSION_STATUS)} value={filter.latestStatus}
              onChange={(v) => patch({ latestStatus: v })} />
          </FilterField>
          <FilterField label="Phiên bản xuất bản">
            <Select allowClear aria-label="Phiên bản xuất bản" placeholder="Tất cả" options={[{ value: true, label: 'Đã có' }, { value: false, label: 'Chưa có' }]} value={filter.hasPublished}
              onChange={(v) => patch({ hasPublished: v })} />
          </FilterField>
          {isTm && <FilterField label="Giảng viên nội dung"><InstructorSelect none value={filter.instructorId} onChange={(v) => patch({ instructorId: v })} /></FilterField>}
        </>}>
        <SearchBox label="Tìm khóa đào tạo" placeholder="Mã hoặc tên khóa" value={filter.q} onSearch={(q) => patch({ q })} />
        <CategorySelect style={{ width: 220 }} placeholder="Danh mục" value={filter.categoryId} onChange={(v) => patch({ categoryId: v })} />
        <Select placeholder="Hình thức" aria-label="Hình thức" allowClear style={{ width: 170 }} options={DELIVERY_OPTIONS} value={filter.deliveryMode}
          onChange={(v) => patch({ deliveryMode: v })} />
        <Select placeholder="Trạng thái khóa" aria-label="Trạng thái khóa" allowClear style={{ width: 170 }} options={optionsOf(COURSE_STATUS)} value={filter.status}
          onChange={(v) => patch({ status: v })} />
      </FilterBar>
      <DataTable
        rowKey="courseId"
        size="middle"
        loading={isFetching}
        columns={columns}
        dataSource={data?.items}
        scroll={{ x: 1100 }}
        locale={emptyTable(active, clear, isTm ? 'Chưa có khóa đào tạo nào.' : 'Bạn chưa được phân công khóa đào tạo nào.', 'Không có khóa đào tạo phù hợp bộ lọc.')}
        onRow={(c) => ({ onDoubleClick: () => navigate(`/courses/${c.courseId}`) })}
        pagination={pager(filter, data?.total, 'khóa đào tạo', setPage)}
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
    <Modal open title="Tạo khóa đào tạo" okText="Tạo khóa đào tạo" onOk={form.submit} confirmLoading={create.isPending}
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
          <Form.Item name="name" label="Tên khóa đào tạo" rules={[{ required: true, max: 250 }]} style={{ flex: 1 }}>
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
        <Form.Item name="targetAudience" label="Phù hợp với" extra="Chỉ để giới thiệu, không tự giao học. Học viên được chọn khi giao học hoặc mở đăng ký." rules={[{ max: 500 }]}><Input placeholder="Ví dụ: nhân viên triển khai mới" /></Form.Item>
      </Form>
    </Modal>
  )
}
