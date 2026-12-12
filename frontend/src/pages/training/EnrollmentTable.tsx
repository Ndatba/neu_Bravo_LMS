import { useState } from 'react'
import { Link } from 'react-router-dom'
import {
  App, Button, DatePicker, Form, Input, Modal, Radio, Select, Space, Switch, Tag, Tooltip, Typography,
} from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import type { Dayjs } from 'dayjs'
import { useEnrollmentActions, useEnrollments, usePaths, type EnrollmentFilter } from '../../api/training'
import type { EnrollmentListItem } from '../../api/types'
import { DepartmentSelect } from '../../components/OrgSelects'
import { fmtScore } from '../../lib/format'
import EnrollmentDrawer from './EnrollmentDrawer'
import DueDate from '../../components/DueDate'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { FilterField, SearchBox, countSet } from '../../components/FilterBar'
import { CourseSelect, DateRange } from '../../components/FilterSelects'
import ProgressCell from '../../components/ProgressCell'
import RowActions from '../../components/RowActions'
import { LabelTag } from '../../components/StatusTag'
import { pager, useListFilter } from '../../lib/listFilter'
import { DELIVERY_OPTIONS, ENROLLMENT_SOURCES, ENROLLMENT_STATUS, RESULT_STATUS, deliveryMode } from '../../lib/labels'
import dayjs, { fmtDateTime } from '../../lib/time'

const ACTIVE = ['NOT_STARTED', 'IN_PROGRESS']
/** Trạng thái học của lượt hợp lệ; Đã rút, Đã hủy thuộc điều kiện "Hiệu lực". */
const STUDY = ['NOT_STARTED', 'IN_PROGRESS', 'COMPLETED', 'CLOSED']
const DEFAULTS: EnrollmentFilter = { page: 1, pageSize: 20, status: 'VALID' }

interface Props {
  classId?: number
  courseId?: number
  canManage: boolean
  showCourse?: boolean
}
interface FilterState {
  filter: EnrollmentFilter
  patch: (p: Partial<EnrollmentFilter>) => void
  clear: () => void
  active: boolean
  setPage: (page: number, pageSize: number) => void
}

/**
 * FR03-10: danh sách ghi danh. Mặc định chỉ hiện lượt hợp lệ (gồm cả lượt đã hoàn thành); lượt đã rút, hủy xem bằng điều kiện "Hiệu lực".
 * `full` là trang Quản lý ghi danh: bộ lọc nằm trên URL để mở được từ tổng quan, đợt giao, chương trình; riêng tên người không đưa lên URL.
 */
export default function EnrollmentTable({ full, ...props }: Props & { full?: boolean }) {
  return full ? <UrlTable {...props} /> : <LocalTable {...props} />
}

function UrlTable(props: Props) {
  const url = useListFilter<EnrollmentFilter>(DEFAULTS)
  const [q, setQ] = useState<string>()
  return (
    <View {...props} full state={{
      ...url,
      filter: { ...url.filter, q },
      active: url.active || !!q,
      patch: ({ q: text, ...rest }: Partial<EnrollmentFilter>) => {
        if (text !== undefined || Object.keys(rest).length === 0) setQ(text)
        url.patch(rest)
      },
      clear: () => { setQ(undefined); url.clear() },
    }} />
  )
}

function LocalTable(props: Props) {
  const initial = { ...DEFAULTS, classId: props.classId, courseId: props.courseId }
  const [filter, setFilter] = useState<EnrollmentFilter>(initial)
  return (
    <View {...props} state={{
      filter,
      patch: (p) => setFilter((f) => ({ ...f, ...p, page: 1 })),
      clear: () => setFilter((f) => ({ ...initial, pageSize: f.pageSize })),
      active: countSet(filter.q, filter.source, filter.overdue, filter.result, filter.enrolledFrom, filter.enrolledTo, filter.dueFrom, filter.dueTo) > 0
        || filter.status !== initial.status,
      setPage: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
    }} />
  )
}

/** `canManage` (QLĐT): đổi hạn, rút/hủy ghi danh chưa kết thúc. */
function View({ canManage, showCourse = true, full, state: { filter, patch, clear, active, setPage } }: Props & { full?: boolean; state: FilterState }) {
  const { data, isFetching, error, refetch } = useEnrollments(filter)
  const [cancelling, setCancelling] = useState<EnrollmentListItem | null>(null)
  const [dueFor, setDueFor] = useState<EnrollmentListItem | null>(null)
  const [viewing, setViewing] = useState<number>()
  const study = filter.status && STUDY.includes(filter.status) ? filter.status : undefined
  const validity = study ? 'VALID' : filter.status ?? ''

  const columns: ColumnsType<EnrollmentListItem> = [
    {
      title: 'Học viên', width: full ? 190 : undefined,
      render: (_, e) => (
        <>
          {full ? <Link to={`/manage/profiles/${e.userId}`}>{e.fullName}</Link>
            : <Button type="link" className="bravo-inline-link" onClick={() => setViewing(e.enrollmentId)}>{e.fullName}</Button>}
          <div className="bravo-sub">{e.employeeCode}{e.departmentName && ` · ${e.departmentName}`}</div>
        </>
      ),
    },
    ...(showCourse ? [{
      title: 'Khóa / lớp',
      render: (_: unknown, e: EnrollmentListItem) => (
        <>
          <Button type="link" className="bravo-inline-link" onClick={() => setViewing(e.enrollmentId)}>{e.courseCode} – {e.courseName}</Button>
          <div className="bravo-sub">Phiên bản {e.versionNo} · {e.classId ? <>Lớp <Link to={`/classes/${e.classId}`}>{e.classCode}</Link></> : deliveryMode('SELF_PACED')}</div>
        </>
      ),
    }] : []),
    {
      title: 'Nguồn ghi danh', width: 150,
      render: (_, e) => <>{e.sourceLabel}<div className="bravo-sub">{fmtDateTime(e.enrolledAt)}</div></>,
    },
    {
      title: 'Tiến độ', width: 130,
      render: (_, e) => (
        <Tooltip title="Tính theo hoạt động bắt buộc đã hoàn thành">
          <div tabIndex={0}>
            <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} />
            {e.totalActivities > 0 && <div className="bravo-sub">{e.doneActivities}/{e.totalActivities} hoạt động</div>}
          </div>
        </Tooltip>
      ),
    },
    { title: 'Hạn hoàn thành', width: 115, render: (_, e) => <DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" /> },
    { title: 'Trạng thái học', width: 140, render: (_, e) => <LabelTag map={ENROLLMENT_STATUS} code={e.status} /> },
    {
      title: 'Kết quả', width: 100,
      render: (_, e) => (e.result
        ? <>{RESULT_STATUS[e.result]?.[0] ?? e.result}{e.finalScore != null && <div className="bravo-sub">{fmtScore(e.finalScore)} điểm</div>}</>
        : <span className="bravo-sub">Chưa có</span>),
    },
    ...(canManage ? [{
      title: 'Thao tác', width: 88, align: 'right' as const, fixed: 'right' as const,
      render: (_: unknown, e: EnrollmentListItem) => {
        const editable = ACTIVE.includes(e.status)
        return (
          <RowActions name={`ghi danh của ${e.fullName} – ${e.courseCode}`} actions={[
            { label: 'Xem chi tiết', onClick: () => setViewing(e.enrollmentId) },
            { label: 'Xem hồ sơ đào tạo', to: `/manage/profiles/${e.userId}` },
            editable && { label: 'Điều chỉnh hạn', onClick: () => setDueFor(e) },
            editable && { label: 'Rút ghi danh', danger: true, onClick: () => setCancelling(e) },
          ]} />
        )
      },
    }] : []),
  ]

  return (
    <>
      <FilterBar active={active} onClear={clear}
        moreCount={countSet(validity === 'VALID' ? undefined : validity || 'ALL', filter.source, full && filter.deliveryMode, filter.result, filter.enrolledFrom ?? filter.enrolledTo, filter.dueFrom ?? filter.dueTo)}
        more={<>
          <FilterField label="Hiệu lực">
            <Select aria-label="Hiệu lực" value={validity} onChange={(v) => patch({ status: v || undefined })}
              options={[{ value: 'VALID', label: 'Hợp lệ' }, { value: 'WITHDRAWN', label: 'Đã rút' }, { value: 'CANCELLED', label: 'Đã hủy' }, { value: 'EXCLUDED', label: 'Đã rút và đã hủy' }, { value: '', label: 'Tất cả' },
                ...(validity === 'ACTIVE' ? [{ value: 'ACTIVE', label: 'Chưa kết thúc' }] : [])]} />
          </FilterField>
          <FilterField label="Nguồn ghi danh">
            <Select allowClear placeholder="Mọi nguồn" aria-label="Nguồn ghi danh" value={filter.source} onChange={(v) => patch({ source: v })}
              options={Object.entries(ENROLLMENT_SOURCES).map(([value, label]) => ({ value, label }))} />
          </FilterField>
          {full && <FilterField label="Hình thức">
            <Select allowClear placeholder="Mọi hình thức" aria-label="Hình thức" options={DELIVERY_OPTIONS} value={filter.deliveryMode} onChange={(v) => patch({ deliveryMode: v })} />
          </FilterField>}
          <FilterField label="Kết quả">
            <Select allowClear placeholder="Mọi kết quả" aria-label="Kết quả" value={filter.result} onChange={(v) => patch({ result: v })}
              options={[{ value: 'PASSED', label: 'Đạt' }, { value: 'FAILED', label: 'Không đạt' }, { value: 'NONE', label: 'Chưa có kết quả' }]} />
          </FilterField>
          <FilterField label="Ngày ghi danh"><DateRange label="Ngày ghi danh" from={filter.enrolledFrom} to={filter.enrolledTo} onChange={(enrolledFrom, enrolledTo) => patch({ enrolledFrom, enrolledTo })} /></FilterField>
          <FilterField label="Hạn hoàn thành"><DateRange label="Hạn hoàn thành" from={filter.dueFrom} to={filter.dueTo} onChange={(dueFrom, dueTo) => patch({ dueFrom, dueTo })} /></FilterField>
        </>}>
        <SearchBox label="Tìm học viên" placeholder="Tên, tài khoản, mã nhân viên" width={240} value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear placeholder="Trạng thái học" style={{ width: 170 }} value={study} onChange={(v) => patch({ status: v ?? 'VALID' })} aria-label="Trạng thái học"
          options={STUDY.map((value) => ({ value, label: ENROLLMENT_STATUS[value][0] }))} />
        {full && <>
          <CourseSelect value={filter.courseId} onChange={(v) => patch({ courseId: v })} />
          <DepartmentSelect aria-label="Phòng ban" placeholder="Phòng ban" allowClear style={{ width: 190 }} value={filter.departmentId} onChange={(v) => patch({ departmentId: v })} />
        </>}
        <Space size={8}>
          <Switch size="small" checked={!!filter.overdue} onChange={(v) => patch({ overdue: v || undefined })} aria-label="Chỉ quá hạn" />
          Chỉ quá hạn
        </Space>
      </FilterBar>
      {full && <Context filter={filter} patch={patch} />}
      {validity === 'VALID' && !study && (
        <div className="bravo-sub" style={{ marginBottom: 12 }}>
          Đang hiển thị lượt ghi danh hợp lệ, gồm cả lượt đã hoàn thành.{' '}
          <Button type="link" size="small" className="bravo-inline-link" style={{ fontSize: 12 }} onClick={() => patch({ status: undefined })}>Xem cả lượt đã rút, hủy</Button>
        </div>
      )}
      <DataTable rowKey="enrollmentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: full ? 1100 : 1000 }}
        locale={error ? { emptyText: <>Không tải được danh sách: {error.message} <Button size="small" onClick={() => refetch()}>Thử lại</Button></> }
          : emptyTable(active, clear, 'Chưa có ghi danh nào.', 'Không có ghi danh phù hợp bộ lọc.')}
        pagination={pager(filter, data?.total, 'ghi danh', setPage)} />
      <EnrollmentDrawer id={viewing} onClose={() => setViewing(undefined)} />
      {cancelling && <CancelModal enrollment={cancelling} onClose={() => setCancelling(null)} />}
      {dueFor && <DueModal enrollment={dueFor} onClose={() => setDueFor(null)} />}
    </>
  )
}

/** Điều kiện đến từ trang khác (đợt giao, chương trình, lớp) không có ô riêng: hiện thành nhãn bỏ được. */
function Context({ filter: f, patch }: { filter: EnrollmentFilter; patch: FilterState['patch'] }) {
  const { data: paths } = usePaths({ page: 1, pageSize: 100 })
  const path = paths?.items.find((p) => p.learningPathId === f.learningPathId)
  const items: { label: string; off: Partial<EnrollmentFilter> }[] = []
  if (f.batchId) items.push({ label: 'Ghi danh do một đợt giao tạo', off: { batchId: undefined } })
  if (f.learningPathId) items.push({ label: `Người được giao chương trình ${path?.code ?? ''}`, off: { learningPathId: undefined } })
  if (f.classId) items.push({ label: 'Chỉ một lớp', off: { classId: undefined } })
  if (!items.length) return null
  return (
    <Space size={8} wrap style={{ marginBottom: 12 }}>
      {items.map((i) => <Tag key={i.label} closable onClose={(e) => { e.preventDefault(); patch(i.off) }}>{i.label}</Tag>)}
    </Space>
  )
}

function CancelModal({ enrollment, onClose }: { enrollment: EnrollmentListItem; onClose: () => void }) {
  const { cancel } = useEnrollmentActions()
  const { message } = App.useApp()
  const [form] = Form.useForm<{ status: string; reason: string }>()
  return (
    <Modal open title={`Rút ghi danh – ${enrollment.fullName}`} okText="Xác nhận" okButtonProps={{ danger: true }}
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
    <Modal open title={`Điều chỉnh hạn – ${enrollment.fullName} · ${enrollment.courseCode}`} okText="Lưu" onCancel={onClose}
      confirmLoading={setDueDate.isPending} destroyOnHidden
      onOk={() => setDueDate.mutate({ id: enrollment.enrollmentId, dueDate: value ? value.format('YYYY-MM-DD') : null },
        { onSuccess: () => { message.success('Đã đổi hạn'); onClose() } })}>
      <Typography.Paragraph type="secondary">Để trống nếu không đặt hạn. Học viên được thông báo khi hạn thay đổi.</Typography.Paragraph>
      <DatePicker value={value} onChange={setValue} format="DD/MM/YYYY" style={{ width: 200 }}
        disabledDate={(d) => d.isBefore(dayjs(), 'day')} aria-label="Hạn mới" />
    </Modal>
  )
}
