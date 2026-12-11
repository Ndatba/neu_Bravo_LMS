import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, Modal, Progress, Segmented, Select, Space, Table, Typography, Upload } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { InboxOutlined, PlusOutlined } from '@ant-design/icons'
import { useCreateDocument, useManagedDocuments, type CreateDocumentValues, type DocumentFilter } from '../../api/documents'
import { useMe } from '../../api/auth'
import type { DocumentListItem } from '../../api/types'
import { hasAnyRole } from '../../auth/roles'
import { fmtDateTime } from '../../lib/time'
import { DOCUMENT_STATUS } from '../../lib/labels'
import { CategorySelect } from '../courses/CategoriesPage'
import { AccessFields, DOCUMENT_ACCEPT, DocStatusTag, FileIcon, VersionStatusTag } from './shared'

/**
 * Quản lý tài liệu (FR02-11, FR02-12): QLĐT thấy mọi tài liệu, có bộ lọc "Chờ duyệt"; GV thấy tài liệu mình đăng.
 * Dùng cho /manage/documents và /teach/documents.
 */
export default function ManageDocumentsPage() {
  const { data: me } = useMe()
  const isTm = hasAnyRole(me?.roles, ['TM'])
  const [filter, setFilter] = useState<DocumentFilter>({ page: 1, pageSize: 20 })
  const [creating, setCreating] = useState(false)
  const { data, isFetching } = useManagedDocuments(filter)
  const pendingCount = useManagedDocuments({ page: 1, pageSize: 1, pendingReview: true }, isTm).data?.total ?? 0
  const navigate = useNavigate()
  const patch = (p: Partial<DocumentFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  const columns: ColumnsType<DocumentListItem> = [
    {
      title: 'Tài liệu',
      render: (_, d) => (
        <Space align="start">
          <FileIcon mime={d.mimeType} name={d.fileName} />
          <div>
            <Typography.Link strong onClick={() => navigate(`/documents/${d.documentId}`)}>{d.title}</Typography.Link>
            <div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{d.categoryName}</Typography.Text></div>
          </div>
        </Space>
      ),
    },
    { title: 'Trạng thái', width: 140, render: (_, d) => <DocStatusTag code={d.status} /> },
    { title: 'Bản hiện hành', width: 120, render: (_, d) => (d.currentVersionNo ? `Bản ${d.currentVersionNo}` : '—') },
    {
      title: 'Bản đang xử lý', width: 190,
      render: (_, d) => (d.openVersionNo ? <>Bản {d.openVersionNo} <VersionStatusTag code={d.openVersionStatus} /></> : '—'),
    },
    ...(isTm ? [{ title: 'Người đăng', dataIndex: 'ownerName', width: 170, responsive: ['lg' as const] }] : []),
    { title: 'Cập nhật bản hiện hành', width: 170, responsive: ['xl'], render: (_, d) => fmtDateTime(d.currentUploadedAt) || '—' },
  ]

  return (
    <Card
      title={isTm ? 'Tài liệu và duyệt' : 'Tài liệu của tôi'}
      extra={<Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Đăng tài liệu</Button>}
    >
      <Space wrap style={{ marginBottom: 16 }}>
        {isTm && (
          <Segmented
            value={filter.pendingReview ? 'pending' : 'all'}
            onChange={(v) => patch({ pendingReview: v === 'pending' || undefined })}
            options={[{ value: 'all', label: 'Tất cả' }, { value: 'pending', label: `Chờ duyệt (${pendingCount})` }]}
          />
        )}
        <Input.Search allowClear placeholder="Tìm tài liệu" style={{ width: 280 }} aria-label="Tìm tài liệu"
          onSearch={(q) => patch({ q: q.trim() || undefined })} />
        <Select allowClear placeholder="Trạng thái" style={{ width: 170 }} value={filter.status}
          onChange={(v) => patch({ status: v })}
          options={Object.entries(DOCUMENT_STATUS).map(([value, [label]]) => ({ value, label }))} />
        <CategorySelect type="DOCUMENT" placeholder="Danh mục" style={{ width: 220 }}
          value={filter.categoryId} onChange={(v) => patch({ categoryId: v ?? undefined })} />
      </Space>
      <Table
        rowKey="documentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        pagination={{
          current: filter.page, pageSize: filter.pageSize, total: data?.total, showSizeChanger: true,
          showTotal: (t) => `${t} tài liệu`,
          onChange: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
        }}
      />
      {creating && <CreateDocumentModal onClose={() => setCreating(false)} onCreated={(id) => navigate(`/documents/${id}`)} />}
    </Card>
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
    <Modal open width={640} title="Đăng tài liệu" okText="Lưu nháp" cancelText="Hủy" onOk={form.submit}
      confirmLoading={create.isPending} onCancel={onClose} destroyOnClose maskClosable={false}>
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
