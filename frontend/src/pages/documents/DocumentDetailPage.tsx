import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, Descriptions, Form, Input, Modal, Progress, Result, Space, Spin, Table, Tabs, Timeline,
  Typography, Upload,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import {
  CloudUploadOutlined, DownloadOutlined, EditOutlined, InboxOutlined,
} from '@ant-design/icons'
import { documentFileUrl, useDocument, useDocumentActions, useDocumentHistory } from '../../api/documents'
import { ApiError } from '../../api/http'
import type { DocumentDetail, DocumentVersionDto } from '../../api/types'
import { fmtDateTime } from '../../lib/time'
import { AUDIT_ACTIONS, DOCUMENT_STATUS, DOCUMENT_VERSION_STATUS, fmtSize } from '../../lib/labels'
import { useActiveRole } from '../../auth/activeRole'
import HeaderActions from '../../components/HeaderActions'
import RoleHint from '../../components/RoleHint'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { menuParent } from '../../menu'
import { CategorySelect } from '../courses/CategoriesPage'
import {
  AccessFields, AccessSummary, DOCUMENT_ACCEPT, FileIcon, isPdf, openVersionOf,
  type AccessValues,
} from './shared'

/**
 * Chi tiết tài liệu. Người xem: thông tin + xem trước PDF/tải bản hiện hành (FR02-15).
 * Người quản lý (QLĐT, GV người đăng): thêm thao tác phiên bản, gửi duyệt, duyệt/công bố (FR02-11, FR02-12),
 * phạm vi truy cập (FR02-13) và lịch sử.
 */
export default function DocumentDetailPage() {
  const id = Number(useParams().id)
  const { data: doc, error, isLoading } = useDocument(id)

  if (isLoading) return <Spin style={{ display: 'block', margin: 48 }} />
  if (error) {
    const status = error instanceof ApiError ? error.status : 0
    return (
      <Result
        status={status === 403 || status === 404 ? 'warning' : 'error'}
        title={status === 403 ? 'Bạn không có quyền xem tài liệu này' : status === 404 ? 'Không tìm thấy tài liệu' : 'Không tải được tài liệu'}
        subTitle={status === 403 ? 'Tài liệu chưa công bố hoặc nằm ngoài phạm vi truy cập của bạn.' : error.message}
        extra={<>{status === 403 && <RoleHint />}<Link to="/documents">Về kho tài liệu</Link></>}
      />
    )
  }
  if (!doc) return null

  const current = doc.versions.find((v) => v.isCurrent)
  const open = openVersionOf(doc.versions)
  // Người quản lý xem trước được bản đang soạn khi tài liệu chưa có bản được duyệt
  const previewVersion = current ?? (doc.canManage ? doc.versions[0] : undefined)

  return (
    <div className="bravo-stack">
      <Header doc={doc} open={open} />
      <Card>
        <Descriptions size="small" column={{ xs: 1, md: 2 }}>
          <Descriptions.Item label="Danh mục">{doc.categoryName}</Descriptions.Item>
          <Descriptions.Item label="Người đăng">{doc.ownerName ?? '—'}</Descriptions.Item>
          <Descriptions.Item label="Phiên bản hiện hành">
            {current ? <>Bản {current.versionNo} · {current.fileName} · {fmtSize(current.fileSizeBytes)}</> : 'Chưa có bản được duyệt'}
          </Descriptions.Item>
          <Descriptions.Item label="Cập nhật">{fmtDateTime(current?.uploadedAt) || '—'}</Descriptions.Item>
          {doc.keywords && (
            <Descriptions.Item label="Từ khóa" span={2}>
              {doc.keywords.split(',').map((k) => k.trim()).join(', ')}
            </Descriptions.Item>
          )}
          {doc.description && (
            <Descriptions.Item label="Mô tả" span={2}>
              <Typography.Paragraph style={{ whiteSpace: 'pre-line', margin: 0 }}>{doc.description}</Typography.Paragraph>
            </Descriptions.Item>
          )}
          {doc.canManage && (
            <Descriptions.Item label="Phạm vi truy cập" span={2}>
              <AccessSummary visibility={doc.visibility} access={doc.access} />
            </Descriptions.Item>
          )}
        </Descriptions>
      </Card>

      {previewVersion && <Preview doc={doc} version={previewVersion} />}

      {doc.canManage && (
        <Card>
          <Tabs items={[
            { key: 'versions', label: `Phiên bản (${doc.versions.length})`, children: <Versions doc={doc} /> },
            { key: 'access', label: 'Phạm vi truy cập', children: <AccessTab doc={doc} /> },
            { key: 'history', label: 'Lịch sử', children: <History id={doc.documentId} /> },
          ]} />
        </Card>
      )}
    </div>
  )
}

function Preview({ doc, version }: { doc: DocumentDetail; version: DocumentVersionDto }) {
  const versionId = version.isCurrent ? undefined : version.documentVersionId
  const url = documentFileUrl(doc.documentId, { versionId })
  return (
    <Card
      size="small"
      title={version.isCurrent ? 'Xem trước' : `Xem trước bản ${version.versionNo} (chưa duyệt)`}
      extra={
        <Space>
          {isPdf(version.fileName) && <a href={url} target="_blank" rel="noreferrer">Mở trong tab mới</a>}
          <Button icon={<DownloadOutlined />} href={documentFileUrl(doc.documentId, { versionId, download: true })}>Tải về</Button>
        </Space>
      }
    >
      {isPdf(version.fileName)
        ? <iframe title={`Xem trước ${doc.title}`} src={url} style={{ width: '100%', height: '70vh', border: 0 }} />
        : <Alert type="info" showIcon message="Định dạng này không xem trước được trên trình duyệt. Bấm “Tải về” để mở bằng ứng dụng phù hợp." />}
    </Card>
  )
}

/** Tiêu đề trang và thao tác theo trạng thái: tải bản mới / gửi duyệt (người đăng), trả về / duyệt / ngừng công bố (QLĐT). */
function Header({ doc, open }: { doc: DocumentDetail; open?: DocumentVersionDto }) {
  const act = useDocumentActions(doc.documentId)
  const role = useActiveRole()
  const { message, modal } = App.useApp()
  const [dialog, setDialog] = useState<'edit' | 'upload' | 'return' | 'approve' | 'unpublish' | null>(null)
  const editable = open && (open.status === 'DRAFT' || open.status === 'REJECTED')
  const pending = open?.status === 'PENDING'

  const submit = () => modal.confirm({
    title: `Gửi bản ${open!.versionNo} để kiểm duyệt?`,
    content: 'Trong lúc chờ duyệt không tải tệp mới được. Quản lý đào tạo sẽ nhận thông báo.',
    okText: 'Gửi duyệt',
    onOk: () => act.submit.mutateAsync(undefined).then(() => message.success('Đã gửi duyệt')),
  })

  const publishNow = () => modal.confirm({
    title: `Đăng ngay bản ${open!.versionNo}?`,
    content: (doc.status === 'UNPUBLISHED'
      ? 'Bản này thành bản hiện hành, không qua bước chờ duyệt; tài liệu vẫn ngừng công bố cho tới khi bấm “Công bố lại”.'
      : 'Bản này được công bố luôn trong kho, không qua bước chờ duyệt, và sau đó không sửa được nữa.')
      + (doc.visibility === 'ALL' ? ' Mọi nhân viên đều xem được.' : ' Chỉ người trong phạm vi truy cập xem được.'),
    okText: 'Đăng ngay',
    onOk: () => act.publishNow.mutateAsync(undefined).then(() => message.success('Đã đăng')),
  })

  return (
    <>
      <PageHeader
        title={doc.title}
        parents={[doc.canManage ? menuParent(role, '/manage/documents', '/documents') : ['Kho tài liệu', '/documents']]}
        status={(doc.canManage || doc.status !== 'PUBLISHED') && <LabelTag map={DOCUMENT_STATUS} code={doc.status} />}
        actions={doc.canManage && <HeaderActions actions={[
          editable && doc.canReview && { label: 'Đăng ngay', primary: true, loading: act.publishNow.isPending, onClick: publishNow },
          editable && { label: `Gửi duyệt bản ${open.versionNo}`, primary: !doc.canReview, loading: act.submit.isPending, onClick: submit },
          pending && doc.canReview && {
            label: doc.status === 'DRAFT' || doc.status === 'PENDING' ? 'Duyệt và công bố' : `Duyệt bản ${open.versionNo}`,
            primary: true, onClick: () => setDialog('approve'),
          },
          pending && doc.canReview && { label: 'Yêu cầu chỉnh sửa', onClick: () => setDialog('return') },
          !pending && { label: editable ? `Thay tệp bản ${open.versionNo}` : 'Tải phiên bản mới', icon: <CloudUploadOutlined />, onClick: () => setDialog('upload') },
          { label: 'Sửa thông tin', icon: <EditOutlined />, onClick: () => setDialog('edit') },
          doc.canReview && doc.status === 'UNPUBLISHED' && !!doc.currentVersionId && {
            label: 'Công bố lại', loading: act.republish.isPending,
            onClick: () => act.republish.mutate(undefined, { onSuccess: () => message.success('Đã công bố lại') }),
          },
          doc.canReview && doc.status === 'PUBLISHED' && { label: 'Ngừng công bố', danger: true, onClick: () => setDialog('unpublish') },
        ]} />}
      />
      {doc.canManage && pending && !doc.canReview && (
        <Alert type="info" showIcon message={`Bản ${open.versionNo} đang chờ Quản lý đào tạo duyệt; trong lúc này không tải tệp mới được.`} />
      )}
      {doc.canManage && open?.status === 'REJECTED' && open.reviewNote && (
        <Alert type="warning" showIcon message={`Bản ${open.versionNo} cần chỉnh sửa`}
          description={<span style={{ whiteSpace: 'pre-line' }}>{open.reviewNote}</span>} />
      )}
      {doc.canManage && open?.status === 'DRAFT' && open.reviewNote && (
        <Alert type="info" showIcon message="Phản hồi lần duyệt trước"
          description={<span style={{ whiteSpace: 'pre-line' }}>{open.reviewNote}</span>} />
      )}
      {dialog === 'edit' && <EditInfoModal doc={doc} onClose={() => setDialog(null)} />}
      {dialog === 'upload' && <UploadVersionModal doc={doc} replacing={editable ? open : undefined} onClose={() => setDialog(null)} />}
      {(dialog === 'return' || dialog === 'approve' || dialog === 'unpublish') && (
        <NoteModal kind={dialog} doc={doc} versionNo={open?.versionNo} onClose={() => setDialog(null)} />
      )}
    </>
  )
}

function EditInfoModal({ doc, onClose }: { doc: DocumentDetail; onClose: () => void }) {
  const [form] = Form.useForm()
  const act = useDocumentActions(doc.documentId)
  const { message } = App.useApp()
  return (
    <Modal open title="Sửa thông tin tài liệu" okText="Lưu" onOk={form.submit}
      confirmLoading={act.update.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical" initialValues={doc}
        onFinish={(v) => act.update.mutate(
          { title: v.title, description: v.description || null, keywords: v.keywords || null, categoryId: v.categoryId },
          { onSuccess: () => { message.success('Đã lưu'); onClose() } },
        )}>
        <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, whitespace: true, max: 300 }]}><Input /></Form.Item>
        <Form.Item name="categoryId" label="Danh mục" rules={[{ required: true }]}><CategorySelect type="DOCUMENT" /></Form.Item>
        <Form.Item name="keywords" label="Từ khóa" extra="Phân tách bằng dấu phẩy"><Input maxLength={500} /></Form.Item>
        <Form.Item name="description" label="Mô tả"><Input.TextArea rows={4} /></Form.Item>
      </Form>
    </Modal>
  )
}

function UploadVersionModal({ doc, replacing, onClose }: { doc: DocumentDetail; replacing?: DocumentVersionDto; onClose: () => void }) {
  const [file, setFile] = useState<File>()
  const [note, setNote] = useState(replacing?.changeNote ?? '')
  const [progress, setProgress] = useState<number>()
  const act = useDocumentActions(doc.documentId)
  const { message } = App.useApp()
  const nextNo = Math.max(0, ...doc.versions.map((v) => v.versionNo)) + 1
  return (
    <Modal open title={replacing ? `Thay tệp bản ${replacing.versionNo}` : `Tải phiên bản mới (bản ${nextNo})`}
      okText="Tải lên" okButtonProps={{ disabled: !file }} confirmLoading={act.uploadVersion.isPending}
      onCancel={onClose} destroyOnHidden maskClosable={false}
      onOk={() => {
        setProgress(0)
        act.uploadVersion.mutate({ file: file!, changeNote: note.trim() || undefined, onProgress: setProgress }, {
          onSuccess: () => { message.success(doc.canReview ? 'Đã tải lên. Bấm “Đăng ngay” khi sẵn sàng.' : 'Đã tải lên. Bấm “Gửi duyệt” khi sẵn sàng.'); onClose() },
          onSettled: () => setProgress(undefined),
        })
      }}>
      <Alert type="info" showIcon style={{ marginBottom: 12 }} message={replacing
        ? 'Bản này chưa được duyệt nên chưa khóa đào tạo nào dùng; tệp cũ được thay thế.'
        : 'Bản hiện hành vẫn được dùng cho tới khi bản mới được duyệt. Hoạt động khóa đào tạo đã gắn bản cũ giữ nguyên bản cũ.'} />
      <Upload.Dragger accept={DOCUMENT_ACCEPT} maxCount={1} showUploadList={false} beforeUpload={(f) => { setFile(f); return false }}>
        <p className="ant-upload-drag-icon"><InboxOutlined /></p>
        <p>{file ? `Đã chọn: ${file.name}` : `Kéo thả hoặc bấm để chọn tệp (${DOCUMENT_ACCEPT.split(',').join(', ')})`}</p>
      </Upload.Dragger>
      {progress !== undefined && <Progress percent={progress} size="small" />}
      <label htmlFor="doc-change-note" style={{ display: 'block', margin: '16px 0 8px' }}>Nội dung thay đổi</label>
      <Input.TextArea id="doc-change-note" rows={3} maxLength={1000} showCount value={note} onChange={(e) => setNote(e.target.value)} />
    </Modal>
  )
}

function NoteModal({ kind, doc, versionNo, onClose }: {
  kind: 'return' | 'approve' | 'unpublish'
  doc: DocumentDetail
  versionNo?: number
  onClose: () => void
}) {
  const [form] = Form.useForm<{ note?: string }>()
  const act = useDocumentActions(doc.documentId)
  const { message } = App.useApp()
  const cfg = {
    return: { title: `Yêu cầu chỉnh sửa bản ${versionNo}`, ok: 'Trả về', label: 'Nội dung cần chỉnh sửa', required: true },
    approve: { title: `Duyệt bản ${versionNo}`, ok: 'Duyệt', label: 'Ghi chú (không bắt buộc)', required: false },
    unpublish: { title: 'Ngừng công bố tài liệu', ok: 'Ngừng công bố', label: 'Lý do', required: true },
  }[kind]
  const saving = act.returnToAuthor.isPending || act.approve.isPending || act.unpublish.isPending
  const finish = (v: { note?: string }) => {
    const note = v.note?.trim()
    const ok = (text: string) => ({ onSuccess: () => { message.success(text); onClose() } })
    if (kind === 'return') act.returnToAuthor.mutate(note!, ok('Đã trả về người đăng'))
    else if (kind === 'approve') act.approve.mutate(note, ok('Đã duyệt'))
    else act.unpublish.mutate(note!, ok('Đã ngừng công bố'))
  }
  return (
    <Modal open title={cfg.title} okText={cfg.ok} onOk={form.submit} confirmLoading={saving}
      okButtonProps={{ danger: kind === 'unpublish' }} onCancel={onClose} destroyOnHidden>
      {kind === 'approve' && (
        <Alert type="info" showIcon style={{ marginBottom: 12 }}
          message={doc.status === 'UNPUBLISHED'
            ? 'Bản này thành bản hiện hành; tài liệu vẫn ngừng công bố cho tới khi bấm “Công bố lại”.'
            : 'Bản này thành bản hiện hành trong kho. Phiên bản đã duyệt không sửa được; hoạt động khóa đào tạo đã gắn bản cũ giữ nguyên.'} />
      )}
      {kind === 'approve' && doc.visibility === 'RESTRICTED' && (
        <div style={{ marginBottom: 12 }}>Phạm vi: <AccessSummary visibility={doc.visibility} access={doc.access} /></div>
      )}
      {kind === 'unpublish' && (
        <Alert type="warning" showIcon style={{ marginBottom: 12 }}
          message="Tài liệu không còn trong kho; người đang học các khóa đã gắn tài liệu vẫn mở được." />
      )}
      <Form form={form} layout="vertical" onFinish={finish}>
        <Form.Item name="note" label={cfg.label}
          rules={cfg.required ? [{ required: true, whitespace: true, message: `Nhập ${cfg.label.toLowerCase()}` }] : undefined}>
          <Input.TextArea rows={4} maxLength={1000} showCount autoFocus />
        </Form.Item>
      </Form>
    </Modal>
  )
}

function Versions({ doc }: { doc: DocumentDetail }) {
  const columns: ColumnsType<DocumentVersionDto> = [
    { title: 'Bản', width: 90, render: (_, v) => <>{v.versionNo}{v.isCurrent && <div className="bravo-sub">Hiện hành</div>}</> },
    {
      title: 'Tệp',
      render: (_, v) => (
        <Space align="start">
          <FileIcon mime={v.mimeType} name={v.fileName} />
          <div>
            <a href={documentFileUrl(doc.documentId, { versionId: v.documentVersionId, download: true })}>{v.fileName}</a>
            <div className="bravo-sub">{fmtSize(v.fileSizeBytes)}</div>
          </div>
        </Space>
      ),
    },
    {
      title: 'Thay đổi / phản hồi', responsive: ['lg'],
      render: (_, v) => (
        <>
          {v.changeNote && <div>{v.changeNote}</div>}
          {v.reviewNote && <div className="bravo-sub">Phản hồi: {v.reviewNote}</div>}
          {!v.changeNote && !v.reviewNote && '—'}
        </>
      ),
    },
    { title: 'Người tải · thời điểm', width: 200, responsive: ['md'], render: (_, v) => <>{v.uploaderName}<div className="bravo-sub">{fmtDateTime(v.uploadedAt)}</div></> },
    { title: 'Đang dùng', width: 110, align: 'right', render: (_, v) => (v.usageCount ? `${v.usageCount} hoạt động` : '—') },
    { title: 'Trạng thái', width: 130, render: (_, v) => <LabelTag map={DOCUMENT_VERSION_STATUS} code={v.status} /> },
  ]
  return <Table rowKey="documentVersionId" size="small" pagination={false} columns={columns} dataSource={doc.versions} scroll={{ x: 600 }} />
}

function AccessTab({ doc }: { doc: DocumentDetail }) {
  const [form] = Form.useForm<AccessValues>()
  const act = useDocumentActions(doc.documentId)
  const { message } = App.useApp()
  if (!doc.canEditAccess) {
    return (
      <Space direction="vertical">
        <AccessSummary visibility={doc.visibility} access={doc.access} />
        <Typography.Text type="secondary">Tài liệu đã gửi duyệt hoặc đã công bố: chỉ Quản lý đào tạo được đổi phạm vi truy cập.</Typography.Text>
      </Space>
    )
  }
  return (
    <Form form={form} layout="vertical" style={{ maxWidth: 560 }}
      initialValues={{
        visibility: doc.visibility as AccessValues['visibility'],
        departmentIds: doc.access.filter((a) => a.departmentId).map((a) => a.departmentId!),
        roleCodes: doc.access.filter((a) => a.roleCode).map((a) => a.roleCode!),
      }}
      onFinish={(v) => act.setAccess.mutate(
        { visibility: v.visibility, departmentIds: v.departmentIds ?? [], roleCodes: v.roleCodes ?? [] },
        { onSuccess: () => message.success('Đã lưu phạm vi truy cập') },
      )}>
      {!doc.canReview && (
        <Alert type="info" showIcon style={{ marginBottom: 12 }} message="Phạm vi bạn chọn là đề xuất; Quản lý đào tạo xem lại khi duyệt." />
      )}
      <AccessFields form={form} />
      <Button type="primary" htmlType="submit" loading={act.setAccess.isPending}>Lưu phạm vi</Button>
    </Form>
  )
}

function History({ id }: { id: number }) {
  const { data = [], isLoading } = useDocumentHistory(id, true)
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
