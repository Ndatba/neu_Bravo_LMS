import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, InputNumber, Modal, Select, Tooltip } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { PlusOutlined } from '@ant-design/icons'
import { useCreatePath, usePaths, type PathFilter } from '../../api/training'
import type { CreatePathRequest, PathListItem } from '../../api/types'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import RowActions from '../../components/RowActions'
import { LabelTag } from '../../components/StatusTag'
import { fmtNumber } from '../../lib/format'
import { PATH_STATUS, optionsOf } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import { fmtDateTime } from '../../lib/time'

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
    {
      title: 'Thời hạn mặc định (ngày)', width: 200, align: 'right',
      render: (_, p) => p.defaultDurationDays ?? <Tooltip trigger={['hover', 'focus']} title="Hạn được chọn ở bước giao chương trình"><span tabIndex={0} className="bravo-hint">Không đặt</span></Tooltip>,
    },
    {
      title: 'Nhân viên được giao', width: 180, align: 'right',
      render: (_, p) => (p.assignedCount ? <>{fmtNumber(p.assignedCount)}{p.lastAssignedAt && <div className="bravo-sub">Đợt gần nhất {fmtDateTime(p.lastAssignedAt)}</div>}</>
        : <span className="bravo-sub">Chưa triển khai</span>),
    },
    { title: 'Trạng thái', width: 150, render: (_, p) => <LabelTag map={PATH_STATUS} code={p.status} /> },
    {
      title: 'Thao tác', width: 88, align: 'right', fixed: 'right',
      render: (_, p) => (
        <RowActions name={p.code} actions={[
          { label: 'Xem chi tiết', to: `/paths/${p.learningPathId}` },
          p.status === 'ACTIVE' && { label: 'Giao chương trình', to: `/manage/assign/new?kind=PATH&pathId=${p.learningPathId}` },
          { label: 'Xem đợt giao', to: `/manage/assign?q=${encodeURIComponent(p.code)}` },
          !!p.assignedCount && { label: 'Xem ghi danh', to: `/manage/enrollments?learningPathId=${p.learningPathId}` },
          !!p.assignedCount && { label: 'Xem báo cáo', to: `/manage/reports?tab=paths&learningPathId=${p.learningPathId}` },
        ]} />
      ),
    },
  ]

  return (
    <>
      <PageHeader title="Chương trình đào tạo"
        actions={<Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Tạo chương trình</Button>} />
      <Card>
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm chương trình" placeholder="Mã hoặc tên chương trình" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 170 }} value={filter.status} onChange={(v) => patch({ status: v })}
          options={optionsOf(PATH_STATUS)} />
        <Select allowClear aria-label="Triển khai" placeholder="Triển khai" style={{ width: 170 }} value={filter.deployed} onChange={(v) => patch({ deployed: v })}
          options={[{ value: true, label: 'Đã triển khai' }, { value: false, label: 'Chưa triển khai' }]} />
      </FilterBar>
      <DataTable rowKey="learningPathId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 1100 }}
        locale={emptyTable(active, clear, 'Chưa có chương trình nào.', 'Không có chương trình phù hợp bộ lọc.')}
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
          message.success('Đã tạo chương trình ở trạng thái Nháp; thêm khóa đào tạo rồi bấm "Áp dụng".')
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
        <Form.Item name="defaultDurationDays" label="Thời hạn mặc định (ngày)" extra="Gợi ý hạn khi giao chương trình; có thể đổi lúc giao">
          <InputNumber min={1} max={3650} style={{ width: 200 }} />
        </Form.Item>
        <Form.Item name="description" label="Mô tả, mục tiêu"><Input.TextArea rows={3} /></Form.Item>
      </Form>
    </Modal>
  )
}
