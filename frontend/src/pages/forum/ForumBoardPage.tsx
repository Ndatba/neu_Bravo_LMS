import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Alert, App, Button, Card, Segmented, Space, Spin, Switch } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { PaperClipOutlined, PlusOutlined, PushpinOutlined } from '@ant-design/icons'
import { useBoardSettings, useCreateTopic, useForumBoard, useTopics, type TopicFilter } from '../../api/forum'
import type { ForumBoard, TopicListItem } from '../../api/types'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import StatusTag from '../../components/StatusTag'
import { pager, useListFilter } from '../../lib/listFilter'
import { fmtDateTime } from '../../lib/time'
import { AuthorBadge, BoardStatus, ForumError, PostEditorModal, boardKind, boardTitle } from './shared'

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
  const { filter, patch, clear, active, setPage } = useListFilter<TopicFilter>({ page: 1, pageSize: 20 })
  const topics = useTopics(key, filter, board.isSuccess)
  const [creating, setCreating] = useState(false)
  const create = useCreateTopic(key)
  const navigate = useNavigate()
  const { message } = App.useApp()

  if (board.isLoading) return <Spin style={{ display: 'block', margin: 48 }} />
  if (board.isError || !board.data) return <ForumError error={board.error} />
  const b = board.data

  const columns: ColumnsType<TopicListItem> = [
    {
      title: 'Chủ đề',
      render: (_, t) => (
        <>
          <Space size={8} wrap>
            <Link to={`/forum/topics/${t.topicId}`}>{t.title}</Link>
            {t.isPinned && <span className="bravo-sub"><PushpinOutlined aria-hidden /> Ghim</span>}
            {t.hasAttachment && <PaperClipOutlined aria-label="Có tệp đính kèm" />}
          </Space>
          <div className="bravo-sub bravo-clamp-2">{t.excerpt}</div>
        </>
      ),
    },
    { title: 'Người đăng', width: 190, responsive: ['md'], render: (_, t) => <>{t.authorName}<AuthorBadge badge={t.authorBadge} /><div className="bravo-sub">{fmtDateTime(t.createdAt)}</div></> },
    { title: 'Phản hồi', width: 90, align: 'right', render: (_, t) => t.replyCount },
    { title: 'Hoạt động cuối', width: 150, responsive: ['lg'], render: (_, t) => fmtDateTime(t.lastActivityAt) },
    {
      title: 'Trạng thái', width: 130,
      render: (_, t) => (t.isHidden ? <StatusTag>Đã ẩn</StatusTag> : t.isResolved ? <StatusTag tone="success">Đã giải đáp</StatusTag> : '—'),
    },
  ]

  return (
    <div className="bravo-stack">
      <PageHeader title={boardTitle(b)} parents={[['Diễn đàn', '/forum']]} status={<BoardStatus board={b} />}
        sub={boardKind(b) + (b.kind === 'CLASS' ? ` · Khóa ${b.courseCode} – ${b.courseName}` : '')}
        actions={<Button type="primary" icon={<PlusOutlined />} disabled={!b.canPost} onClick={() => setCreating(true)}>Tạo chủ đề</Button>} />
      {!b.canPost && b.postBlock && <Alert type="info" showIcon message={b.postBlock} />}
      {b.canConfigure && <Card size="small" id="cai-dat"><BoardSettings board={b} /></Card>}

      <Card>
        <FilterBar active={active} onClear={clear}>
          <SearchBox label="Tìm chủ đề" placeholder="Tiêu đề hoặc nội dung" value={filter.keyword} onSearch={(keyword) => patch({ keyword })} />
          <div style={{ maxWidth: '100%', overflowX: 'auto' }}>
            <Segmented options={FILTERS} value={filter.filter ?? ''} aria-label="Lọc chủ đề" onChange={(v) => patch({ filter: v || undefined })} />
          </div>
        </FilterBar>
        <DataTable rowKey="topicId" size="middle" loading={topics.isFetching} columns={columns} dataSource={topics.data?.items} scroll={{ x: 520 }}
          locale={{ emptyText: active ? 'Không có chủ đề phù hợp bộ lọc.' : 'Chưa có chủ đề nào.' }}
          pagination={pager(filter, topics.data?.total, 'chủ đề', setPage)} />
      </Card>

      {creating && (
        <PostEditorModal title="Tạo chủ đề" okText="Đăng chủ đề" isTopic loading={create.isPending}
          onClose={() => setCreating(false)}
          onSubmit={(v) => create.mutate(v, {
            onSuccess: (d) => { message.success('Đã đăng chủ đề'); navigate(`/forum/topics/${d.topic.postId}`) },
            onError: (e) => message.error(e.message),
          })} />
      )}
    </div>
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
    <Space wrap size={[24, 8]}>
      <Space size={8}>
        <Switch checked={board.enabled} loading={save.isPending} onChange={(v) => apply(v, board.readOnly)} id="board-enabled" />
        <label htmlFor="board-enabled">Bật diễn đàn</label>
      </Space>
      <Space size={8}>
        <Switch checked={board.readOnly} loading={save.isPending} disabled={!board.enabled}
          onChange={(v) => apply(board.enabled, v)} id="board-readonly" />
        <label htmlFor="board-readonly">Chỉ đọc</label>
      </Space>
      <span className="bravo-sub">
        Tắt: học viên không còn thấy diễn đàn, bài viết vẫn được giữ. Chỉ đọc: xem được, không đăng bài mới.
      </span>
    </Space>
  )
}
