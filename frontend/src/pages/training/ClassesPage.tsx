import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import {
  App, Button, Card, DatePicker, Form, Input, InputNumber, Modal, Select, Space, Switch, Table,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useClasses, useClassSources, useCreateClass, type ClassFilter } from '../../api/training'
import { useActiveRole } from '../../auth/activeRole'
import RouteTabs from '../../components/RouteTabs'
import { CLASS_TABS } from '../../lib/sections'
import type { ClassListItem } from '../../api/types'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { instructorNames } from '../../lib/format'
import { CLASS_STATUS } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import dayjs, { APP_TZ, fmtDate, fmtDateTime } from '../../lib/time'

/**
 * FR03-03: danh sách lớp Blended. QLĐT (/manage/classes) thấy mọi lớp và mở lớp mới;
 * GV (/teach/classes) thấy lớp mình được phân công.
 */
export default function ClassesPage() {
  const isTm = useActiveRole() === 'TM'
  const { filter, patch, clear, active, setPage } = useListFilter<ClassFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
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
    { title: 'Học viên', width: 100, align: 'right', render: (_, c) => (c.capacity ? `${c.enrolledCount}/${c.capacity}` : `${c.enrolledCount}`) },
    {
      title: 'Buổi học', width: 190, responsive: ['lg'],
      render: (_, c) => (
        <>
          {c.sessionCount} buổi
          {c.nextSessionAt && <div className="bravo-sub">Tiếp theo {fmtDateTime(c.nextSessionAt)}</div>}
        </>
      ),
    },
    {
      title: 'Giảng viên', width: 200, responsive: ['xl'],
      render: (_, c) => instructorNames(c.instructors),
    },
    { title: 'Trạng thái', width: 170, render: (_, c) => <LabelTag map={CLASS_STATUS} code={c.status} /> },
  ]

  return (
    <>
      <PageHeader title={isTm ? 'Lớp đào tạo' : 'Lớp đào tạo phụ trách'}
        actions={isTm && <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Mở lớp</Button>} />
      {isTm && <RouteTabs label="Lớp đào tạo" tabs={CLASS_TABS} />}
      <Card>
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm lớp" placeholder="Mã hoặc tên lớp" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 200 }} value={filter.status} onChange={(v) => patch({ status: v })}
          options={Object.entries(CLASS_STATUS).map(([value, [label]]) => ({ value, label }))} />
      </FilterBar>
      <Table rowKey="classId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 800 }}
        locale={{ emptyText: active ? 'Không có lớp phù hợp bộ lọc.' : isTm ? 'Chưa có lớp nào.' : 'Bạn chưa được phân công lớp nào.' }}
        pagination={pager(filter, data?.total, 'lớp', setPage)} />
      </Card>
      {creating && <CreateClassModal onClose={() => setCreating(false)} onCreated={(id) => navigate(`/classes/${id}`)} />}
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

/** Mở lớp từ phiên bản đang xuất bản của khóa Blended (BR-01, BR-02). Lớp mới ở trạng thái Nháp cho tới khi đủ lịch. */
function CreateClassModal({ onClose, onCreated }: { onClose: () => void; onCreated: (id: number) => void }) {
  const [form] = Form.useForm<CreateValues>()
  const { data: sources = [], isLoading } = useClassSources()
  const create = useCreateClass()
  const { message } = App.useApp()
  const today = dayjs().tz(APP_TZ).startOf('day')

  return (
    <Modal open width={600} title="Mở lớp Blended" okText="Mở lớp" onOk={form.submit}
      confirmLoading={create.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical" initialValues={{ forumEnabled: true }}
        onFinish={(v) => create.mutate({
          courseVersionId: v.courseVersionId, code: v.code, name: v.name,
          startDate: v.range[0].format('YYYY-MM-DD'), endDate: v.range[1].format('YYYY-MM-DD'),
          capacity: v.capacity ?? null, forumEnabled: v.forumEnabled,
        }, {
          onSuccess: (c) => {
            message.success('Đã mở lớp. Phân công giảng viên và lập lịch buổi học để lớp chuyển "Đã lập lịch".')
            onClose()
            onCreated(c.classId)
          },
        })}>
        <Form.Item name="courseVersionId" label="Khóa học" rules={[{ required: true, message: 'Chọn khóa học' }]}
          extra="Chỉ hiện khóa Blended đang công bố có phiên bản xuất bản.">
          <Select showSearch loading={isLoading} optionFilterProp="label" placeholder="Chọn khóa Blended"
            options={sources.map((s) => ({
              value: s.courseVersionId,
              label: `${s.courseCode} – ${s.courseName} (bản ${s.versionNo}${s.openClassCount ? `, ${s.openClassCount} lớp đang mở` : ''})`,
            }))}
            onChange={(vid: number) => {
              const s = sources.find((x) => x.courseVersionId === vid)
              if (s && !form.getFieldValue('code')) form.setFieldValue('code', `${s.courseCode}-${today.format('YYYY')}-`)
              if (s && !form.getFieldValue('name')) form.setFieldValue('name', s.courseName)
            }} />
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
