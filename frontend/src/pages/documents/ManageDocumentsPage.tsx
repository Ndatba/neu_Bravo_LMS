import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { App, Button, Card, Form, Input, Modal, Progress, Segmented, Select, Space, Tooltip, Upload } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { InboxOutlined, PlusOutlined } from '@ant-design/icons'
import { documentFileUrl, useCreateDocument, useManagedDocuments, type CreateDocumentValues, type DocumentFilter } from '../../api/documents'
import { useActiveRole } from '../../auth/activeRole'
import { roleNames } from '../../auth/roles'
import RouteTabs from '../../components/RouteTabs'
import { documentTabs } from '../../lib/sections'
import type { DocumentListItem } from '../../api/types'
import { fmtDateTime } from '../../lib/time'
import { DOCUMENT_STATUS, DOCUMENT_VERSION_STATUS, optionsOf } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { FilterField, SearchBox, countSet } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import RowActions from '../../components/RowActions'
import { LabelTag } from '../../components/StatusTag'
import { CategorySelect } from '../courses/CategoriesPage'
import { AccessFields, DOCUMENT_ACCEPT, FILE_TYPE_OPTIONS, FileIcon, fileType } from './shared'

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
            <div className="bravo-sub">{[d.categoryName, fileType(d.fileName ?? d.openFileName)].filter(Boolean).join(' · ')}</div>
          </div>
        </Space>
      ),
    },
    {
      title: 'Bản hiện hành', width: 150,
      render: (_, d) => (d.currentVersionNo
        ? <>v{d.currentVersionNo}{d.currentUploaderName && <div className="bravo-sub">{d.currentUploaderName} tải lên</div>}</>
        : <span className="bravo-sub">Chưa công bố</span>),
    },
    {
      title: 'Bản đang xử lý', width: 160,
      render: (_, d) => (d.openVersionNo ? <Space size={8}>v{d.openVersionNo}<LabelTag map={DOCUMENT_VERSION_STATUS} code={d.openVersionStatus} /></Space>
        : <span className="bravo-sub">Không có</span>),
    },
    { title: 'Phạm vi', width: 120, render: (_, d) => <Scope d={d} /> },
    {
      title: 'Công bố bản hiện hành', width: 160,
      render: (_, d) => fmtDateTime(d.publishedAt) || (d.currentUploadedAt
        ? <Tooltip title="Không có bản ghi công bố; hiển thị thời điểm tải tệp">Tải lên {fmtDateTime(d.currentUploadedAt)}</Tooltip> : '—'),
    },
    { title: 'Trạng thái', width: 140, render: (_, d) => <LabelTag map={DOCUMENT_STATUS} code={d.status} /> },
    {
      title: 'Thao tác', width: 88, align: 'right', fixed: 'right',
      render: (_, d) => (
        <RowActions name={d.title} actions={[
          { label: 'Xem chi tiết', to: `/documents/${d.documentId}` },
          isTm && d.openVersionStatus === 'PENDING' && { label: `Xem duyệt v${d.openVersionNo}`, to: `/documents/${d.documentId}` },
          !!d.currentVersionNo && { label: 'Tải bản hiện hành', onClick: () => window.location.assign(documentFileUrl(d.documentId, { download: true })) },
        ]} />
      ),
    },
  ]
  const toggles = [{ value: 'all', label: 'Tất cả' }, { value: 'pending', label: `Chờ duyệt (${pendingCount})` }]

  return (
    <>
      <PageHeader title={isTm ? 'Kho tài liệu' : 'Tài liệu của tôi'}
        actions={<Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>Đăng tài liệu</Button>} />
      <RouteTabs label="Kho tài liệu" tabs={documentTabs(role) ?? []} />
      <Card>
      <FilterBar active={active} onClear={clear} moreCount={countSet(filter.format, filter.openStatus)} more={<>
        <FilterField label="Định dạng tệp">
          <Select allowClear aria-label="Định dạng tệp" placeholder="Mọi định dạng" options={FILE_TYPE_OPTIONS} value={filter.format} onChange={(v) => patch({ format: v })} />
        </FilterField>
        <FilterField label="Bản đang xử lý">
          <Select allowClear aria-label="Bản đang xử lý" placeholder="Tất cả" value={filter.openStatus} onChange={(v) => patch({ openStatus: v })}
            options={[{ value: 'NONE', label: 'Không có' }, ...optionsOf(DOCUMENT_VERSION_STATUS).filter((o) => o.value !== 'APPROVED')]} />
        </FilterField>
      </>}>
        {isTm && (
          <Segmented
            value={filter.pendingReview ? 'pending' : 'all'}
            onChange={(v) => patch({ pendingReview: v === 'pending' || undefined })}
            options={toggles}
          />
        )}
        <SearchBox label="Tìm tài liệu" placeholder="Tiêu đề, từ khóa, mô tả" value={filter.q} onSearch={(q) => patch({ q })} />
        <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 170 }} value={filter.status}
          onChange={(v) => patch({ status: v })}
          options={optionsOf(DOCUMENT_STATUS)} />
        <CategorySelect type="DOCUMENT" placeholder="Danh mục" style={{ width: 220 }}
          value={filter.categoryId} onChange={(v) => patch({ categoryId: v ?? undefined })} />
        <Select allowClear aria-label="Phạm vi" placeholder="Phạm vi" style={{ width: 150 }} value={filter.visibility} onChange={(v) => patch({ visibility: v })}
          options={[{ value: 'ALL', label: 'Toàn nội bộ' }, { value: 'RESTRICTED', label: 'Giới hạn' }]} />
      </FilterBar>
      <DataTable
        rowKey="documentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        scroll={{ x: 1100 }}
        locale={emptyTable(active, clear, 'Chưa có tài liệu nào.', 'Không có tài liệu phù hợp bộ lọc.')}
        pagination={pager(filter, data?.total, 'tài liệu', setPage)}
      />
      </Card>
      {creating && <CreateDocumentModal onClose={() => setCreating(false)} onCreated={(id) => navigate(`/documents/${id}`)} />}
    </>
  )
}

/** Phạm vi xem: toàn nội bộ, hoặc giới hạn kèm danh sách phòng ban, vai trò khi rê chuột hoặc chọn bằng bàn phím. */
function Scope({ d }: { d: DocumentListItem }) {
  if (d.visibility === 'ALL') return <>Toàn nội bộ</>
  const detail = [d.accessDepartments.length && `Phòng ban: ${d.accessDepartments.join(', ')}`, d.accessRoles.length && `Vai trò: ${roleNames(d.accessRoles)}`].filter(Boolean).join('. ')
  return <Tooltip trigger={['hover', 'focus']} title={detail || 'Chưa chọn phòng ban, vai trò nào'}><span tabIndex={0} className="bravo-hint">Giới hạn</span></Tooltip>
}

/** Đăng tài liệu mới: tệp bản 1 + thông tin + phạm vi đề xuất. Lưu ở trạng thái Nháp, chưa gửi duyệt. */
function CreateDocumentModal({ onClose, onCreated }: { onClose: () => void; onCreated: (id: number) => void }) {
  const [form] = Form.useForm<CreateDocumentValues>()
  const [file, setFile] = useState<File>()
  const [progress, setProgress] = useState<number>()
  const create = useCreateDocument()
  const role = useActiveRole()
  const { message } = App.useApp()

  const submit = (values: CreateDocumentValues) => {
    if (!file) {
      message.warning('Chọn tệp tài liệu')
      return
    }
    setProgress(0)
    create.mutate({ file, values, onProgress: setProgress }, {
      onSuccess: (d) => {
        message.success(`Đã lưu tài liệu ở trạng thái Nháp. Kiểm tra rồi bấm "${role === 'TM' ? 'Đăng ngay' : 'Gửi duyệt'}".`)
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
