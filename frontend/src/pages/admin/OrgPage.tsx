import { useMemo, useState } from 'react'
import { App, Button, Card, Form, Input, Modal, Space, Switch, Table, Tabs } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EditOutlined, PlusOutlined } from '@ant-design/icons'
import { useDepartments, usePositions, useSaveDepartment, useSavePosition } from '../../api/admin'
import type { DepartmentDto, PositionDto, SaveDepartmentRequest, SavePositionRequest } from '../../api/types'
import { buildDeptTree, DepartmentSelect, type DeptNode } from '../../components/OrgSelects'
import FilterBar from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { USAGE_STATUS } from '../../lib/labels'

/** FR01-07: cơ cấu tổ chức — cây phòng ban và chức danh. Không xóa, chỉ ngừng sử dụng. */
export default function OrgPage() {
  return (
    <>
    <PageHeader title="Phòng ban, chức danh" />
    <Card>
      <Tabs items={[
        { key: 'dept', label: 'Phòng ban', children: <DepartmentsTab /> },
        { key: 'pos', label: 'Chức danh', children: <PositionsTab /> },
      ]} />
    </Card>
    </>
  )
}

const activeColumn = { title: 'Trạng thái', width: 150, render: (_: unknown, r: { isActive: boolean }) =>
  <LabelTag map={USAGE_STATUS} code={String(r.isActive)} /> }

function DepartmentsTab() {
  const [showInactive, setShowInactive] = useState(false)
  const [editing, setEditing] = useState<DepartmentDto | 'new' | null>(null)
  const { data = [], isLoading } = useDepartments(showInactive)
  const tree = useMemo(() => buildDeptTree(data), [data])

  const columns: ColumnsType<DeptNode> = [
    { title: 'Tên phòng ban', render: (_, n) => n.dept.name },
    { title: 'Mã', width: 120, render: (_, n) => n.dept.code },
    { title: 'Nhân viên đang làm', width: 160, align: 'right', render: (_, n) => n.dept.userCount },
    { ...activeColumn, render: (_, n) => activeColumn.render(_, n.dept) },
    {
      title: 'Thao tác', width: 88, align: 'right',
      render: (_, n) => <Button type="text" size="small" icon={<EditOutlined />} aria-label={`Sửa ${n.dept.name}`} onClick={() => setEditing(n.dept)} />,
    },
  ]

  return (
    <>
      <FilterBar extra={<Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing('new')}>Thêm phòng ban</Button>}>
        <Space size={8}>
          <Switch checked={showInactive} onChange={setShowInactive} id="dept-inactive" />
          <label htmlFor="dept-inactive">Hiện cả phòng ban đã ngừng sử dụng</label>
        </Space>
      </FilterBar>
      <Table rowKey="key" size="middle" loading={isLoading} columns={columns} dataSource={tree}
        scroll={{ x: 600 }} pagination={false} expandable={{ defaultExpandAllRows: true }} />
      {editing && <DepartmentModal dept={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
    </>
  )
}

function DepartmentModal({ dept, onClose }: { dept?: DepartmentDto; onClose: () => void }) {
  const [form] = Form.useForm<SaveDepartmentRequest>()
  const save = useSaveDepartment()
  const { message } = App.useApp()
  return (
    <Modal open title={dept ? `Sửa phòng ban ${dept.name}` : 'Thêm phòng ban'} okText="Lưu" onOk={form.submit}
      confirmLoading={save.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical" initialValues={dept ?? { isActive: true }}
        onFinish={(v) => save.mutate({ ...v, parentId: v.parentId ?? null, id: dept?.departmentId }, {
          onSuccess: () => {
            message.success('Đã lưu phòng ban')
            onClose()
          },
        })}>
        <Form.Item name="code" label="Mã" rules={[{ required: true, max: 20 }]}><Input /></Form.Item>
        <Form.Item name="name" label="Tên phòng ban" rules={[{ required: true, max: 200 }]}><Input /></Form.Item>
        <Form.Item name="parentId" label="Thuộc đơn vị" extra="Để trống nếu là đơn vị cấp cao nhất">
          <DepartmentSelect exclude={dept?.departmentId} />
        </Form.Item>
        {dept && (
          <Form.Item name="isActive" label="Đang sử dụng" valuePropName="checked"
            extra="Chỉ ngừng được khi không còn nhân viên và đơn vị cấp dưới đang hoạt động">
            <Switch />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}

function PositionsTab() {
  const [editing, setEditing] = useState<PositionDto | 'new' | null>(null)
  const { data = [], isLoading } = usePositions(true)
  const columns: ColumnsType<PositionDto> = [
    { title: 'Tên chức danh', dataIndex: 'name' },
    { title: 'Mã', dataIndex: 'code', width: 120 },
    { title: 'Nhân viên đang giữ', dataIndex: 'userCount', width: 160, align: 'right' },
    activeColumn,
    {
      title: 'Thao tác', width: 88, align: 'right',
      render: (_, p) => <Button type="text" size="small" icon={<EditOutlined />} aria-label={`Sửa ${p.name}`} onClick={() => setEditing(p)} />,
    },
  ]
  return (
    <>
      <FilterBar extra={<Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing('new')}>Thêm chức danh</Button>}>{null}</FilterBar>
      <Table rowKey="positionId" size="middle" loading={isLoading} columns={columns} dataSource={data} scroll={{ x: 600 }} pagination={false} />
      {editing && <PositionModal pos={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
    </>
  )
}

function PositionModal({ pos, onClose }: { pos?: PositionDto; onClose: () => void }) {
  const [form] = Form.useForm<SavePositionRequest>()
  const save = useSavePosition()
  const { message } = App.useApp()
  return (
    <Modal open title={pos ? `Sửa chức danh ${pos.name}` : 'Thêm chức danh'} okText="Lưu" onOk={form.submit}
      confirmLoading={save.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical" initialValues={pos ?? { isActive: true }}
        onFinish={(v) => save.mutate({ ...v, id: pos?.positionId }, {
          onSuccess: () => {
            message.success('Đã lưu chức danh')
            onClose()
          },
        })}>
        <Form.Item name="code" label="Mã" rules={[{ required: true, max: 20 }]}><Input /></Form.Item>
        <Form.Item name="name" label="Tên chức danh" rules={[{ required: true, max: 150 }]}><Input /></Form.Item>
        {pos && (
          <Form.Item name="isActive" label="Đang sử dụng" valuePropName="checked"
            extra="Ngừng sử dụng chỉ ẩn khỏi danh sách chọn; nhân viên đang giữ chức danh không bị ảnh hưởng">
            <Switch />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}
