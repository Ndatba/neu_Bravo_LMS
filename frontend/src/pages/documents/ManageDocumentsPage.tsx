import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, Modal, Progress, Segmented, Select, Space, Table, Upload } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { InboxOutlined, PlusOutlined } from '@ant-design/icons'
import { useCreateDocument, useManagedDocuments, type CreateDocumentValues, type DocumentFilter } from '../../api/documents'
import { useActiveRole } from '../../auth/activeRole'
import RouteTabs from '../../components/RouteTabs'
import { documentTabs } from '../../lib/sections'
import type { DocumentListItem } from '../../api/types'
import { fmtDateTime } from '../../lib/time'
import { DOCUMENT_STATUS, DOCUMENT_VERSION_STATUS } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { CategorySelect } from '../courses/CategoriesPage'
import { AccessFields, DOCUMENT_ACCEPT, FileIcon } from './shared'

/**
 * Quản lý tài liệu (FR02-11, FR02-12): QLĐT thấy mọi tài liệu, có bộ lọc "Chờ duyệt"; GV thấy tài liệu mình đăng.
 * Dùng cho /manage/documents và /teach/documents.
 */
export default function ManageDocumentsPage() {
  const role = useActiveRole()
  const isTm = role === 'TM'
  const { filter, patch, clear, active, setPage } = useListFilter<DocumentFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = useManagedDocuments(filter)
  const pendingCount = useManagedDocuments({ page: 1, pageSize: 1, pendingReview: true }, isTm).data?.total ?? 0
  const navigate = useNavigate()

  const columns: ColumnsType<DocumentListItem> = [
    {
      title: 'Tài liệu',
      render: (_, d) => (
        <Space align="start">
          <FileIcon mime={d.mimeType} name={d.fileName} />
          <div>
            <Link to={`/documents/${d.documentId}`}>{d.title}</Link>
            <div className="bravo-sub">{d.categoryName}</div>
          </div>
        </Space>
      ),
    },
    { title: 'Bản hiện hành', width: 120, render: (_, d) => (d.currentVersionNo ? `Bản ${d.currentVersionNo}` : '—') },
    {
      title: 'Bản đang xử lý', width: 190,
      render: (_, d) => (d.openVersionNo ? <Space size={8}>Bản {d.openVersionNo}<LabelTag map={DOCUMENT_VERSION_STATUS} code={d.openVersionStatus} /></Space> : '—'),
    },
    ...(isTm ? [{ title: 'Người đăng', dataIndex: 'ownerName', width: 170, responsive: ['lg' as const] }] : []),
    { title: 'Cập nhật bản hiện hành', width: 170, responsive: ['xl'], render: (_, d) => fmtDateTime(d.currentUploadedAt) || '—' },
    { title: 'Trạng thái', width: 140, render: (_, d) => <LabelTag map={DOCUMENT_STATUS} code={d.status} /> },
  ]

  return (
    <>
      <PageHeader title={isTm ? 'Kho tài liệu' : 'Tài liệu của tôi'}
        actions={<Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Đăng tài liệu</Button>} />
      <RouteTabs label="Kho tài liệu" tabs={documentTabs(role) ?? []} />
      <Card>
      <FilterBar active={active} onClear={clear}>
        {isTm && (
          <Segmented
            value={filter.pendingReview ? 'pending' : 'all'}
            onChange={(v) => patch({ pendingReview: v === 'pending' || undefined })}
            options={[{ value: 'all', label: 'Tất cả' }, { value: 'pending', label: `Chờ duyệt (${pendingCount})` }]}
          />
        )}
        <SearchBox label="Tìm tài liệu" placeholder="Tiêu đề, từ khóa, mô tả" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 170 }} value={filter.status}
          onChange={(v) => patch({ status: v })}
          options={Object.entries(DOCUMENT_STATUS).map(([value, [label]]) => ({ value, label }))} />
        <CategorySelect type="DOCUMENT" placeholder="Danh mục" style={{ width: 220 }}
          value={filter.categoryId} onChange={(v) => patch({ categoryId: v ?? undefined })} />
      </FilterBar>
      <Table
        rowKey="documentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 800 }}
        locale={{ emptyText: active ? 'Không có tài liệu phù hợp bộ lọc.' : 'Chưa có tài liệu nào.' }}
        pagination={pager(filter, data?.total, 'tài liệu', setPage)}
      />
      </Card>
      {creating && <CreateDocumentModal onClose={() => setCreating(false)} onCreated={(id) => navigate(`/documents/${id}`)} />}
    </>
  )
}

/** Đăng tài liệu mới: tệp bản 1 + thông tin + phạm vi đề xuất. Lưu ở trạng thái Nháp, chưa gửi duyệt. */
function CreateDocumentModal({ onClose, onCreated }: { onClose: () => void; onCreated: (id: number) => void }) {
  const [form] = Form.useForm<CreateDocumentValues>()
  const [file, setFile] = useState<File>()
  const [progress, setProgress] = useState<number>()
  const create = useCreateDocument()
  const { message } = App.useApp()

  const submit = (values: CreateDocumentValues) => {
    if (!file) {
      message.warning('Chọn tệp tài liệu')
      return
    }
    setProgress(0)
    create.mutate({ file, values, onProgress: setProgress }, {
      onSuccess: (d) => {
        message.success('Đã lưu tài liệu ở trạng thái Nháp. Kiểm tra rồi bấm "Gửi duyệt".')
        onClose()
        onCreated(d.documentId)
      },
      onSettled: () => setProgress(undefined),
    })
  }

  return (
    <Modal open width={640} title="Đăng tài liệu" okText="Lưu nháp" onOk={form.submit}
      confirmLoading={create.isPending} onCancel={onClose} destroyOnHidden maskClosable={false}>
      <Form form={form} layout="vertical" initialValues={{ visibility: 'ALL' }} onFinish={submit}>
        <Form.Item label="Tệp tài liệu" required extra="PDF xem trước được trên trình duyệt; Word, Excel, PowerPoint chỉ tải về.">
          <Upload.Dragger
            accept={DOCUMENT_ACCEPT} maxCount={1} showUploadList={false}
            beforeUpload={(f) => {
              setFile(f)
              if (!form.getFieldValue('title')) form.setFieldValue('title', f.name.replace(/\.[^.]+$/, ''))
              return false
            }}
          >
            <p className="ant-upload-drag-icon"><InboxOutlined /></p>
            <p>{file ? `Đã chọn: ${file.name}` : `Kéo thả hoặc bấm để chọn tệp (${DOCUMENT_ACCEPT})`}</p>
          </Upload.Dragger>
          {progress !== undefined && <Progress percent={progress} size="small" />}
        </Form.Item>
        <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, whitespace: true, max: 300 }]}><Input /></Form.Item>
        <Form.Item name="categoryId" label="Danh mục" rules={[{ required: true, message: 'Chọn danh mục' }]}>
          <CategorySelect type="DOCUMENT" />
        </Form.Item>
        <Form.Item name="keywords" label="Từ khóa" extra="Phân tách bằng dấu phẩy, ví dụ: triển khai, ERP, kho">
          <Input maxLength={500} />
        </Form.Item>
        <Form.Item name="description" label="Mô tả"><Input.TextArea rows={3} /></Form.Item>
        <AccessFields form={form} />
      </Form>
    </Modal>
  )
}
