import { useState } from 'react'
import {
  App, Button, DatePicker, Form, Input, Modal, Radio, Select, Space, Switch, Table, Tooltip, Typography,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { CalendarOutlined, StopOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useEnrollmentActions, useEnrollments, type EnrollmentFilter } from '../../api/training'
import type { EnrollmentListItem } from '../../api/types'
import { useCourses } from '../../api/courses'
import { DepartmentSelect } from '../../components/OrgSelects'
import { fmtScore } from '../../lib/format'
import EnrollmentDrawer from './EnrollmentDrawer'
import DueDate from '../../components/DueDate'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import ProgressCell from '../../components/ProgressCell'
import { LabelTag } from '../../components/StatusTag'
import { pager } from '../../lib/listFilter'
import { DELIVERY_OPTIONS, ENROLLMENT_STATUS, RESULT_STATUS } from '../../lib/labels'
import dayjs, { fmtDateTime } from '../../lib/time'

const ACTIVE = ['NOT_STARTED', 'IN_PROGRESS']

/**
 * FR03-10: danh sách ghi danh có lọc trạng thái, nguồn, quá hạn. Dùng ở trang Giao học (mọi khóa) và tab Học viên của lớp.
 * <c>canManage</c> (QLĐT): đổi hạn, rút/hủy ghi danh đang hiệu lực.
 */
export default function EnrollmentTable({ classId, courseId, canManage, showCourse = true, full }: {
  classId?: number
  courseId?: number
  canManage: boolean
  showCourse?: boolean
  /** Trang Quản lý ghi danh: thêm bộ lọc khóa, phòng ban, hình thức, kết quả và cột kết quả. */
  full?: boolean
}) {
  // Một khóa: hiện cả người đã xong; danh sách chung và lớp: mặc định ghi danh đang hiệu lực
  const initialStatus = courseId ? undefined : 'ACTIVE'
  const showResult = full || !!courseId
  const [filter, setFilter] = useState<EnrollmentFilter>({ page: 1, pageSize: 20, classId, courseId, status: initialStatus })
  const { data, isFetching } = useEnrollments(filter)
  const [cancelling, setCancelling] = useState<EnrollmentListItem | null>(null)
  const [dueFor, setDueFor] = useState<EnrollmentListItem | null>(null)
  const [viewing, setViewing] = useState<number>()
  const patch = (p: Partial<EnrollmentFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  const columns: ColumnsType<EnrollmentListItem> = [
    {
      title: 'Học viên', width: full ? 200 : undefined,
      render: (_, e) => (
        <>
          <Button type="link" className="bravo-inline-link" onClick={() => setViewing(e.enrollmentId)}>{e.fullName}</Button>
          <div className="bravo-sub">{e.employeeCode}{e.departmentName && ` · ${e.departmentName}`}</div>
        </>
      ),
    },
    ...(showCourse ? [{
      title: 'Khóa / lớp', width: full ? 130 : undefined,
      render: (_: unknown, e: EnrollmentListItem) => (
        <>
          {e.courseCode} <Typography.Text type="secondary">bản {e.versionNo}</Typography.Text>
          {e.classCode && <div className="bravo-sub">Lớp {e.classCode}</div>}
        </>
      ),
    }] : []),
    {
      title: 'Nguồn', width: 170, responsive: ['md'],
      render: (_, e) => (
        <>
          {e.sourceLabel}
          <div className="bravo-sub">{fmtDateTime(e.enrolledAt)}</div>
        </>
      ),
    },
    {
      title: 'Tiến độ', width: 140, responsive: ['lg'],
      render: (_, e) => <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} />,
    },
    {
      title: 'Hạn', width: full ? 140 : 200,
      render: (_, e) => <DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" />,
    },
    { title: 'Trạng thái', width: 130, render: (_, e) => <LabelTag map={ENROLLMENT_STATUS} code={e.status} /> },
    ...(showResult ? [{
      title: 'Kết quả', width: 110,
      render: (_: unknown, e: EnrollmentListItem) => (e.result
        ? <>{RESULT_STATUS[e.result]?.[0] ?? e.result}{e.finalScore != null && <div className="bravo-sub">{fmtScore(e.finalScore)} điểm</div>}</>
        : '—'),
    }] : []),
    ...(canManage ? [{
      title: 'Thao tác', width: 88, align: 'right' as const, fixed: full ? 'right' as const : undefined,
      render: (_: unknown, e: EnrollmentListItem) => ACTIVE.includes(e.status) && (
        <Space size={4}>
          <Tooltip title="Đổi hạn"><Button size="small" type="text" icon={<CalendarOutlined />} aria-label={`Đổi hạn của ${e.fullName}`} onClick={() => setDueFor(e)} /></Tooltip>
          <Tooltip title="Rút / hủy ghi danh"><Button size="small" type="text" danger icon={<StopOutlined />} aria-label={`Rút hoặc hủy ghi danh của ${e.fullName}`} onClick={() => setCancelling(e)} /></Tooltip>
        </Space>
      ),
    }] : []),
  ]

  return (
    <>
      <FilterBar active={!!(filter.q || filter.source || filter.overdue || filter.result || filter.deliveryMode || filter.departmentId || (full && filter.courseId)) || filter.status !== initialStatus}
        onClear={() => patch({ q: undefined, source: undefined, overdue: undefined, status: initialStatus, result: undefined, deliveryMode: undefined, departmentId: undefined, courseId })}>
        <SearchBox label="Tìm học viên" placeholder="Tên, tài khoản, mã nhân viên" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select style={{ width: 190 }} value={filter.status ?? ''} onChange={(v) => patch({ status: v || undefined })} aria-label="Trạng thái"
          options={[{ value: 'ACTIVE', label: 'Đang hiệu lực' }, { value: '', label: 'Mọi trạng thái' },
            ...Object.entries(ENROLLMENT_STATUS).map(([value, [label]]) => ({ value, label }))]} />
        <Select allowClear placeholder="Nguồn" aria-label="Nguồn" style={{ width: 150 }} value={filter.source} onChange={(v) => patch({ source: v })}
          options={[{ value: 'ASSIGNED', label: 'Được giao' }, { value: 'SELF', label: 'Tự đăng ký' }]} />
        {full && <>
          <CourseFilter value={filter.courseId} onChange={(v) => patch({ courseId: v })} />
          <DepartmentSelect aria-label="Phòng ban" placeholder="Phòng ban" allowClear style={{ width: 200 }} value={filter.departmentId} onChange={(v) => patch({ departmentId: v })} />
          <Select allowClear placeholder="Hình thức" aria-label="Hình thức" style={{ width: 140 }} options={DELIVERY_OPTIONS} value={filter.deliveryMode} onChange={(v) => patch({ deliveryMode: v })} />
          <Select allowClear placeholder="Kết quả" aria-label="Kết quả" style={{ width: 130 }} value={filter.result} onChange={(v) => patch({ result: v, status: v ? undefined : filter.status })}
            options={[{ value: 'PASSED', label: 'Đạt' }, { value: 'FAILED', label: 'Không đạt' }]} />
        </>}
        <Space size={8}>
          <Switch size="small" checked={!!filter.overdue} onChange={(v) => patch({ overdue: v || undefined })} aria-label="Chỉ quá hạn" />
          Chỉ quá hạn
        </Space>
      </FilterBar>
      <Table rowKey="enrollmentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: full ? 1110 : showResult ? 960 : 850 }}
        locale={{ emptyText: 'Không có ghi danh phù hợp bộ lọc.' }}
        pagination={pager(filter, data?.total, 'ghi danh', (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })))} />
      <EnrollmentDrawer id={viewing} onClose={() => setViewing(undefined)} />
      {cancelling && <CancelModal enrollment={cancelling} onClose={() => setCancelling(null)} />}
      {dueFor && <DueModal enrollment={dueFor} onClose={() => setDueFor(null)} />}
    </>
  )
}

function CourseFilter({ value, onChange }: { value?: number; onChange: (v?: number) => void }) {
  const [q, setQ] = useState('')
  const { data, isFetching } = useCourses({ page: 1, pageSize: 50, q })
  return (
    <Select showSearch allowClear filterOption={false} loading={isFetching} placeholder="Khóa học" aria-label="Khóa học" style={{ width: 240 }}
      value={value} onSearch={setQ} onChange={onChange}
      options={data?.items.map((c) => ({ value: c.courseId, label: `${c.code} – ${c.name}` }))} />
  )
}

function CancelModal({ enrollment, onClose }: { enrollment: EnrollmentListItem; onClose: () => void }) {
  const { cancel } = useEnrollmentActions()
  const { message } = App.useApp()
  const [form] = Form.useForm<{ status: string; reason: string }>()
  return (
    <Modal open title={`Rút / hủy ghi danh – ${enrollment.fullName}`} okText="Xác nhận" okButtonProps={{ danger: true }}
      onOk={form.submit} confirmLoading={cancel.isPending} onCancel={onClose} destroyOnHidden>
      <Typography.Paragraph type="secondary">
        {enrollment.courseCode}{enrollment.classCode && ` · lớp ${enrollment.classCode}`}. Kết quả học tập đã có được giữ nguyên;
        {enrollment.classCode ? ' chỗ trong lớp được trả lại;' : ''} giao lại sau này sẽ tạo ghi danh mới (học lại).
      </Typography.Paragraph>
      <Form form={form} layout="vertical" initialValues={{ status: 'WITHDRAWN' }}
        onFinish={(v) => cancel.mutate({ id: enrollment.enrollmentId, status: v.status, reason: v.reason.trim() },
          { onSuccess: () => { message.success('Đã cập nhật ghi danh'); onClose() } })}>
        <Form.Item name="status" label="Hình thức">
          <Radio.Group options={[{ value: 'WITHDRAWN', label: 'Rút học (theo đề nghị)' }, { value: 'CANCELLED', label: 'Hủy ghi danh' }]} />
        </Form.Item>
        <Form.Item name="reason" label="Lý do" rules={[{ required: true, whitespace: true, message: 'Nhập lý do' }]}>
          <Input.TextArea rows={3} maxLength={500} showCount />
        </Form.Item>
      </Form>
    </Modal>
  )
}

function DueModal({ enrollment, onClose }: { enrollment: EnrollmentListItem; onClose: () => void }) {
  const { setDueDate } = useEnrollmentActions()
  const { message } = App.useApp()
  const [value, setValue] = useState<Dayjs | null>(enrollment.dueDate ? dayjs(enrollment.dueDate) : null)
  return (
    <Modal open title={`Đổi hạn – ${enrollment.fullName} · ${enrollment.courseCode}`} okText="Lưu" onCancel={onClose}
      confirmLoading={setDueDate.isPending} destroyOnHidden
      onOk={() => setDueDate.mutate({ id: enrollment.enrollmentId, dueDate: value ? value.format('YYYY-MM-DD') : null },
        { onSuccess: () => { message.success('Đã đổi hạn'); onClose() } })}>
      <Typography.Paragraph type="secondary">Để trống nếu không đặt hạn. Học viên được thông báo khi hạn thay đổi.</Typography.Paragraph>
      <DatePicker value={value} onChange={setValue} format="DD/MM/YYYY" style={{ width: 200 }}
        disabledDate={(d) => d.isBefore(dayjs(), 'day')} aria-label="Hạn mới" />
    </Modal>
  )
}
