import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Alert, App, Breadcrumb, Button, Card, Form, Input, Space, Spin, Tag, Tooltip, Typography } from 'antd'
import {
  CheckCircleFilled, CheckCircleOutlined, EditOutlined, EyeInvisibleOutlined, EyeOutlined, PushpinFilled, PushpinOutlined,
} from '@ant-design/icons'
import { boardPath, useAccept, useEditPost, useHidePost, usePin, useReply, useTopic, useUnhidePost } from '../../api/forum'
import type { ForumPostDto, TopicDetail } from '../../api/types'
import ReasonModal from '../../components/ReasonModal'
import { AttachmentPicker, CONTENT_MAX, ForumError, PostContent, PostEditorModal, PostMeta, boardTitle } from './shared'

/**
 * Chi tiết chủ đề (FR05-04 → FR05-06): phản hồi, sửa bài của mình, đánh dấu câu trả lời (tác giả chủ đề hoặc người điều hành),
 * ghim, ẩn/hiện bài (lý do ghi nhật ký).
 */
export default function TopicPage() {
  const id = Number(useParams().id)
  const { data, isLoading, isError, error } = useTopic(id)
  if (isLoading) return <Spin style={{ display: 'block', margin: 48 }} />
  if (isError || !data) return <ForumError error={error} />
  return <TopicView key={id} d={data} />
}

function TopicView({ d }: { d: TopicDetail }) {
  const { message } = App.useApp()
  const topicId = d.topic.postId
  const accept = useAccept(topicId)
  const pin = usePin(topicId)
  const edit = useEditPost()
  const hide = useHidePost()
  const unhide = useUnhidePost()
  const [editing, setEditing] = useState<ForumPostDto>()
  const [hiding, setHiding] = useState<ForumPostDto>()
  const fail = (e: Error) => message.error(e.message)
  const accepted = d.replies.find((r) => r.postId === d.acceptedReplyId)

  const moderation = (p: ForumPostDto) => [
    p.canEdit && <Button key="e" size="small" type="text" icon={<EditOutlined />} onClick={() => setEditing(p)}>Sửa</Button>,
    p.canHide && (p.isHidden
      ? <Button key="h" size="small" type="text" icon={<EyeOutlined />} loading={unhide.isPending}
          onClick={() => unhide.mutate(p.postId, { onSuccess: () => message.success('Đã hiện lại bài viết'), onError: fail })}>Hiện lại</Button>
      : <Button key="h" size="small" type="text" danger icon={<EyeInvisibleOutlined />} onClick={() => setHiding(p)}>Ẩn</Button>),
  ].filter(Boolean)

  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Breadcrumb items={[
        { title: <Link to="/forum">Diễn đàn</Link> },
        { title: <Link to={boardPath(d.board)}>{boardTitle(d.board)}</Link> },
        { title: 'Chủ đề' },
      ]} />

      <Card
        title={
          <Space wrap size={6} style={{ whiteSpace: 'normal' }}>
            {d.isPinned && <PushpinFilled style={{ color: '#fa8c16' }} aria-label="Đã ghim" />}
            <span>{d.topic.title}</span>
            {d.acceptedReplyId && <Tag color="success" icon={<CheckCircleOutlined />}>Đã giải đáp</Tag>}
            {d.topic.isHidden && <Tag color="red">Đã ẩn</Tag>}
          </Space>
        }
        extra={d.canPin && (
          <Button icon={d.isPinned ? <PushpinFilled /> : <PushpinOutlined />} loading={pin.isPending}
            onClick={() => pin.mutate(!d.isPinned, { onSuccess: () => message.success(d.isPinned ? 'Đã bỏ ghim' : 'Đã ghim chủ đề'), onError: fail })}>
            {d.isPinned ? 'Bỏ ghim' : 'Ghim'}
          </Button>
        )}
        actions={moderation(d.topic).length ? [<Space key="a">{moderation(d.topic)}</Space>] : undefined}
      >
        <Space direction="vertical" size={8} style={{ width: '100%' }}>
          <PostMeta post={d.topic} />
          <PostContent post={d.topic} />
        </Space>
      </Card>

      {accepted && (
        <Alert type="success" showIcon icon={<CheckCircleFilled />}
          message={<>Câu trả lời được chọn: <a href={`#post-${accepted.postId}`}>phản hồi của {accepted.authorName}</a></>}
          description={d.acceptedByName && `Đánh dấu bởi ${d.acceptedByName}${d.acceptedByStaff ? ' (xác nhận chuyên môn)' : ''}`} />
      )}

      <Card title={`${d.replies.length} phản hồi`} styles={{ body: { padding: d.replies.length ? 0 : undefined } }}>
        {d.replies.length === 0 && <Typography.Text type="secondary">Chưa có phản hồi nào.</Typography.Text>}
        {d.replies.map((r) => (
          <div key={r.postId} id={`post-${r.postId}`} style={{
            padding: '12px 16px', borderBottom: '1px solid #f0f0f0',
            borderLeft: r.isAccepted ? '4px solid #52c41a' : '4px solid transparent',
            background: r.isAccepted ? '#f6ffed' : undefined,
          }}>
            <Space direction="vertical" size={6} style={{ width: '100%' }}>
              <Space wrap style={{ justifyContent: 'space-between', width: '100%' }}>
                <Space size={6} wrap>
                  <PostMeta post={r} />
                  {r.isAccepted && <Tag color="success" icon={<CheckCircleOutlined />}>Câu trả lời được chọn</Tag>}
                </Space>
                <Space size={0} wrap>
                  {d.canAccept && !r.isHidden && (r.isAccepted
                    ? <Button size="small" type="text" loading={accept.isPending}
                        onClick={() => accept.mutate(null, { onSuccess: () => message.success('Đã bỏ đánh dấu'), onError: fail })}>Bỏ chọn</Button>
                    : <Tooltip title="Đánh dấu chủ đề đã được giải đáp bằng phản hồi này">
                        <Button size="small" type="text" icon={<CheckCircleOutlined />} loading={accept.isPending}
                          onClick={() => accept.mutate(r.postId, { onSuccess: () => message.success('Đã chọn câu trả lời'), onError: fail })}>
                          Chọn là câu trả lời
                        </Button>
                      </Tooltip>)}
                  {moderation(r)}
                </Space>
              </Space>
              <PostContent post={r} />
            </Space>
          </div>
        ))}
      </Card>

      {d.canReply ? <ReplyBox topicId={topicId} /> : d.replyBlock && <Alert type="info" showIcon message={d.replyBlock} />}

      {editing && (
        <PostEditorModal title={editing.parentPostId ? 'Sửa phản hồi' : 'Sửa chủ đề'} okText="Lưu" isTopic={!editing.parentPostId}
          initial={editing} loading={edit.isPending} onClose={() => setEditing(undefined)}
          onSubmit={(v) => edit.mutate({ ...v, postId: editing.postId }, {
            onSuccess: () => { message.success('Đã lưu bài viết'); setEditing(undefined) },
            onError: fail,
          })} />
      )}
      {hiding && (
        <ReasonModal title={hiding.parentPostId ? 'Ẩn phản hồi' : 'Ẩn chủ đề'} okText="Ẩn bài viết" danger loading={hide.isPending}
          warning={`Tác giả (${hiding.authorName}) sẽ nhận thông báo kèm lý do. Bài viết được giữ lại và có thể hiện lại.`}
          onClose={() => setHiding(undefined)}
          onSubmit={(reason, close) => hide.mutate({ postId: hiding.postId, reason }, {
            onSuccess: () => { message.success('Đã ẩn bài viết'); close() },
            onError: fail,
          })} />
      )}
    </Space>
  )
}

function ReplyBox({ topicId }: { topicId: number }) {
  const [form] = Form.useForm<{ content: string }>()
  const [file, setFile] = useState<File | null>(null)
  const reply = useReply(topicId)
  const { message } = App.useApp()
  return (
    <Card title="Phản hồi" size="small">
      <Form form={form} layout="vertical" onFinish={(v) => reply.mutate({ content: v.content, file }, {
        onSuccess: () => { form.resetFields(); setFile(null); message.success('Đã gửi phản hồi') },
        onError: (e) => message.error(e.message),
      })}>
        <Form.Item name="content" rules={[{ required: true, whitespace: true, message: 'Nhập nội dung phản hồi' }]}>
          <Input.TextArea rows={4} maxLength={CONTENT_MAX} showCount placeholder="Viết phản hồi (văn bản thuần)" aria-label="Nội dung phản hồi" />
        </Form.Item>
        <Space wrap align="start" style={{ justifyContent: 'space-between', width: '100%' }}>
          <AttachmentPicker file={file} onChange={setFile} />
          <Button type="primary" htmlType="submit" loading={reply.isPending}>Gửi phản hồi</Button>
        </Space>
      </Form>
    </Card>
  )
}
