import { useEffect, useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, Descriptions, Empty, Form, Input, InputNumber, Modal, Result, Select, Space, Spin, Switch, Table,
  Tooltip, Typography,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import {
  ArrowDownOutlined, ArrowUpOutlined, CheckCircleOutlined, DeleteOutlined, EditOutlined, StopOutlined,
} from '@ant-design/icons'
import { usePath, usePathActions } from '../../api/training'
import PathProgressCard from './PathProgressCard'
import { useCourses } from '../../api/courses'
import { ApiError } from '../../api/http'
import type { PathCourseDto, PathCourseItem, PathDetail } from '../../api/types'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { PATH_STATUS } from '../../lib/labels'

/** FR03-01: chi tiết chương trình — thông tin, danh sách khóa (thứ tự, bắt buộc, tiên quyết, công nhận kết quả cũ), áp dụng. */
export default function PathDetailPage() {
  const id = Number(useParams().id)
  const { data: path, error, isLoading } = usePath(id)
  if (isLoading) return <Spin style={{ display: 'block', margin: 48 }} />
  if (error || !path) {
    return <Result status={error instanceof ApiError && error.status === 404 ? '404' : 'error'} title="Không tải được chương trình"
      subTitle={error?.message} extra={<Link to="/manage/paths">Về danh sách</Link>} />
  }
  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <InfoCard path={path} />
      <CoursesCard path={path} />
      {path.assignedCount > 0 && <PathProgressCard path={path} />}
    </Space>
  )
}

function InfoCard({ path }: { path: PathDetail }) {
  const act = usePathActions(path.learningPathId)
  const { message, modal } = App.useApp()
  const [editing, setEditing] = useState(false)
  const archived = path.status === 'ARCHIVED'

  const activate = () => act.activate.mutate(undefined, {
    onSuccess: () => message.success(archived ? 'Đã áp dụng lại chương trình' : 'Chương trình đã được áp dụng, có thể giao cho nhân viên'),
    onError: (e) => message.error(e.message),
  })
  const archive = () => modal.confirm({
    title: 'Ngừng áp dụng chương trình?',
    content: 'Không giao mới được nữa. Nhân viên đã được giao vẫn học tiếp và tiến độ vẫn được tính.',
    okText: 'Ngừng áp dụng', okButtonProps: { danger: true }, cancelText: 'Hủy',
    onOk: () => act.archive.mutateAsync(undefined).then(() => message.success('Đã ngừng áp dụng')),
  })

  return (
    <Card
      title={<Space wrap><span>{path.code} – {path.name}</span><LabelTag map={PATH_STATUS} code={path.status} /></Space>}
      extra={<Link to="/manage/paths">Danh sách chương trình</Link>}
    >
      <Descriptions size="small" column={{ xs: 1, md: 3 }}>
        <Descriptions.Item label="Hạn mặc định">{path.defaultDurationDays ? `${path.defaultDurationDays} ngày` : 'Không đặt'}</Descriptions.Item>
        <Descriptions.Item label="Số khóa">{path.courses.length} ({path.courses.filter((c) => c.isRequired).length} bắt buộc)</Descriptions.Item>
        <Descriptions.Item label="Đã giao">{path.assignedCount} nhân viên</Descriptions.Item>
        {path.description && (
          <Descriptions.Item label="Mô tả" span={3}>
            <Typography.Paragraph style={{ whiteSpace: 'pre-line', margin: 0 }}>{path.description}</Typography.Paragraph>
          </Descriptions.Item>
        )}
      </Descriptions>
      {path.status !== 'ACTIVE' && path.activationIssues.length > 0 && (
        <Alert type="warning" showIcon style={{ marginTop: 12 }} message="Chưa đủ điều kiện áp dụng"
          description={<ul style={{ margin: 0, paddingLeft: 20 }}>{path.activationIssues.map((m) => <li key={m}>{m}</li>)}</ul>} />
      )}
      <Space wrap style={{ marginTop: 12 }}>
        <Button icon={<EditOutlined />} disabled={archived} onClick={() => setEditing(true)}>Sửa thông tin</Button>
        {path.status !== 'ACTIVE' && (
          <Button type="primary" icon={<CheckCircleOutlined />} loading={act.activate.isPending}
            disabled={path.activationIssues.length > 0} onClick={activate}>
            {archived ? 'Áp dụng lại' : 'Áp dụng chương trình'}
          </Button>
        )}
        {path.status !== 'ARCHIVED' && <Button danger icon={<StopOutlined />} onClick={archive}>Ngừng áp dụng</Button>}
      </Space>
      {editing && <EditPathModal path={path} onClose={() => setEditing(false)} />}
    </Card>
  )
}

function EditPathModal({ path, onClose }: { path: PathDetail; onClose: () => void }) {
  const [form] = Form.useForm()
  const act = usePathActions(path.learningPathId)
  const { message } = App.useApp()
  return (
    <Modal open title="Sửa thông tin chương trình" okText="Lưu" cancelText="Hủy" onOk={form.submit}
      confirmLoading={act.update.isPending} onCancel={onClose} destroyOnClose>
      <Form form={form} layout="vertical" initialValues={path}
        onFinish={(v) => act.update.mutate(
          { name: v.name, description: v.description || null, defaultDurationDays: v.defaultDurationDays ?? null },
          { onSuccess: () => { message.success('Đã lưu'); onClose() } })}>
        <Form.Item label="Mã chương trình"><Input value={path.code} disabled /></Form.Item>
        <Form.Item name="name" label="Tên chương trình" rules={[{ required: true, whitespace: true, max: 250 }]}><Input /></Form.Item>
        <Form.Item name="defaultDurationDays" label="Hạn hoàn thành mặc định (ngày)"><InputNumber min={1} max={3650} style={{ width: 200 }} /></Form.Item>
        <Form.Item name="description" label="Mô tả, mục tiêu"><Input.TextArea rows={4} /></Form.Item>
      </Form>
    </Modal>
  )
}

type Row = PathCourseItem & { code: string; name: string; deliveryMode: string; publishedVersionNo?: number | null; courseStatus: string }

const toRow = (c: PathCourseDto): Row => ({
  courseId: c.courseId, isRequired: c.isRequired, prerequisiteCourseId: c.prerequisiteCourseId ?? null,
  acceptPriorResult: c.acceptPriorResult, code: c.code, name: c.name, deliveryMode: c.deliveryMode,
  publishedVersionNo: c.publishedVersionNo, courseStatus: c.courseStatus,
})

/** Bỏ tiên quyết không còn hợp lệ (khóa tiên quyết bị xóa hoặc không còn đứng trước). */
const fixPrerequisites = (rows: Row[]) => rows.map((r, i) =>
  r.prerequisiteCourseId && !rows.slice(0, i).some((x) => x.courseId === r.prerequisiteCourseId) ? { ...r, prerequisiteCourseId: null } : r)

function CoursesCard({ path }: { path: PathDetail }) {
  const act = usePathActions(path.learningPathId)
  const { message } = App.useApp()
  const [rows, setRows] = useState<Row[]>(() => path.courses.map(toRow))
  const [dirty, setDirty] = useState(false)
  const { data: courseList, isLoading } = useCourses({ page: 1, pageSize: 200, status: 'ACTIVE' })
  const locked = path.coursesLocked

  // Dữ liệu mới từ máy chủ (sau khi lưu) thay cho bản đang sửa
  useEffect(() => {
    setRows(path.courses.map(toRow))
    setDirty(false)
  }, [path])

  const change = (next: Row[]) => {
    setRows(fixPrerequisites(next))
    setDirty(true)
  }
  const patchRow = (courseId: number, p: Partial<Row>) => change(rows.map((r) => (r.courseId === courseId ? { ...r, ...p } : r)))
  const move = (index: number, delta: number) => {
    const next = [...rows]
    const [item] = next.splice(index, 1)
    next.splice(index + delta, 0, item)
    change(next)
  }
  const addable = useMemo(
    () => (courseList?.items ?? []).filter((c) => !rows.some((r) => r.courseId === c.courseId)),
    [courseList, rows])

  const columns: ColumnsType<Row> = [
    { title: '#', width: 48, render: (_, __, i) => i + 1 },
    {
      title: 'Khóa học',
      render: (_, r) => (
        <>
          <Link to={`/courses/${r.courseId}`}>{r.code}</Link> – {r.name}
          <div style={{ marginTop: 2 }}>
            <StatusTag code={r.deliveryMode} />
            {r.publishedVersionNo
              ? <Typography.Text type="secondary" style={{ fontSize: 12 }}>Bản xuất bản: {r.publishedVersionNo}</Typography.Text>
              : <Typography.Text type="danger" style={{ fontSize: 12 }}>Chưa có bản xuất bản</Typography.Text>}
          </div>
        </>
      ),
    },
    {
      title: 'Bắt buộc', width: 90, align: 'center',
      render: (_, r) => <Switch size="small" checked={r.isRequired} disabled={locked} aria-label={`Bắt buộc: ${r.code}`}
        onChange={(v) => patchRow(r.courseId, { isRequired: v })} />,
    },
    {
      title: 'Tiên quyết', width: 200,
      render: (_, r, i) => (
        <Select size="small" allowClear placeholder="Không" style={{ width: '100%' }} disabled={locked || i === 0}
          value={r.prerequisiteCourseId ?? undefined} aria-label={`Khóa tiên quyết của ${r.code}`}
          onChange={(v) => patchRow(r.courseId, { prerequisiteCourseId: v ?? null })}
          options={rows.slice(0, i).map((x) => ({ value: x.courseId, label: x.code }))} />
      ),
    },
    {
      title: <Tooltip title="Nhân viên đã Đạt khóa này trước ngày được giao thì được công nhận, không phải học lại (BR-16)">Công nhận kết quả cũ</Tooltip>,
      width: 130, align: 'center',
      render: (_, r) => <Switch size="small" checked={r.acceptPriorResult} disabled={locked} aria-label={`Công nhận kết quả cũ: ${r.code}`}
        onChange={(v) => patchRow(r.courseId, { acceptPriorResult: v })} />,
    },
    ...(locked ? [] : [{
      title: '', width: 120, align: 'right' as const,
      render: (_: unknown, r: Row, i: number) => (
        <Space size={0}>
          <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={i === 0} aria-label="Lên" onClick={() => move(i, -1)} />
          <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={i === rows.length - 1} aria-label="Xuống" onClick={() => move(i, 1)} />
          <Button type="text" size="small" danger icon={<DeleteOutlined />} aria-label={`Bỏ ${r.code}`}
            onClick={() => change(rows.filter((x) => x.courseId !== r.courseId))} />
        </Space>
      ),
    }]),
  ]

  const save = () => act.setCourses.mutate(
    rows.map(({ courseId, isRequired, prerequisiteCourseId, acceptPriorResult }) => ({ courseId, isRequired, prerequisiteCourseId, acceptPriorResult })),
    { onSuccess: () => message.success('Đã lưu danh sách khóa') })

  return (
    <Card title="Khóa học trong chương trình"
      extra={!locked && (
        <Space>
          {dirty && <Button onClick={() => { setRows(path.courses.map(toRow)); setDirty(false) }}>Hoàn tác</Button>}
          <Button type="primary" disabled={!dirty} loading={act.setCourses.isPending} onClick={save}>Lưu danh sách</Button>
        </Space>
      )}>
      {locked && (
        <Alert type="info" showIcon style={{ marginBottom: 12 }} message={path.status === 'ARCHIVED'
          ? 'Chương trình đã ngừng áp dụng nên không sửa được danh sách khóa.'
          : `Chương trình đã giao cho ${path.assignedCount} nhân viên nên danh sách khóa được giữ cố định. Muốn đổi khóa, hãy tạo chương trình mới.`} />
      )}
      {!locked && (
        <Select showSearch loading={isLoading} placeholder="Thêm khóa học vào chương trình…" style={{ width: 420, marginBottom: 12 }}
          value={null} optionFilterProp="label" aria-label="Thêm khóa học"
          options={addable.map((c) => ({ value: c.courseId, label: `${c.code} – ${c.name}${c.publishedVersionNo ? '' : ' (chưa xuất bản)'}` }))}
          onChange={(courseId: number) => {
            const c = addable.find((x) => x.courseId === courseId)
            if (!c) return
            change([...rows, {
              courseId, isRequired: true, prerequisiteCourseId: null, acceptPriorResult: true,
              code: c.code, name: c.name, deliveryMode: c.deliveryMode, publishedVersionNo: c.publishedVersionNo, courseStatus: c.status,
            }])
          }} />
      )}
      <Table rowKey="courseId" size="small" pagination={false} columns={columns} dataSource={rows}
        locale={{ emptyText: <Empty description="Chưa có khóa học nào" /> }} />
      <Typography.Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
        Thứ tự là gợi ý học. Khóa tiên quyết phải đứng trước khóa cần nó. Chương trình tham chiếu khóa học (không phải phiên bản):
        kết quả Đạt ở bất kỳ phiên bản nào đều được tính.
      </Typography.Paragraph>
    </Card>
  )
}
