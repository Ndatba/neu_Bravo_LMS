import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Alert, Button, Checkbox, Form, Input, Modal, Result, Space, Tag, Typography, Upload } from 'antd'
import { PaperClipOutlined, UploadOutlined } from '@ant-design/icons'
import { ApiError } from '../../api/http'
import { attachmentUrl, type PostInput } from '../../api/forum'
import type { ForumBoard, ForumPostDto } from '../../api/types'
import { fmtDateTime } from '../../lib/time'

export const TITLE_MAX = 250
export const CONTENT_MAX = 10000
const FILE_MAX_MB = 20

/** Tên diễn đàn: chung khóa hoặc riêng lớp. */
export function boardTitle(b: Pick<ForumBoard, 'courseCode' | 'courseName' | 'classCode' | 'className'>) {
  return b.classCode ? `Lớp ${b.classCode} – ${b.className}` : `${b.courseCode} – ${b.courseName}`
}

/** Nhãn trạng thái diễn đàn: loại, chỉ đọc, đã tắt, quyền điều hành. */
export function BoardTags({ board }: { board: ForumBoard }) {
  return (
    <Space size={4} wrap>
      <Tag color={board.kind === 'CLASS' ? 'purple' : 'cyan'}>{board.kind === 'CLASS' ? 'Diễn đàn lớp' : 'Diễn đàn chung khóa'}</Tag>
      {!board.enabled && <Tag color="red">Đã tắt</Tag>}
      {board.enabled && board.readOnly && <Tag color="orange">Chỉ đọc</Tag>}
      {board.canModerate && <Tag color="blue">Bạn điều hành</Tag>}
    </Space>
  )
}

export function AuthorBadge({ badge }: { badge?: string | null }) {
  if (!badge) return null
  return <Tag color={badge === 'GV' ? 'geekblue' : 'magenta'} style={{ marginInlineStart: 4 }}>{badge}</Tag>
}

/** Lỗi tải diễn đàn/chủ đề: 403 (ngoài khóa/lớp, diễn đàn tắt) hoặc 404. */
export function ForumError({ error }: { error: unknown }) {
  const status = error instanceof ApiError ? error.status : 500
  const message = error instanceof Error ? error.message : 'Không tải được diễn đàn.'
  return (
    <Result status={status === 403 ? '403' : status === 404 ? '404' : 'error'}
      title={status === 403 ? 'Không có quyền truy cập' : status === 404 ? 'Không tìm thấy' : 'Có lỗi xảy ra'}
      subTitle={message} extra={<Link to="/forum">Về danh sách diễn đàn</Link>} />
  )
}

/** Nội dung bài viết: văn bản thuần, giữ xuống dòng; React tự mã hóa ký tự HTML (NFR-S06). */
export function PostContent({ post }: { post: ForumPostDto }) {
  if (post.isHidden && post.content == null) {
    return <Typography.Text type="secondary" italic>Nội dung đã bị ẩn bởi người điều hành.</Typography.Text>
  }
  return (
    <>
      {post.isHidden && (
        <Alert type="warning" showIcon style={{ marginBottom: 8 }}
          message={`Bài viết đang bị ẩn${post.hiddenReason ? ` – lý do: ${post.hiddenReason}` : ''}`}
          description="Chỉ người điều hành thấy nội dung này." />
      )}
      <Typography.Paragraph style={{ whiteSpace: 'pre-wrap', marginBottom: post.attachmentName ? 8 : 0, opacity: post.isHidden ? 0.6 : 1 }}>
        {post.content}
      </Typography.Paragraph>
      {post.attachmentName && (
        <a href={attachmentUrl(post.postId)} target="_blank" rel="noreferrer"><PaperClipOutlined /> {post.attachmentName}</a>
      )}
    </>
  )
}

export function PostMeta({ post }: { post: ForumPostDto }) {
  return (
    <Typography.Text type="secondary" style={{ fontSize: 13 }}>
      <Typography.Text strong>{post.authorName}</Typography.Text>
      <AuthorBadge badge={post.authorBadge} />
      {' · '}{fmtDateTime(post.createdAt)}
      {post.editedAt && <span title={`Sửa lúc ${fmtDateTime(post.editedAt)}`}> · đã sửa</span>}
    </Typography.Text>
  )
}

interface EditorValues {
  title?: string
  content: string
  removeAttachment?: boolean
}

/**
 * Hộp soạn bài (tạo chủ đề, sửa bài): tiêu đề (chỉ chủ đề), nội dung văn bản thuần, tối đa một tệp (PL-07).
 * Sửa bài có tệp cũ: chọn tệp mới để thay, hoặc đánh dấu gỡ tệp.
 */
export function PostEditorModal({ title, okText, isTopic, initial, loading, onClose, onSubmit }: {
  title: string
  okText: string
  isTopic: boolean
  initial?: { title?: string | null; content?: string | null; attachmentName?: string | null }
  loading: boolean
  onClose: () => void
  onSubmit: (v: PostInput) => void
}) {
  const [form] = Form.useForm<EditorValues>()
  const [file, setFile] = useState<File | null>(null)
  const removeAttachment = Form.useWatch('removeAttachment', form)
  return (
    <Modal open title={title} okText={okText} cancelText="Đóng" onOk={form.submit} confirmLoading={loading}
      onCancel={onClose} destroyOnHidden width={680}>
      <Form form={form} layout="vertical" initialValues={{ title: initial?.title ?? '', content: initial?.content ?? '' }}
        onFinish={(v) => onSubmit({ title: v.title?.trim(), content: v.content, file, removeAttachment: v.removeAttachment })}>
        {isTopic && (
          <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, whitespace: true, message: 'Nhập tiêu đề' }]}>
            <Input maxLength={TITLE_MAX} showCount autoFocus />
          </Form.Item>
        )}
        <Form.Item name="content" label="Nội dung" extra="Văn bản thuần, giữ nguyên xuống dòng."
          rules={[{ required: true, whitespace: true, message: 'Nhập nội dung' }]}>
          <Input.TextArea rows={8} maxLength={CONTENT_MAX} showCount autoFocus={!isTopic} />
        </Form.Item>
        {initial?.attachmentName && (
          <Form.Item name="removeAttachment" valuePropName="checked" style={{ marginBottom: 8 }}>
            <Checkbox disabled={!!file}>Gỡ tệp hiện tại: {initial.attachmentName}</Checkbox>
          </Form.Item>
        )}
        <AttachmentPicker file={file} onChange={setFile} disabled={!!removeAttachment}
          label={initial?.attachmentName ? 'Thay bằng tệp mới' : 'Đính kèm một tệp'} />
      </Form>
    </Modal>
  )
}

/** Chọn tối đa một tệp, chỉ giữ ở trình duyệt cho tới khi gửi bài. */
export function AttachmentPicker({ file, onChange, disabled, label = 'Đính kèm một tệp' }: {
  file: File | null
  onChange: (f: File | null) => void
  disabled?: boolean
  label?: string
}) {
  const [error, setError] = useState<string>()
  return (
    <Space direction="vertical" size={4}>
      <Upload maxCount={1} disabled={disabled}
        fileList={file ? [{ uid: 'f', name: file.name, status: 'done' }] : []}
        beforeUpload={(f) => {
          if (f.size > FILE_MAX_MB * 1024 * 1024) { setError(`Tệp tối đa ${FILE_MAX_MB} MB.`); return Upload.LIST_IGNORE }
          setError(undefined)
          onChange(f)
          return false
        }}
        onRemove={() => { onChange(null); return true }}>
        <Button icon={<UploadOutlined />} disabled={disabled}>{label}</Button>
      </Upload>
      <Typography.Text type={error ? 'danger' : 'secondary'} style={{ fontSize: 12 }}>
        {error ?? `Tối đa một tệp, ${FILE_MAX_MB} MB, loại tệp theo cấu hình chung của hệ thống.`}
      </Typography.Text>
    </Space>
  )
}
