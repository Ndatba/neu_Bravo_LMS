import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Card, Empty, Input, List, Space, Switch, Typography } from 'antd'
import { CommentOutlined, TeamOutlined } from '@ant-design/icons'
import { boardPath, useForumBoards } from '../../api/forum'
import { useMe } from '../../api/auth'
import { hasAnyRole } from '../../auth/roles'
import StatusTag from '../../components/StatusTag'
import { fmtDateTime } from '../../lib/time'
import { BoardTags, boardTitle } from './shared'

/**
 * FR05-02: danh sách diễn đàn người dùng tham gia — diễn đàn chung của khóa đã ghi danh/phụ trách và diễn đàn riêng của lớp.
 * QLĐT bật "Tất cả diễn đàn" để xem và cấu hình mọi diễn đàn.
 */
export default function ForumBoardsPage() {
  const { data: me } = useMe()
  const isManager = hasAnyRole(me?.roles, ['TM'])
  const [keyword, setKeyword] = useState('')
  const [all, setAll] = useState(isManager)
  const { data, isFetching } = useForumBoards(keyword, all && isManager)
  const navigate = useNavigate()

  return (
    <Card title="Diễn đàn">
      <Space wrap style={{ marginBottom: 16 }}>
        <Input.Search allowClear placeholder="Tìm theo mã, tên khóa hoặc lớp" style={{ width: 340 }} enterButton
          aria-label="Tìm diễn đàn" onSearch={(v) => setKeyword(v.trim())} />
        {isManager && (
          <Space>
            <Switch checked={all} onChange={setAll} aria-label="Tất cả diễn đàn" />
            <span>Tất cả diễn đàn</span>
          </Space>
        )}
      </Space>
      <List
        loading={isFetching}
        dataSource={data}
        locale={{ emptyText: <Empty description="Bạn chưa tham gia diễn đàn nào. Diễn đàn mở khi bạn học hoặc dạy một khóa/lớp." /> }}
        pagination={data && data.length > 20 ? { pageSize: 20, showSizeChanger: false } : false}
        renderItem={(b) => (
          <List.Item key={`${b.courseId}-${b.classId ?? 0}`} style={{ cursor: 'pointer' }} onClick={() => navigate(boardPath(b))}>
            <List.Item.Meta
              avatar={b.kind === 'CLASS' ? <TeamOutlined style={{ fontSize: 22, color: '#722ed1' }} /> : <CommentOutlined style={{ fontSize: 22, color: '#13a8a8' }} />}
              title={
                <Space wrap size={4}>
                  <Typography.Link onClick={() => navigate(boardPath(b))}>{boardTitle(b)}</Typography.Link>
                  <BoardTags board={b} />
                </Space>
              }
              description={
                <Space wrap split="·" size={6}>
                  {b.kind === 'CLASS' && <span>{b.courseCode} – {b.courseName}</span>}
                  {b.kind === 'COURSE' && <StatusTag code={b.deliveryMode} />}
                  <span>{b.topicCount} chủ đề</span>
                  <span>{b.lastActivityAt ? `Hoạt động gần nhất ${fmtDateTime(b.lastActivityAt)}` : 'Chưa có bài viết'}</span>
                </Space>
              }
            />
          </List.Item>
        )}
      />
    </Card>
  )
}
