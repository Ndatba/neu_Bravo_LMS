import { useMemo, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, Col, Dropdown, Empty, Form, Input, InputNumber, Modal, Row, Space, Spin, Tag, Tooltip, Typography,
} from 'antd'
import {
  ArrowDownOutlined, ArrowLeftOutlined, ArrowUpOutlined, DeleteOutlined, EditOutlined, PlusOutlined,
} from '@ant-design/icons'
import { useOutline, useOutlineMutations } from '../../api/courses'
import type { ActivityDto, ModuleDto, UpdateVersionRequest, VersionOutline } from '../../api/types'
import ActivityIcon from '../../components/ActivityIcon'
import { ACTIVITY_TYPES, VERSION_STATUS } from '../../lib/labels'
import ActivityForm from './ActivityForm'
import ReviewActions from './ReviewActions'

export type Selection =
  | { kind: 'activity'; id: number }
  | { kind: 'new'; moduleId: number; type: string }
  | null

/**
 * Trình soạn khóa học (FR02-04 → FR02-06): cây chương – hoạt động bên trái, form chi tiết bên phải.
 * Đổi thứ tự bằng nút lên/xuống. Phiên bản không ở trạng thái Nháp chỉ xem.
 */
export default function CourseEditorPage() {
  const params = useParams()
  const courseId = Number(params.id)
  const vid = Number(params.vid)
  const { data: outline, isLoading, error } = useOutline(vid)
  const ops = useOutlineMutations(vid)
  const [selected, setSelected] = useState<Selection>(null)
  const [renaming, setRenaming] = useState<ModuleDto | 'new' | null>(null)
  const { modal, message } = App.useApp()

  const activityById = useMemo(() => {
    const map = new Map<number, ActivityDto>()
    outline?.modules.forEach((m) => m.activities.forEach((a) => map.set(a.activityId, a)))
    return map
  }, [outline])

  if (isLoading) return <Spin />
  if (error || !outline) return <Alert type="error" showIcon message={error?.message ?? 'Không tải được nội dung'} />

  const edit = outline.canEdit
  const typeOptions = Object.entries(ACTIVITY_TYPES)
    .filter(([t]) => t !== 'SESSION' || outline.deliveryMode === 'BLENDED')
    .map(([key, label]) => ({ key, label, icon: <ActivityIcon type={key} /> }))
  const [statusLabel, statusColor] = VERSION_STATUS[outline.status] ?? [outline.status, 'default']

  const confirmDeleteModule = (m: ModuleDto) =>
    modal.confirm({
      title: `Xóa chương "${m.title}"?`,
      content: m.activities.length ? `Chương có ${m.activities.length} hoạt động; tất cả sẽ bị xóa.` : undefined,
      okText: 'Xóa', okButtonProps: { danger: true }, cancelText: 'Hủy',
      onOk: () => ops.deleteModule.mutateAsync(m.moduleId).then(() => {
        if (selected?.kind === 'activity' && m.activities.some((a) => a.activityId === selected.id)) setSelected(null)
      }),
    })

  const confirmDeleteActivity = (a: ActivityDto) =>
    modal.confirm({
      title: `Xóa hoạt động "${a.title}"?`,
      content: 'Hoạt động nhận nó làm tiên quyết sẽ không còn điều kiện tiên quyết.',
      okText: 'Xóa', okButtonProps: { danger: true }, cancelText: 'Hủy',
      onOk: () => ops.deleteActivity.mutateAsync(a.activityId).then(() => setSelected(null)),
    })

  const selectedActivity = selected?.kind === 'activity' ? activityById.get(selected.id) : undefined

  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Card size="small">
        <Space wrap style={{ width: '100%', justifyContent: 'space-between' }}>
          <Space wrap>
            <Link to={`/courses/${courseId}`}><Button type="text" icon={<ArrowLeftOutlined />} aria-label="Về khóa học" /></Link>
            <Typography.Title level={4} style={{ margin: 0 }}>{outline.courseCode} — {outline.courseName}</Typography.Title>
            <Tag>v{outline.versionNo}</Tag>
            <Tag color={statusColor}>{statusLabel}</Tag>
            <Tag>{outline.deliveryMode === 'BLENDED' ? 'Blended' : 'Self-paced'}</Tag>
          </Space>
          <ReviewActions outline={outline} onSelectActivity={(id) => setSelected({ kind: 'activity', id })} />
        </Space>
        {!edit && (
          <Alert style={{ marginTop: 12 }} type="info" showIcon
            message={outline.status === 'PENDING'
              ? 'Phiên bản đang chờ duyệt nên chỉ xem được. QLĐT xem nội dung, câu hỏi rồi quyết định xuất bản hoặc yêu cầu chỉnh sửa.'
              : 'Phiên bản đã xuất bản hoặc lưu trữ nên chỉ xem được. Muốn thay đổi, hãy tạo phiên bản mới ở trang khóa học.'} />
        )}
        {outline.reviewNote && (
          <Alert style={{ marginTop: 12 }} type={outline.status === 'DRAFT' ? 'warning' : 'success'} showIcon
            message={outline.status === 'DRAFT' ? 'QLĐT yêu cầu chỉnh sửa' : 'Ghi chú duyệt'} description={outline.reviewNote} />
        )}
        <VersionSettings outline={outline} readOnly={!edit}
          onSave={(v) => ops.updateVersion.mutate(v, { onSuccess: () => message.success('Đã lưu thông tin phiên bản') })}
          saving={ops.updateVersion.isPending} />
      </Card>

      <Row gutter={[16, 16]}>
        <Col xs={24} xl={9}>
          <Card title="Cấu trúc khóa học" size="small"
            extra={edit && <Button size="small" icon={<PlusOutlined />} onClick={() => setRenaming('new')}>Thêm chương</Button>}>
            {outline.modules.length === 0 && <Empty description="Chưa có chương nào" />}
            {outline.modules.map((m, mi) => (
              <div key={m.moduleId} style={{ marginBottom: 16 }}>
                <div style={{ background: '#fafafa', padding: '6px 8px', borderRadius: 6 }}>
                  <Typography.Text strong style={{ display: 'block' }}>Chương {mi + 1}. {m.title}</Typography.Text>
                  {edit && (
                    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'flex-end', gap: 2, flexWrap: 'wrap', marginTop: 4 }}>
                      <MoveButtons first={mi === 0} last={mi === outline.modules.length - 1} label={m.title}
                        onMove={(direction) => ops.moveModule.mutate({ id: m.moduleId, direction })} />
                      <Tooltip title="Đổi tên"><Button size="small" type="text" icon={<EditOutlined />} aria-label={`Đổi tên ${m.title}`} onClick={() => setRenaming(m)} /></Tooltip>
                      <Tooltip title="Xóa chương"><Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={`Xóa ${m.title}`} onClick={() => confirmDeleteModule(m)} /></Tooltip>
                      <Dropdown trigger={['click']} menu={{ items: typeOptions, onClick: ({ key }) => setSelected({ kind: 'new', moduleId: m.moduleId, type: key }) }}>
                        <Button size="small" icon={<PlusOutlined />}>Hoạt động</Button>
                      </Dropdown>
                    </div>
                  )}
                </div>
                {m.activities.length === 0 && <Typography.Text type="secondary" style={{ display: 'block', padding: '6px 12px' }}>Chưa có hoạt động</Typography.Text>}
                {m.activities.map((a, ai) => {
                  const active = selected?.kind === 'activity' && selected.id === a.activityId
                  return (
                    <div key={a.activityId}
                      style={{
                        display: 'flex', alignItems: 'center', gap: 6, padding: '6px 8px 6px 16px', cursor: 'pointer', borderRadius: 6,
                        background: active ? '#fff1f0' : undefined,
                      }}
                      onClick={() => setSelected({ kind: 'activity', id: a.activityId })}
                      role="button" tabIndex={0}
                      onKeyDown={(e) => { if (e.key === 'Enter') setSelected({ kind: 'activity', id: a.activityId }) }}>
                      <ActivityIcon type={a.activityType} />
                      <span style={{ flex: 1 }}>
                        {a.title}
                        {!a.isRequired && <Typography.Text type="secondary"> (tùy chọn)</Typography.Text>}
                        {a.prerequisiteActivityId && (
                          <Typography.Text type="secondary" style={{ fontSize: 12, display: 'block' }}>
                            Sau: {activityById.get(a.prerequisiteActivityId)?.title}
                          </Typography.Text>
                        )}
                      </span>
                      {edit && (
                        <span onClick={(e) => e.stopPropagation()}>
                          <MoveButtons first={ai === 0} last={ai === m.activities.length - 1} label={a.title}
                            onMove={(direction) => ops.moveActivity.mutate({ id: a.activityId, direction })} />
                          <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={`Xóa ${a.title}`} onClick={() => confirmDeleteActivity(a)} />
                        </span>
                      )}
                    </div>
                  )
                })}
              </div>
            ))}
          </Card>
        </Col>
        <Col xs={24} xl={15}>
          {selected?.kind === 'new' && (
            <ActivityForm key={`new-${selected.moduleId}-${selected.type}`} outline={outline} moduleId={selected.moduleId}
              type={selected.type} readOnly={!edit} onSaved={(id) => setSelected({ kind: 'activity', id })} onCancel={() => setSelected(null)} />
          )}
          {selectedActivity && (
            <ActivityForm key={`a-${selectedActivity.activityId}`} outline={outline} moduleId={selectedActivity.moduleId}
              type={selectedActivity.activityType} activity={selectedActivity} readOnly={!edit}
              onSaved={() => undefined} onCancel={() => setSelected(null)} />
          )}
          {!selected && (
            <Card><Empty description={edit ? 'Chọn một hoạt động để sửa, hoặc thêm hoạt động mới vào chương' : 'Chọn một hoạt động để xem'} /></Card>
          )}
        </Col>
      </Row>

      {renaming && (
        <ModuleTitleModal module={renaming === 'new' ? undefined : renaming} onClose={() => setRenaming(null)}
          onSubmit={(title) => (renaming === 'new'
            ? ops.createModule.mutateAsync(title)
            : ops.renameModule.mutateAsync({ id: renaming.moduleId, title }))} />
      )}
    </Space>
  )
}

function MoveButtons({ first, last, label, onMove }: { first: boolean; last: boolean; label: string; onMove: (d: 'up' | 'down') => void }) {
  return (
    <>
      <Button size="small" type="text" icon={<ArrowUpOutlined />} disabled={first} aria-label={`Đưa ${label} lên`} onClick={() => onMove('up')} />
      <Button size="small" type="text" icon={<ArrowDownOutlined />} disabled={last} aria-label={`Đưa ${label} xuống`} onClick={() => onMove('down')} />
    </>
  )
}

function ModuleTitleModal({ module, onClose, onSubmit }: { module?: ModuleDto; onClose: () => void; onSubmit: (title: string) => Promise<unknown> }) {
  const [form] = Form.useForm<{ title: string }>()
  const [saving, setSaving] = useState(false)
  return (
    <Modal open title={module ? 'Đổi tên chương' : 'Thêm chương'} okText="Lưu" onOk={form.submit} confirmLoading={saving} onCancel={onClose} destroyOnClose>
      <Form form={form} layout="vertical" initialValues={{ title: module?.title }}
        onFinish={(v) => {
          setSaving(true)
          onSubmit(v.title).then(onClose).finally(() => setSaving(false))
        }}>
        <Form.Item name="title" label="Tên chương" rules={[{ required: true, max: 250 }]}><Input autoFocus /></Form.Item>
      </Form>
    </Modal>
  )
}

function VersionSettings({ outline, readOnly, onSave, saving }: {
  outline: VersionOutline; readOnly: boolean; onSave: (v: UpdateVersionRequest) => void; saving: boolean
}) {
  return (
    <Form layout="inline" style={{ marginTop: 12, rowGap: 8 }} disabled={readOnly}
      initialValues={{ estimatedHours: outline.estimatedHours, defaultCompletionDays: outline.defaultCompletionDays, changeNote: outline.changeNote }}
      onFinish={(v: UpdateVersionRequest) => onSave({ ...v, estimatedHours: v.estimatedHours ?? null, defaultCompletionDays: v.defaultCompletionDays ?? null })}>
      <Form.Item name="estimatedHours" label="Thời lượng (giờ)"><InputNumber min={0.1} max={9999} step={0.5} /></Form.Item>
      <Form.Item name="defaultCompletionDays" label="Hạn hoàn thành (ngày)"><InputNumber min={1} max={3650} /></Form.Item>
      {outline.versionNo > 1 && (
        <Form.Item name="changeNote" label="Ghi chú thay đổi" style={{ minWidth: 280 }}><Input maxLength={1000} /></Form.Item>
      )}
      {!readOnly && <Button htmlType="submit" loading={saving}>Lưu</Button>}
    </Form>
  )
}
