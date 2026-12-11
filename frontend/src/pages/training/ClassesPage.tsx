import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  App, Button, Card, DatePicker, Form, Input, InputNumber, Modal, Select, Space, Switch, Table, Typography,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useClasses, useClassSources, useCreateClass, type ClassFilter } from '../../api/training'
import { useMe } from '../../api/auth'
import type { ClassListItem } from '../../api/types'
import { hasAnyRole } from '../../auth/roles'
import { LabelTag } from '../../components/StatusTag'
import { CLASS_STATUS } from '../../lib/labels'
import dayjs, { APP_TZ, fmtDate, fmtDateTime } from '../../lib/time'

/**
 * FR03-03: danh sách lớp Blended. QLĐT (/manage/classes) thấy mọi lớp và mở lớp mới;
 * GV (/teach/classes) thấy lớp mình được phân công.
 */
export default function ClassesPage() {
  const { data: me } = useMe()
  const isTm = hasAnyRole(me?.roles, ['TM'])
  const [filter, setFilter] = useState<ClassFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = useClasses(filter)
  const navigate = useNavigate()
  const patch = (p: Partial<ClassFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  const columns: ColumnsType<ClassListItem> = [
    {
      title: 'Lớp',
      render: (_, c) => (
        <>
          <Typography.Link strong onClick={() => navigate(`/classes/${c.classId}`)}>{c.code}</Typography.Link> – {c.name}
          <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{c.courseCode} {c.courseName} · bản {c.versionNo}</Typography.Text></div>
        </>
      ),
    },
    { title: 'Thời gian', width: 200, render: (_, c) => `${fmtDate(c.startDate)} – ${fmtDate(c.endDate)}` },
    { title: 'Trạng thái', width: 170, render: (_, c) => <LabelTag map={CLASS_STATUS} code={c.status} /> },
    { title: 'Học viên', width: 110, render: (_, c) => (c.capacity ? `${c.enrolledCount}/${c.capacity}` : `${c.enrolledCount}`) },
    {
      title: 'Buổi học', width: 190, responsive: ['lg'],
      render: (_, c) => (
        <>
          {c.sessionCount} buổi
          {c.nextSessionAt && <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>Tiếp theo: {fmtDateTime(c.nextSessionAt)}</Typography.Text></div>}
        </>
      ),
    },
    {
      title: 'Giảng viên', width: 200, responsive: ['xl'],
      render: (_, c) => c.instructors.map((i) => i.fullName + (i.isPrimary ? ' (chính)' : '')).join(', ') || '—',
    },
  ]

  return (
    <Card title={isTm ? 'Lớp Blended' : 'Lớp và lịch dạy'}
      extra={isTm && <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Mở lớp</Button>}>
      <Space wrap style={{ marginBottom: 16 }}>
        <Input.Search allowClear placeholder="Tìm mã, tên lớp" style={{ width: 280 }} aria-label="Tìm lớp"
          onSearch={(q) => patch({ q: q.trim() || undefined })} />
        <Select allowClear placeholder="Trạng thái" style={{ width: 200 }} value={filter.status} onChange={(v) => patch({ status: v })}
          options={Object.entries(CLASS_STATUS).map(([value, [label]]) => ({ value, label }))} />
      </Space>
      <Table rowKey="classId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        locale={{ emptyText: isTm ? 'Chưa có lớp nào' : 'Bạn chưa được phân công lớp nào' }}
        pagination={{
          current: filter.page, pageSize: filter.pageSize, total: data?.total, showSizeChanger: true,
          showTotal: (t) => `${t} lớp`,
          onChange: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
        }} />
      {creating && <CreateClassModal onClose={() => setCreating(false)} onCreated={(id) => navigate(`/classes/${id}`)} />}
    </Card>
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
    <Modal open width={600} title="Mở lớp Blended" okText="Mở lớp" cancelText="Hủy" onOk={form.submit}
      confirmLoading={create.isPending} onCancel={onClose} destroyOnClose>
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
          <Form.Item name="capacity" label="Sức chứa" extra="Bỏ trống = không giới hạn">
            <InputNumber min={1} max={10000} style={{ width: 160 }} />
          </Form.Item>
          <Form.Item name="forumEnabled" label="Diễn đàn riêng của lớp" valuePropName="checked"><Switch /></Form.Item>
        </Space>
      </Form>
    </Modal>
  )
}
