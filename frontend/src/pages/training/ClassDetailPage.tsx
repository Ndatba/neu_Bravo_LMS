import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, DatePicker, Descriptions, Form, Input, InputNumber, Modal, Radio, Result, Select, Space, Spin,
  Switch, Tabs, TimePicker, Timeline, Tooltip, Typography,
} from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import {
  CloseCircleOutlined, DeleteOutlined, EditOutlined, PlusOutlined, TeamOutlined,
} from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useClass, useClassActions, useClassHistory } from '../../api/training'
import { useInstructorCandidates } from '../../api/courses'
import { ApiError } from '../../api/http'
import type { ClassDetail, SessionDto } from '../../api/types'
import HeaderActions from '../../components/HeaderActions'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { instructorNames } from '../../lib/format'
import { AUDIT_ACTIONS, CLASS_STATUS, SESSION_STATUS } from '../../lib/labels'
import dayjs, { APP_TZ, fmtDate, fmtDateTime } from '../../lib/time'
import ReasonModal from '../../components/ReasonModal'
import EnrollmentTable from './EnrollmentTable'
import AttendanceTab from './AttendanceTab'
import TrackingTab from './TrackingTab'

/**
 * Chi tiết lớp học (FR03-03, FR03-04, FR03-11): thông tin lớp, giảng viên lớp, lịch buổi học, kết thúc/hủy lớp.
 * S9: điểm danh (GV lớp, QLĐT), theo dõi học viên × hoạt động, chốt kết quả (QLĐT). QLĐT quản lý lớp; GV được phân công
 * điểm danh và theo dõi.
 */
export default function ClassDetailPage() {
  const id = Number(useParams().id)
  const { data: cls, error, isLoading } = useClass(id)
  const [params, setParams] = useSearchParams()

  if (isLoading) return <Spin style={{ display: 'block', margin: 48 }} />
  if (error || !cls) {
    const status = error instanceof ApiError ? error.status : 0
    return (
      <Result status={status === 403 || status === 404 ? 'warning' : 'error'}
        title={status === 403 ? 'Bạn không phụ trách lớp này' : 'Không tải được lớp'} subTitle={error?.message} />
    )
  }
  return (
    <div className="bravo-stack">
      <InfoCard cls={cls} />
      <Card>
        <Tabs activeKey={params.get('tab') ?? 'sessions'} onChange={(k) => setParams(k === 'sessions' ? {} : { tab: k }, { replace: true })} items={[
          { key: 'sessions', label: `Lịch buổi học (${cls.sessions.filter((s) => s.status !== 'CANCELLED').length})`, children: <Sessions cls={cls} /> },
          { key: 'attendance', label: 'Điểm danh', children: <AttendanceTab cls={cls} />, disabled: cls.status === 'DRAFT' },
          { key: 'tracking', label: 'Theo dõi và kết quả', children: <TrackingTab cls={cls} /> },
          {
            key: 'learners', label: `Học viên (${cls.enrolledCount})`,
            children: <EnrollmentTable classId={cls.classId} canManage={cls.canManage} showCourse={false} />,
          },
          { key: 'instructors', label: `Giảng viên (${cls.instructors.length})`, children: <Instructors cls={cls} /> },
          { key: 'history', label: 'Lịch sử', children: <History id={cls.classId} /> },
        ]} />
      </Card>
    </div>
  )
}

function InfoCard({ cls }: { cls: ClassDetail }) {
  const [dialog, setDialog] = useState<'edit' | 'cancel' | null>(null)
  const act = useClassActions(cls.classId)
  const navigate = useNavigate()
  const { message, modal } = App.useApp()
  const missing = cls.sessionActivities.filter((a) => a.isRequired && a.scheduledCount === 0)

  const complete = () => modal.confirm({
    title: `Kết thúc lớp ${cls.code}?`,
    content: 'Lớp không nhận ghi danh mới, diễn đàn lớp chuyển chỉ đọc. Kết quả từng học viên không tự đánh dấu hoàn thành; chốt ở tab "Theo dõi và kết quả".',
    okText: 'Kết thúc lớp',
    onOk: () => act.complete.mutateAsync(undefined).then(() => message.success('Đã kết thúc lớp')),
  })

  return (
    <>
      <PageHeader
        title={`${cls.code} – ${cls.name}`}
        parents={[cls.canManage ? ['Lớp đào tạo', '/manage/classes'] : ['Lớp đào tạo phụ trách', '/teach/classes']]}
        status={<LabelTag map={CLASS_STATUS} code={cls.status} />}
        actions={cls.canManage && <HeaderActions actions={[
          cls.canComplete && { label: 'Kết thúc lớp', primary: true, onClick: complete },
          (cls.status === 'SCHEDULED' || cls.status === 'IN_PROGRESS') && { label: 'Giao học', icon: <PlusOutlined />, onClick: () => navigate(`/manage/assign/new?kind=CLASS&classId=${cls.classId}`) },
          { label: 'Sửa thông tin', icon: <EditOutlined />, disabled: !cls.isOpen, onClick: () => setDialog('edit') },
          cls.isOpen && { label: 'Hủy lớp', danger: true, onClick: () => setDialog('cancel') },
        ]} />}
      />
      {cls.status === 'DRAFT' && (
        <Alert type="info" showIcon message="Lớp chưa đủ lịch"
          description={missing.length
            ? `Còn hoạt động buổi học bắt buộc chưa có buổi: ${missing.map((a) => a.title).join(', ')}. Lớp tự chuyển “Đã lập lịch” khi đủ.`
            : 'Thêm ít nhất một buổi học để lớp chuyển “Đã lập lịch”.'} />
      )}
      <Card>
      <Descriptions size="small" column={{ xs: 1, md: 3 }}>
        <Descriptions.Item label="Khóa đào tạo">
          {cls.canManage ? <Link to={`/courses/${cls.courseId}`}>{cls.courseCode}</Link> : cls.courseCode} – {cls.courseName} (bản {cls.versionNo})
        </Descriptions.Item>
        <Descriptions.Item label="Thời gian">{fmtDate(cls.startDate)} – {fmtDate(cls.endDate)}</Descriptions.Item>
        <Descriptions.Item label="Học viên">
          {cls.enrolledCount}{cls.capacity ? ` / ${cls.capacity} chỗ` : ' (không giới hạn chỗ)'}
        </Descriptions.Item>
        <Descriptions.Item label="Diễn đàn lớp">
          {cls.forumEnabled ? (cls.forumReadOnly ? 'Bật – chỉ đọc' : 'Bật') : 'Tắt'}
          {' · '}<Link to={`/forum/courses/${cls.courseId}/classes/${cls.classId}`}>Mở diễn đàn</Link>
        </Descriptions.Item>
        <Descriptions.Item label="Giảng viên">
          {cls.instructors.length ? instructorNames(cls.instructors) : 'Chưa phân công'}
        </Descriptions.Item>
      </Descriptions>
      </Card>
      {dialog === 'edit' && <EditClassModal cls={cls} onClose={() => setDialog(null)} />}
      {dialog === 'cancel' && (
        <ReasonModal title={`Hủy lớp ${cls.code}`} okText="Hủy lớp" danger
          warning={`Các buổi chưa diễn ra bị hủy; ${cls.enrolledCount} ghi danh đang hiệu lực chuyển “Đã hủy”. Học viên và giảng viên nhận thông báo. Không hoàn tác được.`}
          loading={act.cancel.isPending} onClose={() => setDialog(null)}
          onSubmit={(reason, close) => act.cancel.mutate(reason, { onSuccess: () => { message.success('Đã hủy lớp'); close() } })} />
      )}
    </>
  )
}

interface EditValues { name: string; range: [Dayjs, Dayjs]; capacity?: number; forumEnabled: boolean }

function EditClassModal({ cls, onClose }: { cls: ClassDetail; onClose: () => void }) {
  const [form] = Form.useForm<EditValues>()
  const act = useClassActions(cls.classId)
  const { message } = App.useApp()
  return (
    <Modal open title="Sửa thông tin lớp" okText="Lưu" onOk={form.submit}
      confirmLoading={act.update.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical"
        initialValues={{ name: cls.name, range: [dayjs(cls.startDate), dayjs(cls.endDate)], capacity: cls.capacity ?? undefined, forumEnabled: cls.forumEnabled }}
        onFinish={(v) => act.update.mutate({
          name: v.name, startDate: v.range[0].format('YYYY-MM-DD'), endDate: v.range[1].format('YYYY-MM-DD'),
          capacity: v.capacity ?? null, forumEnabled: v.forumEnabled,
        }, { onSuccess: () => { message.success('Đã lưu'); onClose() } })}>
        <Form.Item label="Mã lớp"><Input value={cls.code} disabled /></Form.Item>
        <Form.Item name="name" label="Tên lớp" rules={[{ required: true, whitespace: true, max: 250 }]}><Input /></Form.Item>
        <Form.Item name="range" label="Thời gian lớp" rules={[{ required: true }]}
          extra="Mọi buổi học chưa hủy phải nằm trong khoảng mới.">
          <DatePicker.RangePicker format="DD/MM/YYYY" />
        </Form.Item>
        <Space size={24} wrap>
          <Form.Item name="capacity" label="Sức chứa" extra={`Không nhỏ hơn số học viên hiện có (${cls.enrolledCount})`}>
            <InputNumber min={Math.max(1, cls.enrolledCount)} max={10000} style={{ width: 160 }} />
          </Form.Item>
          <Form.Item name="forumEnabled" label="Diễn đàn riêng của lớp" valuePropName="checked"><Switch /></Form.Item>
        </Space>
      </Form>
    </Modal>
  )
}

function Sessions({ cls }: { cls: ClassDetail }) {
  const [editing, setEditing] = useState<SessionDto | 'new' | null>(null)
  const [cancelling, setCancelling] = useState<SessionDto | null>(null)
  const act = useClassActions(cls.classId)
  const { message, modal } = App.useApp()
  const manage = cls.canManage && cls.isOpen

  const remove = (s: SessionDto) => modal.confirm({
    title: 'Xóa buổi học nhập nhầm?',
    content: 'Chỉ xóa được buổi chưa có điểm danh. Buổi đã thông báo cho học viên nên dùng "Hủy buổi" để giữ lịch sử.',
    okText: 'Xóa', okButtonProps: { danger: true },
    onOk: () => act.deleteSession.mutateAsync(s.sessionId).then(() => message.success('Đã xóa buổi học')),
  })

  const columns: ColumnsType<SessionDto> = [
    {
      title: 'Thời gian', width: 190,
      render: (_, s) => (
        <>
          <Typography.Text delete={s.status === 'CANCELLED'}>{dayjs.utc(s.startTime).tz(APP_TZ).format('dd DD/MM/YYYY')}</Typography.Text>
          <div className="bravo-sub">{dayjs.utc(s.startTime).tz(APP_TZ).format('HH:mm')} – {dayjs.utc(s.endTime).tz(APP_TZ).format('HH:mm')}</div>
        </>
      ),
    },
    { title: 'Hoạt động', dataIndex: 'activityTitle' },
    { title: 'Giảng viên', dataIndex: 'instructorName', width: 170 },
    {
      title: 'Địa điểm', width: 220,
      render: (_, s) => (
        <>
          {s.location && <div>{s.location}</div>}
          {s.meetingUrl && <a href={s.meetingUrl} target="_blank" rel="noreferrer">Link họp trực tuyến</a>}
          {s.preparation && <div className="bravo-sub">Chuẩn bị: {s.preparation}</div>}
        </>
      ),
    },
    { title: 'Trạng thái', width: 110, render: (_, s) => <LabelTag map={SESSION_STATUS} code={s.status} /> },
    ...(manage ? [{
      title: 'Thao tác', width: 120, align: 'right' as const,
      render: (_: unknown, s: SessionDto) => s.status === 'PLANNED' && (
        <Space size={0}>
          <Tooltip title="Sửa"><Button type="text" size="small" icon={<EditOutlined />} aria-label={`Sửa buổi ${fmtDateTime(s.startTime)}`} onClick={() => setEditing(s)} /></Tooltip>
          <Tooltip title="Hủy buổi"><Button type="text" size="small" icon={<CloseCircleOutlined />} aria-label={`Hủy buổi ${fmtDateTime(s.startTime)}`} onClick={() => setCancelling(s)} /></Tooltip>
          {s.attendanceCount === 0 && (
            <Tooltip title="Xóa (nhập nhầm)"><Button type="text" size="small" danger icon={<DeleteOutlined />} aria-label={`Xóa buổi ${fmtDateTime(s.startTime)}`} onClick={() => remove(s)} /></Tooltip>
          )}
        </Space>
      ),
    }] : []),
  ]

  return (
    <>
      <div className="bravo-filter-bar">
        {manage && (
          <>
            <Button icon={<PlusOutlined />} disabled={cls.instructors.length === 0} onClick={() => setEditing('new')}>Thêm buổi học</Button>
            {cls.instructors.length === 0 && <span className="bravo-sub">Phân công giảng viên lớp trước khi thêm buổi.</span>}
          </>
        )}
        <span className="bravo-sub">
          {cls.sessionActivities.map((a) => `${a.title}${a.isRequired ? '' : ' (tùy chọn)'}: ${a.scheduledCount ? `${a.scheduledCount} buổi` : 'chưa có buổi'}`).join(' · ')}
        </span>
      </div>
      <DataTable rowKey="sessionId" size="small" pagination={false} columns={columns} dataSource={cls.sessions} scroll={{ x: 1000 }}
        locale={{ emptyText: 'Chưa có buổi học nào.' }} />
      {editing && <SessionModal cls={cls} session={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
      {cancelling && (
        <ReasonModal title={`Hủy buổi ${fmtDateTime(cancelling.startTime)}`} okText="Hủy buổi" danger
          warning="Học viên của lớp và giảng viên buổi nhận thông báo." loading={act.cancelSession.isPending}
          onClose={() => setCancelling(null)}
          onSubmit={(reason, close) => act.cancelSession.mutate({ sessionId: cancelling.sessionId, reason },
            { onSuccess: () => { message.success('Đã hủy buổi học'); close() } })} />
      )}
    </>
  )
}

interface SessionValues {
  activityId: number
  instructorId: number
  day: Dayjs
  time: [Dayjs, Dayjs]
  location?: string
  meetingUrl?: string
  preparation?: string
}

/** Giờ địa phương (Việt Nam) của ngày + giờ đã chọn → chuỗi UTC gửi máy chủ. */
const toUtc = (day: Dayjs, time: Dayjs) => dayjs.tz(`${day.format('YYYY-MM-DD')} ${time.format('HH:mm')}`, APP_TZ).toISOString()

function SessionModal({ cls, session, onClose }: { cls: ClassDetail; session?: SessionDto; onClose: () => void }) {
  const [form] = Form.useForm<SessionValues>()
  const act = useClassActions(cls.classId)
  const { message } = App.useApp()
  const local = (v: string) => dayjs.utc(v).tz(APP_TZ)
  const first = dayjs(cls.startDate)
  const last = dayjs(cls.endDate)

  return (
    <Modal open width={620} title={session ? 'Sửa buổi học' : 'Thêm buổi học'} okText="Lưu" onOk={form.submit}
      confirmLoading={act.saveSession.isPending} onCancel={onClose} destroyOnHidden maskClosable={false}>
      <Form form={form} layout="vertical"
        initialValues={session
          ? {
            activityId: session.activityId, instructorId: session.instructorId,
            day: dayjs(local(session.startTime).format('YYYY-MM-DD')),
            time: [dayjs(local(session.startTime).format('HH:mm'), 'HH:mm'), dayjs(local(session.endTime).format('HH:mm'), 'HH:mm')],
            location: session.location ?? undefined, meetingUrl: session.meetingUrl ?? undefined, preparation: session.preparation ?? undefined,
          }
          : {
            activityId: cls.sessionActivities.find((a) => a.isRequired && a.scheduledCount === 0)?.activityId ?? cls.sessionActivities[0]?.activityId,
            instructorId: cls.instructors.find((i) => i.isPrimary)?.userId ?? cls.instructors[0]?.userId,
          }}
        onFinish={(v) => act.saveSession.mutate({
          sessionId: session?.sessionId, activityId: v.activityId, instructorId: v.instructorId,
          startTime: toUtc(v.day, v.time[0]), endTime: toUtc(v.day, v.time[1]),
          location: v.location?.trim() || null, meetingUrl: v.meetingUrl?.trim() || null, preparation: v.preparation?.trim() || null,
        }, { onSuccess: () => { message.success('Đã lưu buổi học'); onClose() } })}>
        <Form.Item name="activityId" label="Hoạt động buổi học" rules={[{ required: true }]}
          extra="Một hoạt động có thể có nhiều buổi (buổi chính, buổi bù).">
          <Select options={cls.sessionActivities.map((a) => ({ value: a.activityId, label: `${a.moduleTitle} › ${a.title}${a.isRequired ? '' : ' (tùy chọn)'}` }))} />
        </Form.Item>
        <Form.Item name="instructorId" label="Giảng viên buổi" rules={[{ required: true }]} extra="Chọn trong danh sách giảng viên của lớp.">
          <Select options={cls.instructors.map((i) => ({ value: i.userId, label: i.fullName }))} />
        </Form.Item>
        <Space size={16} wrap>
          <Form.Item name="day" label="Ngày" rules={[{ required: true, message: 'Chọn ngày' }]}>
            <DatePicker format="DD/MM/YYYY" disabledDate={(d) => d.isBefore(first, 'day') || d.isAfter(last, 'day')}
              defaultPickerValue={first} />
          </Form.Item>
          <Form.Item name="time" label="Giờ (giờ Việt Nam)" rules={[{ required: true, message: 'Chọn giờ bắt đầu và kết thúc' },
            { validator: (_, t?: [Dayjs, Dayjs]) => (!t || t[1].isAfter(t[0]) ? Promise.resolve() : Promise.reject(new Error('Giờ kết thúc phải sau giờ bắt đầu'))) }]}>
            <TimePicker.RangePicker format="HH:mm" minuteStep={15} />
          </Form.Item>
        </Space>
        <Form.Item name="location" label="Phòng học" dependencies={['meetingUrl']}
          rules={[({ getFieldValue }) => ({
            validator: (_, v?: string) => (v?.trim() || getFieldValue('meetingUrl')?.trim()
              ? Promise.resolve() : Promise.reject(new Error('Nhập phòng học hoặc link họp'))),
          })]}>
          <Input maxLength={300} placeholder="Ví dụ: Phòng 301 – Tòa nhà BRAVO" />
        </Form.Item>
        <Form.Item name="meetingUrl" label="Link họp trực tuyến" rules={[{ type: 'url', message: 'Địa chỉ không hợp lệ' }]}>
          <Input maxLength={500} placeholder="https://…" />
        </Form.Item>
        <Form.Item name="preparation" label="Yêu cầu chuẩn bị"><Input.TextArea rows={2} maxLength={1000} /></Form.Item>
      </Form>
    </Modal>
  )
}

function Instructors({ cls }: { cls: ClassDetail }) {
  const [editing, setEditing] = useState(false)
  return (
    <>
      {cls.instructors.length === 0
        ? <Typography.Paragraph type="secondary">Chưa phân công giảng viên lớp.</Typography.Paragraph>
        : (
          <ul style={{ paddingLeft: 20 }}>
            {cls.instructors.map((i) => <li key={i.userId}>{i.fullName}{i.isPrimary && ' (chính)'} · {i.username}</li>)}
          </ul>
        )}
      <Typography.Paragraph type="secondary">
        Giảng viên lớp dạy và đánh giá học viên của lớp; khác với giảng viên phụ trách nội dung khóa.
      </Typography.Paragraph>
      {cls.canManage && cls.isOpen && <Button icon={<TeamOutlined />} onClick={() => setEditing(true)}>Phân công giảng viên lớp</Button>}
      {editing && <InstructorsModal cls={cls} onClose={() => setEditing(false)} />}
    </>
  )
}

function InstructorsModal({ cls, onClose }: { cls: ClassDetail; onClose: () => void }) {
  const { data: candidates = [], isLoading } = useInstructorCandidates()
  const act = useClassActions(cls.classId)
  const [ids, setIds] = useState<number[]>(cls.instructors.map((i) => i.userId))
  const [primary, setPrimary] = useState<number | undefined>(cls.instructors.find((i) => i.isPrimary)?.userId)
  const { message } = App.useApp()
  const nameOf = (id: number) => candidates.find((c) => c.userId === id)?.fullName ?? cls.instructors.find((i) => i.userId === id)?.fullName ?? `#${id}`

  return (
    <Modal open title="Phân công giảng viên lớp" okText="Lưu" confirmLoading={act.setInstructors.isPending} onCancel={onClose}
      onOk={() => act.setInstructors.mutate(ids.map((userId) => ({ userId, isPrimary: userId === primary })), {
        onSuccess: () => { message.success('Đã cập nhật; giảng viên mới nhận được thông báo'); onClose() },
      })}>
      <Select mode="multiple" style={{ width: '100%' }} loading={isLoading} value={ids} optionFilterProp="label" placeholder="Chọn giảng viên" aria-label="Giảng viên"
        options={candidates.map((c) => ({ value: c.userId, label: `${c.fullName} (${c.username})` }))}
        onChange={(v: number[]) => {
          setIds(v)
          if (primary && !v.includes(primary)) setPrimary(undefined)
          if (!primary && v.length === 1) setPrimary(v[0])
        }} />
      {ids.length > 0 && (
        <div style={{ marginTop: 16 }}>
          <Typography.Text strong id="class-primary-label">Giảng viên chính</Typography.Text>
          <Radio.Group aria-labelledby="class-primary-label" value={primary} onChange={(e) => setPrimary(e.target.value)} style={{ display: 'flex', flexDirection: 'column', gap: 4, marginTop: 8 }}>
            {ids.map((id) => <Radio key={id} value={id}>{nameOf(id)}</Radio>)}
          </Radio.Group>
        </div>
      )}
    </Modal>
  )
}

function History({ id }: { id: number }) {
  const { data = [], isLoading } = useClassHistory(id, true)
  if (isLoading) return <Spin />
  return (
    <Timeline items={data.map((h) => ({
      children: (
        <>
          <Typography.Text strong>{AUDIT_ACTIONS[h.action] ?? h.action}</Typography.Text>
          {' · '}{h.userName ?? 'Hệ thống'}{' · '}<Typography.Text type="secondary">{fmtDateTime(h.at)}</Typography.Text>
          {h.note && <div style={{ whiteSpace: 'pre-line' }}>{h.note}</div>}
        </>
      ),
    }))} />
  )
}
