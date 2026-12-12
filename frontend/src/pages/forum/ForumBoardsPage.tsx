import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Card, Space, Switch, Table } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { boardPath, useForumBoards } from '../../api/forum'
import type { ForumBoard } from '../../api/types'
import { useMe } from '../../api/auth'
import { hasAnyRole } from '../../auth/roles'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { fmtDateTime } from '../../lib/time'
import { BoardStatus, boardKind, boardTitle } from './shared'

/**
 * FR05-02: danh sách diễn đàn người dùng tham gia — diễn đàn chung của khóa đã ghi danh/phụ trách và diễn đàn riêng của lớp.
 * QLĐT bật "Tất cả diễn đàn" để xem và cấu hình mọi diễn đàn.
 */
export default function ForumBoardsPage() {
  const { data: me } = useMe()
  const isManager = hasAnyRole(me?.roles, ['TM'])
  const [keyword, setKeyword] = useState<string>()
  const [all, setAll] = useState(isManager)
  const { data, isFetching } = useForumBoards(keyword ?? '', all && isManager)

  const columns: ColumnsType<ForumBoard> = [
    {
      title: 'Diễn đàn',
      render: (_, b) => (
        <>
          <Link to={boardPath(b)}>{boardTitle(b)}</Link>
          <div className="bravo-sub">{boardKind(b)}{b.kind === 'CLASS' && ` · ${b.courseCode} – ${b.courseName}`}</div>
        </>
      ),
    },
    { title: 'Chủ đề', width: 90, align: 'right', render: (_, b) => b.topicCount },
    { title: 'Hoạt động cuối', width: 160, render: (_, b) => fmtDateTime(b.lastActivityAt) || '—' },
    { title: 'Trạng thái', width: 130, render: (_, b) => <BoardStatus board={b} /> },
  ]

  return (
    <>
      <PageHeader title="Diễn đàn" />
      <Card>
        <FilterBar active={!!keyword} onClear={() => setKeyword(undefined)}>
          <SearchBox label="Tìm diễn đàn" placeholder="Mã, tên khóa hoặc lớp" value={keyword} onSearch={setKeyword} />
          {isManager && (
            <Space size={8}>
              <Switch id="all-boards" checked={all} onChange={setAll} />
              <label htmlFor="all-boards">Tất cả diễn đàn</label>
            </Space>
          )}
        </FilterBar>
        <Table rowKey={(b) => `${b.courseId}-${b.classId ?? 0}`} size="middle" loading={isFetching} columns={columns} dataSource={data} scroll={{ x: 640 }}
          locale={{ emptyText: keyword ? 'Không có diễn đàn phù hợp bộ lọc.' : 'Bạn chưa tham gia diễn đàn nào. Diễn đàn mở khi bạn học hoặc dạy một khóa, lớp.' }}
          pagination={{ pageSize: 20, showSizeChanger: false, hideOnSinglePage: true }} />
      </Card>
    </>
  )
}
