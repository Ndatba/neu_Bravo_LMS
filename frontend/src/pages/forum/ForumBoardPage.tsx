import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Alert, App, Button, Card, Empty, Input, List, Segmented, Space, Spin, Switch, Tag, Tooltip, Typography } from 'antd'
import { ArrowLeftOutlined, CheckCircleOutlined, MessageOutlined, PaperClipOutlined, PlusOutlined, PushpinFilled } from '@ant-design/icons'
import { useBoardSettings, useCreateTopic, useForumBoard, useTopics, type TopicFilter } from '../../api/forum'
import type { ForumBoard } from '../../api/types'
import { fmtDateTime } from '../../lib/time'
import { AuthorBadge, BoardTags, ForumError, PostEditorModal, boardTitle } from './shared'

const FILTERS = [
  { label: 'Tất cả', value: '' },
  { label: 'Chưa có phản hồi', value: 'UNANSWERED' },
  { label: 'Chưa giải đáp', value: 'UNRESOLVED' },
  { label: 'Đã giải đáp', value: 'RESOLVED' },
  { label: 'Của tôi', value: 'MINE' },
  { label: 'Đã ghim', value: 'PINNED' },
]

/** FR05-02, FR05-03: chủ đề của một diễn đàn (khóa hoặc lớp) — tìm, lọc, tạo chủ đề; QLĐT cấu hình bật/tắt, chỉ đọc. */
export default function ForumBoardPage() {
  const params = useParams()
  const key = { courseId: Number(params.courseId), classId: params.classId ? Number(params.classId) : null }
  const board = useForumBoard(key)
  const [filter, setFilter] = useState<TopicFilter>({ page: 1, pageSize: 20 })
  const topics = useTopics(key, filter, board.isSuccess)
  const [creating, setCreating] = useState(false)
  const create = useCreateTopic(key)
  const navigate = useNavigate()
  const { message } = App.useApp()

  if (board.isLoading) return <Spin style={{ display: 'block', margin: 48 }} />
  if (board.isError || !board.data) return <ForumError error={board.error} />
  const b = board.data
  const patch = (p: Partial<TopicFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Card size="small">
        <Space direction="vertical" size={6} style={{ width: '100%' }}>
          <Link to="/forum"><ArrowLeftOutlined /> Tất cả diễn đàn</Link>
          <Space wrap>
            <Typography.Title level={4} style={{ margin: 0 }}>{boardTitle(b)}</Typography.Title>
            <BoardTags board={b} />
          </Space>
          {b.kind === 'CLASS' && <Typography.Text type="secondary">Khóa {b.courseCode} – {b.courseName}</Typography.Text>}
          {!b.canPost && b.postBlock && <Alert type="info" showIcon message={b.postBlock} />}
          {b.canConfigure && <BoardSettings board={b} />}
        </Space>
      </Card>

      <Card title="Chủ đề thảo luận" extra={
        <Tooltip title={b.canPost ? undefined : b.postBlock}>
          <Button type="primary" icon={<PlusOutlined />} disabled={!b.canPost} onClick={() => setCreating(true)}>Tạo chủ đề</Button>
        </Tooltip>
      }>
        <Space wrap style={{ marginBottom: 12 }}>
          <Input.Search allowClear placeholder="Tìm trong tiêu đề và nội dung" style={{ width: 320 }} enterButton
            aria-label="Tìm chủ đề" onSearch={(v) => patch({ keyword: v.trim() || undefined })} />
          <Segmented options={FILTERS} value={filter.filter ?? ''} onChange={(v) => patch({ filter: (v as string) || undefined })} />
        </Space>
        <List
          loading={topics.isFetching}
          dataSource={topics.data?.items}
          locale={{ emptyText: <Empty description={filter.keyword || filter.filter ? 'Không có chủ đề phù hợp' : 'Chưa có chủ đề nào'} /> }}
          pagination={{
            current: filter.page, pageSize: filter.pageSize, total: topics.data?.total, hideOnSinglePage: true,
            onChange: (page) => setFilter((f) => ({ ...f, page })),
          }}
          renderItem={(t) => (
            <List.Item key={t.topicId} style={{ cursor: 'pointer', opacity: t.isHidden ? 0.6 : 1 }}
              onClick={() => navigate(`/forum/topics/${t.topicId}`)}
              extra={
                <Space direction="vertical" size={0} align="end" style={{ minWidth: 110 }}>
                  <span><MessageOutlined /> {t.replyCount}</span>
                  <Typography.Text type="secondary" style={{ fontSize: 12 }}>{fmtDateTime(t.lastActivityAt)}</Typography.Text>
                </Space>
              }>
              <List.Item.Meta
                title={
                  <Space wrap size={4}>
                    {t.isPinned && <Tooltip title="Đã ghim"><PushpinFilled style={{ color: '#fa8c16' }} /></Tooltip>}
                    <Typography.Link onClick={() => navigate(`/forum/topics/${t.topicId}`)}>{t.title}</Typography.Link>
                    {t.isResolved && <Tag color="success" icon={<CheckCircleOutlined />}>Đã giải đáp</Tag>}
                    {t.isHidden && <Tag color="red">Đã ẩn</Tag>}
                    {t.hasAttachment && <PaperClipOutlined />}
                  </Space>
                }
                description={
                  <>
                    <Typography.Paragraph type="secondary" ellipsis={{ rows: 1 }} style={{ margin: 0 }}>{t.excerpt}</Typography.Paragraph>
                    <Typography.Text type="secondary" style={{ fontSize: 12 }}>
                      {t.authorName}<AuthorBadge badge={t.authorBadge} /> · {fmtDateTime(t.createdAt)}
                    </Typography.Text>
                  </>
                }
              />
            </List.Item>
          )}
        />
      </Card>

      {creating && (
        <PostEditorModal title="Tạo chủ đề" okText="Đăng chủ đề" isTopic loading={create.isPending}
          onClose={() => setCreating(false)}
          onSubmit={(v) => create.mutate(v, {
            onSuccess: (d) => { message.success('Đã đăng chủ đề'); navigate(`/forum/topics/${d.topic.postId}`) },
            onError: (e) => message.error(e.message),
          })} />
      )}
    </Space>
  )
}

/** FR05-01, FR05-07: QLĐT bật/tắt diễn đàn và chuyển chỉ đọc (lớp kết thúc tự chuyển chỉ đọc). */
function BoardSettings({ board }: { board: ForumBoard }) {
  const save = useBoardSettings()
  const { message } = App.useApp()
  const apply = (enabled: boolean, readOnly: boolean) =>
    save.mutate({ courseId: board.courseId, classId: board.classId, enabled, readOnly }, {
      onSuccess: () => message.success('Đã lưu cấu hình diễn đàn'),
      onError: (e) => message.error(e.message),
    })
  return (
    <Space wrap size={24} style={{ paddingTop: 4 }}>
      <Space>
        <Switch checked={board.enabled} loading={save.isPending} onChange={(v) => apply(v, board.readOnly)} aria-label="Bật diễn đàn" />
        <span>Bật diễn đàn</span>
      </Space>
      <Space>
        <Switch checked={board.readOnly} loading={save.isPending} disabled={!board.enabled}
          onChange={(v) => apply(board.enabled, v)} aria-label="Chỉ đọc" />
        <span>Chỉ đọc</span>
      </Space>
      <Typography.Text type="secondary" style={{ fontSize: 12 }}>
        Tắt: học viên không còn thấy diễn đàn, bài viết vẫn được giữ. Chỉ đọc: xem được, không đăng bài mới.
      </Typography.Text>
    </Space>
  )
}
