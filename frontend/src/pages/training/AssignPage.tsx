import { useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import {
  App, Button, Card, DatePicker, Descriptions, Drawer, Form, Input, Modal, Radio, Select, Space, Table, Tabs, Tag, Typography,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined, UnlockOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useDepartments, usePositions } from '../../api/admin'
import { useAssignOptions, useBatch, useBatches, useCancelBatch, useOpenRegistration, type BatchFilter } from '../../api/training'
import type { BatchListItem } from '../../api/types'
import ReasonModal from '../../components/ReasonModal'
import { LabelTag } from '../../components/StatusTag'
import { CONTENT_TYPES, ENROLLMENT_STATUS } from '../../lib/labels'
import dayjs, { fmtDate, fmtDateTime } from '../../lib/time'
import EnrollmentTable from './EnrollmentTable'

/**
 * AD02 — trang Giao học / mở đăng ký (QLĐT): các đợt giao học (FR03-02, FR03-09), các đợt mở tự đăng ký (FR03-05)
 * và danh sách ghi danh toàn hệ thống (FR03-10).
 */
export default function AssignPage() {
  const [params, setParams] = useSearchParams()
  const tab = params.get('tab') ?? 'assign'
  const navigate = useNavigate()
  const [opening, setOpening] = useState(false)
  return (
    <Card title="Giao học / mở đăng ký"
      extra={
        <Space>
          <Button icon={<UnlockOutlined />} onClick={() => setOpening(true)}>Mở đăng ký</Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => navigate('/manage/assign/new')}>Giao học</Button>
        </Space>
      }>
      <Tabs activeKey={tab} onChange={(k) => setParams({ tab: k }, { replace: true })} destroyInactiveTabPane items={[
        { key: 'assign', label: 'Đợt giao học', children: <Batches mode="ASSIGN" /> },
        { key: 'open', label: 'Mở tự đăng ký', children: <Batches mode="OPEN" /> },
        { key: 'enrollments', label: 'Danh sách ghi danh', children: <EnrollmentTable canManage /> },
      ]} />
      {opening && <OpenModal onClose={() => setOpening(false)} onDone={() => setParams({ tab: 'open' }, { replace: true })} />}
    </Card>
  )
}

function Batches({ mode }: { mode: 'ASSIGN' | 'OPEN' }) {
  const [filter, setFilter] = useState<BatchFilter>({ page: 1, pageSize: 20, mode })
  const { data, isFetching } = useBatches(filter)
  const [viewing, setViewing] = useState<string>()
  const isOpen = mode === 'OPEN'

  const columns: ColumnsType<BatchListItem> = [
    {
      title: 'Nội dung',
      render: (_, b) => (
        <>
          <Typography.Link strong onClick={() => setViewing(b.batchId)}>{b.contentCode}</Typography.Link> – {b.contentName}
          <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{CONTENT_TYPES[b.contentType]}</Typography.Text></div>
        </>
      ),
    },
    { title: 'Đối tượng', width: 220, render: (_, b) => b.targetLabel },
    ...(isOpen
      ? [{
        title: 'Thời gian mở', width: 220,
        render: (_: unknown, b: BatchListItem) => `${fmtDateTime(b.openFrom)} – ${b.openUntil ? fmtDateTime(b.openUntil) : 'không hạn'}`,
      }]
      : [
        { title: 'Số người', width: 100, render: (_: unknown, b: BatchListItem) => b.rowCount },
        { title: 'Hạn', width: 120, render: (_: unknown, b: BatchListItem) => (b.dueDate ? fmtDate(b.dueDate) : '—') },
      ]),
    {
      title: 'Trạng thái', width: 130,
      render: (_, b) => b.activeCount === 0 ? <Tag>Đã hủy</Tag>
        : isOpen ? (b.isOpenNow ? <Tag color="success">Đang mở</Tag> : <Tag>Ngoài thời gian mở</Tag>)
          : <Tag color="blue">Hiệu lực</Tag>,
    },
    {
      title: 'Người tạo', width: 190, responsive: ['lg'],
      render: (_, b) => (
        <>
          {b.createdByName}
          <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{fmtDateTime(b.createdAt)}</Typography.Text></div>
        </>
      ),
    },
  ]
  return (
    <>
      <Input.Search allowClear placeholder="Tìm mã, tên nội dung hoặc đối tượng" style={{ width: 320, marginBottom: 16 }}
        aria-label="Tìm đợt" onSearch={(q) => setFilter((f) => ({ ...f, q: q.trim() || undefined, page: 1 }))} />
      <Table rowKey="batchId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        locale={{ emptyText: isOpen ? 'Chưa mở đăng ký nội dung nào' : 'Chưa có đợt giao học nào' }}
        pagination={{
          current: filter.page, pageSize: filter.pageSize, total: data?.total, showSizeChanger: true,
          showTotal: (t) => `${t} đợt`,
          onChange: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
        }} />
      {viewing && <BatchDrawer batchId={viewing} onClose={() => setViewing(undefined)} />}
    </>
  )
}

function BatchDrawer({ batchId, onClose }: { batchId: string; onClose: () => void }) {
  const { data } = useBatch(batchId)
  const cancel = useCancelBatch()
  const { message } = App.useApp()
  const [confirming, setConfirming] = useState(false)
  const b = data?.batch
  const isOpen = b?.mode === 'OPEN'
  return (
    <Drawer open width={720} onClose={onClose} title={b ? `${b.contentCode} – ${b.contentName}` : 'Đợt giao'}
      extra={b && b.activeCount > 0 && (
        <Button danger onClick={() => setConfirming(true)}>{isOpen ? 'Đóng đăng ký' : 'Hủy đợt giao'}</Button>
      )}>
      {b && (
        <>
          <Descriptions size="small" column={2} style={{ marginBottom: 16 }} items={[
            { label: 'Loại', children: `${isOpen ? 'Mở tự đăng ký' : 'Giao học'} · ${CONTENT_TYPES[b.contentType]}` },
            { label: 'Đối tượng', children: b.targetLabel },
            isOpen
              ? { label: 'Thời gian mở', children: `${fmtDateTime(b.openFrom)} – ${b.openUntil ? fmtDateTime(b.openUntil) : 'không hạn'}` }
              : { label: 'Hạn hoàn thành', children: b.dueDate ? fmtDate(b.dueDate) : 'Không đặt' },
            { label: 'Tạo bởi', children: `${b.createdByName ?? ''} · ${fmtDateTime(b.createdAt)}` },
          ]} />
          <Table rowKey="trainingAssignmentId" size="small" pagination={{ pageSize: 50, hideOnSinglePage: true }} dataSource={data.rows}
            columns={[
              {
                title: isOpen ? 'Đối tượng' : 'Nhân viên',
                render: (_, r) => (
                  <>
                    {r.targetName}
                    {r.departmentName && <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{r.departmentName}</Typography.Text></div>}
                  </>
                ),
              },
              ...(isOpen ? [] : [{
                title: 'Ghi danh do đợt này tạo',
                render: (_: unknown, r: (typeof data.rows)[number]) => r.enrollments.length === 0
                  ? <Typography.Text type="secondary">Không tạo mới (dùng chung / công nhận)</Typography.Text>
                  : <Space direction="vertical" size={2}>{r.enrollments.map((e) => (
                    <span key={e.enrollmentId}>
                      {e.courseCode}{e.classCode && ` · ${e.classCode}`} <LabelTag map={ENROLLMENT_STATUS} code={e.status} />
                    </span>
                  ))}</Space>,
              }]),
              { title: 'Dòng giao', width: 110, render: (_, r) => (r.status === 'ACTIVE' ? <Tag color="blue">Hiệu lực</Tag> : <Tag>Đã hủy</Tag>) },
            ]} />
        </>
      )}
      {confirming && b && (
        <ReasonModal title={isOpen ? 'Đóng đăng ký' : 'Hủy đợt giao học'} okText="Xác nhận" danger loading={cancel.isPending}
          warning={isOpen ? 'Nhân viên không đăng ký mới được nữa; ghi danh đã có giữ nguyên.'
            : 'Ghi danh chưa bắt đầu do đợt này tạo sẽ bị hủy (trả chỗ lớp). Ghi danh đã bắt đầu học giữ nguyên.'}
          onClose={() => setConfirming(false)}
          onSubmit={(reason, close) => cancel.mutate({ batchId, reason }, { onSuccess: () => { message.success('Đã hủy'); close() } })} />
      )}
    </Drawer>
  )
}

interface OpenValues {
  kind: 'COURSE' | 'CLASS'
  courseId?: number
  classId?: number
  targetType: string
  targetIds?: number[]
  range?: [Dayjs | null, Dayjs | null]
}

/** FR03-05: mở tự đăng ký khóa Self-paced hoặc lớp Blended cho toàn công ty / phòng ban / chức danh. */
function OpenModal({ onClose, onDone }: { onClose: () => void; onDone: () => void }) {
  const [form] = Form.useForm<OpenValues>()
  const kind = Form.useWatch('kind', form)
  const targetType = Form.useWatch('targetType', form)
  const { data: options } = useAssignOptions()
  const { data: departments } = useDepartments()
  const { data: positions } = usePositions()
  const open = useOpenRegistration()
  const { message } = App.useApp()

  const submit = (v: OpenValues) => open.mutate({
    courseId: v.kind === 'COURSE' ? v.courseId : null,
    classId: v.kind === 'CLASS' ? v.classId : null,
    targetType: v.targetType,
    targetIds: v.targetType === 'ALL' ? null : v.targetIds,
    openFrom: v.range?.[0]?.toISOString() ?? null,
    openUntil: v.range?.[1]?.toISOString() ?? null,
  }, { onSuccess: () => { message.success('Đã mở đăng ký'); onDone(); onClose() } })

  return (
    <Modal open title="Mở tự đăng ký" okText="Mở đăng ký" cancelText="Đóng" onOk={form.submit} confirmLoading={open.isPending}
      onCancel={onClose} destroyOnClose width={600}>
      <Form form={form} layout="vertical" initialValues={{ kind: 'COURSE', targetType: 'ALL' }} onFinish={submit}>
        <Form.Item name="kind" label="Nội dung">
          <Radio.Group options={[{ value: 'COURSE', label: 'Khóa Self-paced' }, { value: 'CLASS', label: 'Lớp Blended' }]} />
        </Form.Item>
        {kind === 'CLASS'
          ? (
            <Form.Item name="classId" label="Lớp" rules={[{ required: true, message: 'Chọn lớp' }]}
              extra="Chỉ lớp đã lập lịch hoặc đang diễn ra mới nhận học viên.">
              <Select showSearch optionFilterProp="label" placeholder="Chọn lớp"
                options={options?.classes.map((c) => ({
                  value: c.classId,
                  label: `${c.code} – ${c.courseCode} (${fmtDate(c.startDate)} – ${fmtDate(c.endDate)}, ${c.capacity ? `${c.enrolledCount}/${c.capacity}` : `${c.enrolledCount} học viên`})`,
                }))} />
            </Form.Item>
          )
          : (
            <Form.Item name="courseId" label="Khóa học" rules={[{ required: true, message: 'Chọn khóa' }]}>
              <Select showSearch optionFilterProp="label" placeholder="Chọn khóa Self-paced đã xuất bản"
                options={options?.courses.map((c) => ({ value: c.courseId, label: `${c.code} – ${c.name} (bản ${c.versionNo})` }))} />
            </Form.Item>
          )}
        <Form.Item name="targetType" label="Đối tượng được đăng ký">
          <Radio.Group options={[{ value: 'ALL', label: 'Toàn công ty' }, { value: 'DEPARTMENT', label: 'Phòng ban' }, { value: 'POSITION', label: 'Chức danh' }]} />
        </Form.Item>
        {targetType && targetType !== 'ALL' && (
          <Form.Item name="targetIds" label={targetType === 'DEPARTMENT' ? 'Phòng ban' : 'Chức danh'}
            rules={[{ required: true, message: 'Chọn ít nhất một mục' }]}>
            <Select mode="multiple" optionFilterProp="label"
              options={targetType === 'DEPARTMENT'
                ? departments?.filter((d) => d.isActive).map((d) => ({ value: d.departmentId, label: d.name }))
                : positions?.filter((p) => p.isActive).map((p) => ({ value: p.positionId, label: p.name }))} />
          </Form.Item>
        )}
        <Form.Item name="range" label="Thời gian mở đăng ký" extra="Bỏ trống ngày bắt đầu = mở ngay; bỏ trống ngày kết thúc = không giới hạn.">
          <DatePicker.RangePicker showTime={{ format: 'HH:mm' }} format="DD/MM/YYYY HH:mm" allowEmpty={[true, true]} style={{ width: '100%' }}
            disabledDate={(d) => d.isBefore(dayjs(), 'day')} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
