import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, InputNumber, Modal, Select, Table } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { useCreatePath, usePaths, type PathFilter } from '../../api/training'
import type { CreatePathRequest, PathListItem } from '../../api/types'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { fmtNumber } from '../../lib/format'
import { PATH_STATUS } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'

/** FR03-01: danh sách chương trình đào tạo (QLĐT). */
export default function PathsPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<PathFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = usePaths(filter)
  const navigate = useNavigate()

  const columns: ColumnsType<PathListItem> = [
    { title: 'Mã', dataIndex: 'code', width: 140 },
    {
      title: 'Chương trình',
      render: (_, p) => <Link to={`/paths/${p.learningPathId}`}>{p.name}</Link>,
    },
    { title: 'Số khóa', dataIndex: 'courseCount', width: 100, align: 'right' },
    { title: 'Bắt buộc', dataIndex: 'requiredCount', width: 100, align: 'right' },
    { title: 'Hạn mặc định (ngày)', width: 170, align: 'right', render: (_, p) => p.defaultDurationDays ?? '—' },
    { title: 'Nhân viên được giao', width: 170, align: 'right', render: (_, p) => fmtNumber(p.assignedCount) },
    { title: 'Trạng thái', width: 150, render: (_, p) => <LabelTag map={PATH_STATUS} code={p.status} /> },
  ]

  return (
    <>
      <PageHeader title="Chương trình đào tạo"
        actions={<Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Tạo chương trình</Button>} />
      <Card>
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm chương trình" placeholder="Mã hoặc tên chương trình" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 170 }} value={filter.status} onChange={(v) => patch({ status: v })}
          options={Object.entries(PATH_STATUS).map(([value, [label]]) => ({ value, label }))} />
      </FilterBar>
      <Table rowKey="learningPathId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 900 }}
        locale={{ emptyText: active ? 'Không có chương trình phù hợp bộ lọc.' : 'Chưa có chương trình nào.' }}
        pagination={pager(filter, data?.total, 'chương trình', setPage)} />
      </Card>
      {creating && <CreatePathModal onClose={() => setCreating(false)} onCreated={(id) => navigate(`/paths/${id}`)} />}
    </>
  )
}

function CreatePathModal({ onClose, onCreated }: { onClose: () => void; onCreated: (id: number) => void }) {
  const [form] = Form.useForm<CreatePathRequest>()
  const create = useCreatePath()
  const { message } = App.useApp()
  return (
    <Modal open title="Tạo chương trình đào tạo" okText="Tạo chương trình" onOk={form.submit}
      confirmLoading={create.isPending} onCancel={onClose} destroyOnHidden>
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
