import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import {
  App, Button, Card, DatePicker, Form, Input, InputNumber, Modal, Select, Space, Switch,
} from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useClasses, useClassSources, useCreateClass, type ClassFilter } from '../../api/training'
import { useActiveRole } from '../../auth/activeRole'
import RouteTabs from '../../components/RouteTabs'
import { CLASS_TABS } from '../../lib/sections'
import type { ClassListItem } from '../../api/types'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { FilterField, SearchBox, countSet } from '../../components/FilterBar'
import { CourseSelect, DateRange, InstructorSelect } from '../../components/FilterSelects'
import PageHeader from '../../components/PageHeader'
import RowActions from '../../components/RowActions'
import { LabelTag } from '../../components/StatusTag'
import { instructorNames, shortInstructors } from '../../lib/format'
import { CLASS_STATUS, optionsOf } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import dayjs, { APP_TZ, fmtDate, fmtDateTime } from '../../lib/time'

/**
 * FR03-03: danh sách lớp học. QLĐT (/manage/classes) thấy mọi lớp và tạo lớp mới;
 * GV (/teach/classes) thấy lớp mình được phân công.
 */
export default function ClassesPage() {
  const isTm = useActiveRole() === 'TM'
  const { filter, patch, clear, active, setPage } = useListFilter<ClassFilter>({ page: 1, pageSize: 20 })
  // Mở từ khóa đào tạo: tạo lớp cho phiên bản chọn sẵn
  const { state } = useLocation() as { state?: { create?: number | boolean } | null }
  const [creating, setCreating] = useState<number | boolean>(isTm && (state?.create ?? false))
  const { data, isFetching } = useClasses(filter)
  const navigate = useNavigate()

  const columns: ColumnsType<ClassListItem> = [
    {
      title: 'Lớp',
      render: (_, c) => (
        <>
          <Link to={`/classes/${c.classId}`}>{c.code}</Link> – {c.name}
          <div className="bravo-sub">{c.courseCode} – {c.courseName} · bản {c.versionNo}</div>
        </>
      ),
    },
    { title: 'Thời gian', width: 200, render: (_, c) => `${fmtDate(c.startDate)} – ${fmtDate(c.endDate)}` },
    {
      title: 'Học viên / sức chứa', width: 110, align: 'right',
      render: (_, c) => <>{c.enrolledCount}{c.capacity ? `/${c.capacity}` : ''}<div className="bravo-sub">{!c.capacity ? 'Không giới hạn' : c.enrolledCount >= c.capacity ? 'Đã đầy' : `Còn ${c.capacity - c.enrolledCount} chỗ`}</div></>,
    },
    {
      title: 'Buổi học', width: 190,
      render: (_, c) => (
        <>
          {c.sessionCount} buổi
          <div className="bravo-sub">{c.nextSessionAt ? `Tiếp theo ${fmtDateTime(c.nextSessionAt)}` : c.sessionCount ? 'Không còn buổi sắp tới' : 'Chưa lập lịch'}</div>
        </>
      ),
    },
    {
      title: 'Giảng viên lớp', width: 140,
      render: (_, c) => <span title={instructorNames(c.instructors)} className={c.instructors.length ? undefined : 'bravo-sub'}>{shortInstructors(c.instructors)}</span>,
    },
    { title: 'Trạng thái', width: 170, render: (_, c) => <LabelTag map={CLASS_STATUS} code={c.status} /> },
    ...(isTm ? [{
      title: 'Thao tác', width: 88, align: 'right' as const, fixed: 'right' as const,
      render: (_: unknown, c: ClassListItem) => (
        <RowActions name={c.code} actions={[
          { label: 'Xem chi tiết', to: `/classes/${c.classId}` },
          (c.status === 'SCHEDULED' || c.status === 'IN_PROGRESS') && { label: 'Giao học cho lớp', to: `/manage/assign/new?kind=CLASS&classId=${c.classId}` },
          { label: 'Xem ghi danh', to: `/manage/enrollments?classId=${c.classId}` },
          { label: 'Xem khóa đào tạo', to: `/courses/${c.courseId}` },
        ]} />
      ),
    }] : []),
  ]

  return (
    <>
      <PageHeader title={isTm ? 'Lớp đào tạo' : 'Lớp đào tạo phụ trách'}
        actions={isTm && <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Tạo lớp</Button>} />
      {isTm && <RouteTabs label="Lớp đào tạo" tabs={CLASS_TABS} />}
      <Card>
      <FilterBar active={active} onClear={clear} moreCount={countSet(filter.seats, filter.instructorId, filter.needsFinalize)} more={<>
        {isTm && <FilterField label="Giảng viên lớp"><InstructorSelect value={filter.instructorId} onChange={(v) => patch({ instructorId: v })} /></FilterField>}
        <FilterField label="Tình trạng chỗ">
          <Select allowClear aria-label="Tình trạng chỗ" placeholder="Tất cả" value={filter.seats} onChange={(v) => patch({ seats: v })}
            options={[{ value: 'AVAILABLE', label: 'Còn chỗ' }, { value: 'FULL', label: 'Đã đầy' }, { value: 'UNLIMITED', label: 'Không giới hạn' }]} />
        </FilterField>
        <Space size={8}>
          <Switch size="small" checked={!!filter.needsFinalize} onChange={(v) => patch({ needsFinalize: v || undefined })} aria-label="Cần chốt kết quả" />
          Cần chốt kết quả
        </Space>
      </>}>
        <SearchBox label="Tìm lớp" placeholder="Mã hoặc tên lớp" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 200 }} value={filter.status} onChange={(v) => patch({ status: v })}
          options={optionsOf(CLASS_STATUS)} />
        {isTm && <CourseSelect deliveryMode="BLENDED" value={filter.courseId} onChange={(v) => patch({ courseId: v })} />}
        <DateRange label="Thời gian lớp" from={filter.from} to={filter.to} onChange={(from, to) => patch({ from, to })} />
      </FilterBar>
      <DataTable rowKey="classId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 1100 }}
        locale={emptyTable(active, clear, isTm ? 'Chưa có lớp nào.' : 'Bạn chưa được phân công lớp nào.', 'Không có lớp phù hợp bộ lọc.')}
        pagination={pager(filter, data?.total, 'lớp', setPage)} />
      </Card>
      {creating !== false && <CreateClassModal versionId={typeof creating === 'number' ? creating : undefined} onClose={() => setCreating(false)} onCreated={(id) => navigate(`/classes/${id}`)} />}
    </>
  )
}

interface CreateValues {
  courseVersionId: number
  code: string
  name: string
  range: [Dayjs, Dayjs]
  capacity?: number
  forumEnabled: boolean
}

/** Tạo lớp từ phiên bản đang xuất bản của khóa đào tạo kết hợp (BR-01, BR-02). Lớp mới ở trạng thái Nháp cho tới khi đủ lịch. */
function CreateClassModal({ versionId, onClose, onCreated }: { versionId?: number; onClose: () => void; onCreated: (id: number) => void }) {
  const [form] = Form.useForm<CreateValues>()
  const { data: sources = [], isLoading } = useClassSources()
  const create = useCreateClass()
  const { message } = App.useApp()
  const today = dayjs().tz(APP_TZ).startOf('day')
  const fillFrom = (vid?: number) => {
    const s = sources.find((x) => x.courseVersionId === vid)
    if (s && !form.getFieldValue('code')) form.setFieldValue('code', `${s.courseCode}-${today.format('YYYY')}-`)
    if (s && !form.getFieldValue('name')) form.setFieldValue('name', s.courseName)
  }
  useEffect(() => {
    if (versionId && sources.some((s) => s.courseVersionId === versionId)) {
      form.setFieldValue('courseVersionId', versionId)
      fillFrom(versionId)
    }
  }, [versionId, sources]) // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <Modal open width={600} title="Tạo lớp" okText="Tạo lớp" onOk={form.submit}
      confirmLoading={create.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical" initialValues={{ forumEnabled: true }}
        onFinish={(v) => create.mutate({
          courseVersionId: v.courseVersionId, code: v.code, name: v.name,
          startDate: v.range[0].format('YYYY-MM-DD'), endDate: v.range[1].format('YYYY-MM-DD'),
          capacity: v.capacity ?? null, forumEnabled: v.forumEnabled,
        }, {
          onSuccess: (c) => {
            message.success('Đã tạo lớp. Phân công giảng viên và lập lịch buổi học để lớp chuyển "Đã lập lịch".')
            onClose()
            onCreated(c.classId)
          },
        })}>
        <Form.Item name="courseVersionId" label="Khóa đào tạo" rules={[{ required: true, message: 'Chọn khóa đào tạo' }]}
          extra="Chỉ hiện khóa đào tạo kết hợp đang hoạt động và có phiên bản xuất bản. Khóa tự học không cần lớp.">
          <Select showSearch loading={isLoading} optionFilterProp="label" placeholder="Chọn khóa đào tạo kết hợp"
            options={sources.map((s) => ({
              value: s.courseVersionId,
              label: `${s.courseCode} – ${s.courseName} (bản ${s.versionNo}${s.openClassCount ? `, ${s.openClassCount} lớp chưa kết thúc` : ''})`,
            }))}
            onChange={fillFrom} />
        </Form.Item>
        <Form.Item name="code" label="Mã lớp" rules={[{ required: true, whitespace: true, max: 30 },
          { pattern: /^[A-Za-z0-9][A-Za-z0-9._-]*$/, message: 'Mã không dấu, không khoảng trắng' }]}
          normalize={(v: string) => v?.toUpperCase()}>
          <Input placeholder="Ví dụ TK-201-2027-02" />
        </Form.Item>
        <Form.Item name="name" label="Tên lớp" rules={[{ required: true, whitespace: true, max: 250 }]}><Input /></Form.Item>
        <Form.Item name="range" label="Thời gian lớp" rules={[{ required: true, message: 'Chọn ngày bắt đầu và kết thúc' }]}>
          <DatePicker.RangePicker format="DD/MM/YYYY" disabledDate={(d) => d.isBefore(today, 'day')} />
        </Form.Item>
        <Space size={24} wrap>
          <Form.Item name="capacity" label="Sức chứa" extra="Bỏ trống nếu không giới hạn">
            <InputNumber min={1} max={10000} style={{ width: 160 }} />
          </Form.Item>
          <Form.Item name="forumEnabled" label="Diễn đàn riêng của lớp" valuePropName="checked"><Switch /></Form.Item>
        </Space>
      </Form>
    </Modal>
  )
}
