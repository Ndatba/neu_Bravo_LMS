import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import {
  App, Button, Card, DatePicker, Descriptions, Drawer, Form, Modal, Radio, Select, Space, Tabs, Typography,
} from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined, UnlockOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useDepartments, usePositions } from '../../api/admin'
import { useAssignOptions, useBatch, useBatches, useCancelBatch, useOpenRegistration, type BatchFilter } from '../../api/training'
import type { BatchListItem } from '../../api/types'
import ReasonModal from '../../components/ReasonModal'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import { DateRange } from '../../components/FilterSelects'
import PageHeader from '../../components/PageHeader'
import RowActions from '../../components/RowActions'
import { LabelTag } from '../../components/StatusTag'
import { pager, useListFilter } from '../../lib/listFilter'
import { BATCH_STATE, CONTENT_TYPES, ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtNumber } from '../../lib/format'
import dayjs, { fmtDate, fmtDateTime } from '../../lib/time'

/**
 * AD02 — trang Triển khai đào tạo (QLĐT): các đợt giao học (FR03-02, FR03-09), các đợt mở tự đăng ký (FR03-05).
 * Danh sách ghi danh nằm ở trang Quản lý ghi danh.
 */
export default function AssignPage() {
  const [params, setParams] = useSearchParams()
  const tab = params.get('tab') ?? 'assign'
  const navigate = useNavigate()
  const [opening, setOpening] = useState(false)
  const assign = <Button key="assign" type={tab === 'open' ? 'default' : 'primary'} icon={<PlusOutlined />} onClick={() => navigate('/manage/assign/new')}>Giao học</Button>
  const open = <Button key="open" type={tab === 'open' ? 'primary' : 'default'} icon={<UnlockOutlined />} onClick={() => setOpening(true)}>Mở đăng ký</Button>
  return (
    <>
      <PageHeader title="Triển khai đào tạo" sub={tab === 'open'
        ? 'Nhân viên thuộc đối tượng tự đăng ký trong thời gian mở; hệ thống không tự ghi danh.'
        : 'Danh sách nhân viên được chốt lúc giao; người vào phòng ban sau đó cần giao bổ sung.'}
        actions={tab === 'open' ? [assign, open] : [open, assign]} />
      <Card>
      <Tabs activeKey={tab} onChange={(k) => setParams({ tab: k }, { replace: true })} destroyOnHidden items={[
        { key: 'assign', label: 'Đợt giao học', children: <Batches mode="ASSIGN" /> },
        { key: 'open', label: 'Đợt mở đăng ký', children: <Batches mode="OPEN" /> },
      ]} />
      </Card>
      {opening && <OpenModal onClose={() => setOpening(false)} onDone={() => setParams({ tab: 'open' }, { replace: true })} />}
    </>
  )
}

/** Ghi danh của một đợt. Đợt mở đăng ký không gắn với từng ghi danh tự đăng ký nên lọc theo nội dung và nguồn. */
const enrollmentsOf = (b: BatchListItem) => (b.mode === 'OPEN'
  ? `/manage/enrollments?source=SELF&${b.contentType === 'CLASS' ? 'classId' : 'courseId'}=${b.contentId}`
  : `/manage/enrollments?batchId=${b.batchId}`)

const contentPath = (b: BatchListItem) => `/${b.contentType === 'PATH' ? 'paths' : b.contentType === 'CLASS' ? 'classes' : 'courses'}/${b.contentId}`

function Batches({ mode }: { mode: 'ASSIGN' | 'OPEN' }) {
  const { filter: f, patch, clear, active, setPage } = useListFilter<BatchFilter>({ page: 1, pageSize: 20 })
  const filter = { ...f, mode }
  const { data, isFetching } = useBatches(filter)
  const [viewing, setViewing] = useState<{ id: string; cancel?: boolean }>()
  const isOpen = mode === 'OPEN'

  const columns: ColumnsType<BatchListItem> = [
    {
      title: 'Nội dung',
      render: (_, b) => (
        <>
          <Button type="link" className="bravo-inline-link" onClick={() => setViewing({ id: b.batchId })}>{b.contentCode}</Button> – {b.contentName}
          <div className="bravo-sub">{CONTENT_TYPES[b.contentType]}</div>
        </>
      ),
    },
    { title: isOpen ? 'Được phép đăng ký' : 'Đối tượng', width: 180, render: (_, b) => <span className="bravo-clamp-2" title={b.targetLabel ?? undefined}>{b.targetLabel}</span> },
    ...(isOpen
      ? [
        {
          title: 'Thời gian mở đăng ký', width: 170,
          render: (_: unknown, b: BatchListItem) => <>Từ {fmtDateTime(b.openFrom) || 'lúc tạo'}<div>{b.openUntil ? `đến ${fmtDateTime(b.openUntil)}` : 'không giới hạn'}</div></>,
        },
        { title: 'Lượt đăng ký', width: 90, align: 'right' as const, render: (_: unknown, b: BatchListItem) => fmtNumber(b.registeredCount) },
        {
          title: 'Chỗ còn lại', width: 115, align: 'right' as const,
          render: (_: unknown, b: BatchListItem) => (b.contentType !== 'CLASS' ? <span className="bravo-sub">Không áp dụng</span>
            : b.capacity == null ? 'Không giới hạn' : `${b.seatsLeft}/${b.capacity}`),
        },
      ]
      : [
        { title: 'Số người được giao', width: 110, align: 'right' as const, render: (_: unknown, b: BatchListItem) => fmtNumber(b.rowCount) },
        { title: 'Hạn hoàn thành', width: 140, render: (_: unknown, b: BatchListItem) => fmtDate(b.dueDate) || <span className="bravo-sub">Không hạn</span> },
      ]),
    {
      title: isOpen ? 'Người tạo, ngày tạo' : 'Người tạo, ngày giao', width: 150,
      render: (_, b) => <>{b.createdByName}<div className="bravo-sub">{fmtDateTime(b.createdAt)}</div></>,
    },
    { title: 'Trạng thái', width: 130, render: (_, b) => <LabelTag map={BATCH_STATE} code={b.state} /> },
    {
      title: 'Thao tác', width: 88, align: 'right', fixed: 'right',
      render: (_, b) => (
        <RowActions name={`đợt ${b.contentCode}`} actions={[
          { label: 'Xem chi tiết đợt', onClick: () => setViewing({ id: b.batchId }) },
          { label: 'Xem ghi danh', to: enrollmentsOf(b) },
          { label: b.contentType === 'PATH' ? 'Mở chương trình' : b.contentType === 'CLASS' ? 'Mở trang lớp' : 'Mở khóa đào tạo', to: contentPath(b) },
          b.activeCount > 0 && { label: isOpen ? 'Đóng đăng ký' : 'Hủy đợt giao', danger: true, onClick: () => setViewing({ id: b.batchId, cancel: true }) },
        ]} />
      ),
    },
  ]
  const states = isOpen ? ['UPCOMING', 'OPEN', 'CLOSED', 'CANCELLED'] : ['ACTIVE', 'CANCELLED']
  const types = isOpen ? ['COURSE', 'CLASS'] : ['PATH', 'COURSE', 'CLASS']
  return (
    <>
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm đợt" placeholder="Nội dung hoặc đối tượng" width={240} value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear aria-label="Loại nội dung" placeholder="Loại nội dung" style={{ width: 160 }} value={filter.contentType} onChange={(v) => patch({ contentType: v })}
          options={types.map((value) => ({ value, label: CONTENT_TYPES[value] }))} />
        <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 150 }} value={filter.state} onChange={(v) => patch({ state: v })}
          options={states.map((value) => ({ value, label: BATCH_STATE[value][0] }))} />
        <Space size={8}>
          <span className="bravo-sub">Ngày tạo</span>
          <DateRange label="Ngày tạo" from={filter.from} to={filter.to} onChange={(from, to) => patch({ from, to })} />
        </Space>
      </FilterBar>
      <DataTable rowKey="batchId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 1100 }}
        locale={emptyTable(active, clear, isOpen ? 'Chưa mở đăng ký nội dung nào.' : 'Chưa có đợt giao học nào.', 'Không có đợt phù hợp bộ lọc.')}
        pagination={pager(filter, data?.total, 'đợt', setPage)} />
      {viewing && <BatchDrawer batchId={viewing.id} cancelNow={viewing.cancel} onClose={() => setViewing(undefined)} />}
    </>
  )
}

function BatchDrawer({ batchId, cancelNow, onClose }: { batchId: string; cancelNow?: boolean; onClose: () => void }) {
  const { data } = useBatch(batchId)
  const cancel = useCancelBatch()
  const { message } = App.useApp()
  const [confirming, setConfirming] = useState(!!cancelNow)
  const b = data?.batch
  const isOpen = b?.mode === 'OPEN'
  return (
    <Drawer open width="min(720px, 100vw)" onClose={onClose} title={b ? `${b.contentCode} – ${b.contentName}` : 'Đợt giao'}
      extra={b && b.activeCount > 0 && (
        <Button danger onClick={() => setConfirming(true)}>{isOpen ? 'Đóng đăng ký' : 'Hủy đợt giao'}</Button>
      )}>
      {b && (
        <>
          <Descriptions size="small" column={{ xs: 1, sm: 2 }} style={{ marginBottom: 16 }} items={[
            { label: 'Loại', children: `${isOpen ? 'Mở tự đăng ký' : 'Giao học'} · ${CONTENT_TYPES[b.contentType]}` },
            { label: 'Đối tượng', children: b.targetLabel },
            { label: 'Trạng thái', children: <LabelTag map={BATCH_STATE} code={b.state} /> },
            ...(isOpen ? [
              { label: 'Thời gian mở đăng ký', children: `${fmtDateTime(b.openFrom)} – ${b.openUntil ? fmtDateTime(b.openUntil) : 'không giới hạn'}` },
              { label: 'Lượt đăng ký', children: fmtNumber(b.registeredCount) },
              ...(b.contentType === 'CLASS' ? [{ label: 'Chỗ còn lại', children: b.capacity == null ? 'Không giới hạn' : `${b.seatsLeft}/${b.capacity}` }] : []),
            ] : [
              { label: 'Số người được giao', children: fmtNumber(b.rowCount) },
              { label: 'Hạn hoàn thành', children: fmtDate(b.dueDate) || 'Không hạn' },
            ]),
            { label: 'Ghi danh', children: <Link to={enrollmentsOf(b)}>Xem danh sách ghi danh</Link> },
            { label: 'Tạo bởi', children: `${b.createdByName ?? ''} · ${fmtDateTime(b.createdAt)}` },
          ]} />
          <DataTable rowKey="trainingAssignmentId" size="small" pagination={{ pageSize: 50, hideOnSinglePage: true }} dataSource={data.rows}
            columns={[
              {
                title: isOpen ? 'Đối tượng' : 'Nhân viên',
                render: (_, r) => (
                  <>
                    {r.targetName}
                    {r.departmentName && <div className="bravo-sub">{r.departmentName}</div>}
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
              { title: 'Dòng giao', width: 110, render: (_, r) => (r.status === 'ACTIVE' ? 'Hiệu lực' : 'Đã hủy') },
            ]} />
        </>
      )}
      {confirming && b && (
        <ReasonModal title={isOpen ? 'Đóng đăng ký' : 'Hủy đợt giao học'} okText={isOpen ? 'Đóng đăng ký' : 'Hủy đợt giao'} danger loading={cancel.isPending}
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

/** FR03-05: mở tự đăng ký khóa tự học hoặc lớp học cho toàn công ty / phòng ban / chức danh. */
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
    <Modal open title="Mở tự đăng ký" okText="Mở đăng ký" onOk={form.submit} confirmLoading={open.isPending}
      onCancel={onClose} destroyOnHidden width={600}>
      <Form form={form} layout="vertical" initialValues={{ kind: 'COURSE', targetType: 'ALL' }} onFinish={submit}>
        <Form.Item name="kind" label="Nội dung">
          <Radio.Group options={[{ value: 'COURSE', label: 'Khóa tự học' }, { value: 'CLASS', label: 'Lớp học' }]} />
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
            <Form.Item name="courseId" label="Khóa đào tạo" rules={[{ required: true, message: 'Chọn khóa' }]}>
              <Select showSearch optionFilterProp="label" placeholder="Chọn khóa tự học đã xuất bản"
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
        <Form.Item name="range" label="Thời gian mở đăng ký" extra="Bỏ trống ngày bắt đầu để mở ngay, bỏ trống ngày kết thúc để không giới hạn.">
          <DatePicker.RangePicker showTime={{ format: 'HH:mm' }} format="DD/MM/YYYY HH:mm" allowEmpty={[true, true]} style={{ width: '100%' }}
            disabledDate={(d) => d.isBefore(dayjs(), 'day')} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
