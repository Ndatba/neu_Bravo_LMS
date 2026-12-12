import { useState } from 'react'
import {
  App, Button, DatePicker, Form, Input, Modal, Radio, Select, Space, Switch, Table, Tooltip, Typography,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { CalendarOutlined, StopOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useEnrollmentActions, useEnrollments, type EnrollmentFilter } from '../../api/training'
import type { EnrollmentListItem } from '../../api/types'
import DueDate from '../../components/DueDate'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import ProgressCell from '../../components/ProgressCell'
import { LabelTag } from '../../components/StatusTag'
import { pager } from '../../lib/listFilter'
import { ENROLLMENT_STATUS } from '../../lib/labels'
import dayjs, { fmtDateTime } from '../../lib/time'

const ACTIVE = ['NOT_STARTED', 'IN_PROGRESS']

/**
 * FR03-10: danh sách ghi danh có lọc trạng thái, nguồn, quá hạn. Dùng ở trang Giao học (mọi khóa) và tab Học viên của lớp.
 * <c>canManage</c> (QLĐT): đổi hạn, rút/hủy ghi danh đang hiệu lực.
 */
export default function EnrollmentTable({ classId, courseId, canManage, showCourse = true }: {
  classId?: number
  courseId?: number
  canManage: boolean
  showCourse?: boolean
}) {
  const [filter, setFilter] = useState<EnrollmentFilter>({ page: 1, pageSize: 20, classId, courseId, status: 'ACTIVE' })
  const { data, isFetching } = useEnrollments(filter)
  const [cancelling, setCancelling] = useState<EnrollmentListItem | null>(null)
  const [dueFor, setDueFor] = useState<EnrollmentListItem | null>(null)
  const patch = (p: Partial<EnrollmentFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  const columns: ColumnsType<EnrollmentListItem> = [
    {
      title: 'Học viên',
      render: (_, e) => (
        <>
          {e.fullName}
          <div className="bravo-sub">{e.username}{e.departmentName && ` · ${e.departmentName}`}</div>
        </>
      ),
    },
    ...(showCourse ? [{
      title: 'Khóa / lớp',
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
      title: 'Tiến độ', width: 160, responsive: ['lg'],
      render: (_, e) => <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} />,
    },
    {
      title: 'Hạn', width: 200,
      render: (_, e) => <DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" />,
    },
    { title: 'Trạng thái', width: 130, render: (_, e) => <LabelTag map={ENROLLMENT_STATUS} code={e.status} /> },
    ...(canManage ? [{
      title: 'Thao tác', width: 96, align: 'right' as const,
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
      <FilterBar active={!!(filter.q || filter.source || filter.overdue) || filter.status !== 'ACTIVE'}
        onClear={() => patch({ q: undefined, source: undefined, overdue: undefined, status: 'ACTIVE' })}>
        <SearchBox label="Tìm học viên" placeholder="Tên, tài khoản, mã nhân viên" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select style={{ width: 190 }} value={filter.status ?? ''} onChange={(v) => patch({ status: v || undefined })} aria-label="Trạng thái"
          options={[{ value: 'ACTIVE', label: 'Đang hiệu lực' }, { value: '', label: 'Mọi trạng thái' },
            ...Object.entries(ENROLLMENT_STATUS).map(([value, [label]]) => ({ value, label }))]} />
        <Select allowClear placeholder="Nguồn" aria-label="Nguồn" style={{ width: 150 }} value={filter.source} onChange={(v) => patch({ source: v })}
          options={[{ value: 'ASSIGNED', label: 'Được giao' }, { value: 'SELF', label: 'Tự đăng ký' }]} />
        <Space size={8}>
          <Switch size="small" checked={!!filter.overdue} onChange={(v) => patch({ overdue: v || undefined })} aria-label="Chỉ quá hạn" />
          Chỉ quá hạn
        </Space>
      </FilterBar>
      <Table rowKey="enrollmentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 850 }}
        locale={{ emptyText: 'Không có ghi danh phù hợp bộ lọc.' }}
        pagination={pager(filter, data?.total, 'ghi danh', (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })))} />
      {cancelling && <CancelModal enrollment={cancelling} onClose={() => setCancelling(null)} />}
      {dueFor && <DueModal enrollment={dueFor} onClose={() => setDueFor(null)} />}
    </>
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
