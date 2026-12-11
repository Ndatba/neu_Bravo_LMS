import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, InputNumber, Modal, Select, Space, Table, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { useCreatePath, usePaths, type PathFilter } from '../../api/training'
import type { CreatePathRequest, PathListItem } from '../../api/types'
import { LabelTag } from '../../components/StatusTag'
import { PATH_STATUS } from '../../lib/labels'

/** FR03-01: danh sách chương trình đào tạo (QLĐT). */
export default function PathsPage() {
  const [filter, setFilter] = useState<PathFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = usePaths(filter)
  const navigate = useNavigate()
  const patch = (p: Partial<PathFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  const columns: ColumnsType<PathListItem> = [
    { title: 'Mã', dataIndex: 'code', width: 140 },
    {
      title: 'Chương trình',
      render: (_, p) => <Typography.Link strong onClick={() => navigate(`/paths/${p.learningPathId}`)}>{p.name}</Typography.Link>,
    },
    { title: 'Trạng thái', width: 150, render: (_, p) => <LabelTag map={PATH_STATUS} code={p.status} /> },
    { title: 'Số khóa', width: 150, render: (_, p) => `${p.courseCount} khóa (${p.requiredCount} bắt buộc)` },
    { title: 'Hạn mặc định', width: 130, render: (_, p) => (p.defaultDurationDays ? `${p.defaultDurationDays} ngày` : '—') },
    { title: 'Đã giao', width: 120, align: 'right', render: (_, p) => (p.assignedCount ? `${p.assignedCount} nhân viên` : '—') },
  ]

  return (
    <Card title="Chương trình đào tạo"
      extra={<Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Tạo chương trình</Button>}>
      <Space wrap style={{ marginBottom: 16 }}>
        <Input.Search allowClear placeholder="Tìm mã, tên chương trình" style={{ width: 300 }} aria-label="Tìm chương trình"
          onSearch={(q) => patch({ q: q.trim() || undefined })} />
        <Select allowClear placeholder="Trạng thái" style={{ width: 170 }} value={filter.status} onChange={(v) => patch({ status: v })}
          options={Object.entries(PATH_STATUS).map(([value, [label]]) => ({ value, label }))} />
      </Space>
      <Table rowKey="learningPathId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        pagination={{
          current: filter.page, pageSize: filter.pageSize, total: data?.total, showSizeChanger: true,
          showTotal: (t) => `${t} chương trình`,
          onChange: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
        }} />
      {creating && <CreatePathModal onClose={() => setCreating(false)} onCreated={(id) => navigate(`/paths/${id}`)} />}
    </Card>
  )
}

function CreatePathModal({ onClose, onCreated }: { onClose: () => void; onCreated: (id: number) => void }) {
  const [form] = Form.useForm<CreatePathRequest>()
  const create = useCreatePath()
  const { message } = App.useApp()
  return (
    <Modal open title="Tạo chương trình đào tạo" okText="Tạo" cancelText="Hủy" onOk={form.submit}
      confirmLoading={create.isPending} onCancel={onClose} destroyOnClose>
      <Form form={form} layout="vertical" onFinish={(v) => create.mutate(v, {
        onSuccess: (p) => {
          message.success('Đã tạo chương trình ở trạng thái Nháp; thêm khóa học rồi bấm "Áp dụng".')
          onClose()
          onCreated(p.learningPathId)
        },
      })}>
        <Form.Item name="code" label="Mã chương trình" extra="Chữ in hoa không dấu, số và . _ - ; ví dụ ONB-TK-2027"
          rules={[{ required: true, whitespace: true, max: 30 }, { pattern: /^[A-Za-z0-9][A-Za-z0-9._-]*$/, message: 'Mã không dấu, không khoảng trắng' }]}
          normalize={(v: string) => v?.toUpperCase()}>
          <Input />
        </Form.Item>
        <Form.Item name="name" label="Tên chương trình" rules={[{ required: true, whitespace: true, max: 250 }]}><Input /></Form.Item>
        <Form.Item name="defaultDurationDays" label="Hạn hoàn thành mặc định (ngày)" extra="Gợi ý hạn khi giao chương trình; có thể đổi lúc giao">
          <InputNumber min={1} max={3650} style={{ width: 200 }} />
        </Form.Item>
        <Form.Item name="description" label="Mô tả, mục tiêu"><Input.TextArea rows={3} /></Form.Item>
      </Form>
    </Modal>
  )
}
