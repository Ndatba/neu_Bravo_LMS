import { Link } from 'react-router-dom'
import { Card, Select } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { boardPath, useForumBoards } from '../../api/forum'
import type { ForumBoard } from '../../api/types'
import { useActiveRole } from '../../auth/activeRole'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import RowActions from '../../components/RowActions'
import { useListFilter } from '../../lib/listFilter'
import { fmtDateTime } from '../../lib/time'
import { BoardStatus, boardState, boardTitle } from './shared'

interface Filter {
  page?: number
  keyword?: string
  /** all: mọi diễn đàn; mine: khóa, lớp tôi học hoặc phụ trách. */
  scope?: string
  kind?: string
  state?: string
}

/**
 * FR05-02: danh sách diễn đàn — diễn đàn chung của khóa và diễn đàn riêng của lớp, hoạt động gần nhất đứng trước.
 * Người học và giảng viên thấy diễn đàn mình tham gia; QLĐT thấy mọi diễn đàn, kể cả đang tắt, để cấu hình.
 */
export default function ForumBoardsPage() {
  const isManager = useActiveRole() === 'TM'
  const { filter, patch, clear, active } = useListFilter<Filter>({ scope: 'all' })
  const { data, isFetching } = useForumBoards(filter.keyword ?? '', isManager && filter.scope !== 'mine')
  const rows = (data ?? [])
    .filter((b) => (!filter.kind || b.kind === filter.kind) && (!filter.state || boardState(b) === filter.state))
    .sort((a, b) => (b.lastActivityAt ?? '').localeCompare(a.lastActivityAt ?? '') || boardTitle(a).localeCompare(boardTitle(b), 'vi'))

  const columns: ColumnsType<ForumBoard> = [
    {
      title: 'Diễn đàn',
      render: (_, b) => (
        <>
          <Link to={boardPath(b)}>{boardTitle(b)}</Link>
          {b.kind === 'CLASS' && <div className="bravo-sub">{b.courseCode} – {b.courseName}</div>}
        </>
      ),
    },
    { title: 'Loại', width: 150, render: (_, b) => (b.kind === 'CLASS' ? 'Riêng lớp' : 'Chung khóa đào tạo') },
    { title: 'Số chủ đề', width: 100, align: 'right', render: (_, b) => b.topicCount },
    { title: 'Hoạt động gần nhất', width: 180, render: (_, b) => fmtDateTime(b.lastActivityAt) || <span className="bravo-sub">Chưa có thảo luận</span> },
    { title: 'Trạng thái', width: 130, render: (_, b) => <BoardStatus board={b} /> },
    ...(isManager ? [{
      title: 'Thao tác', width: 88, align: 'right' as const, fixed: 'right' as const,
      render: (_: unknown, b: ForumBoard) => (
        <RowActions name={`diễn đàn ${b.classCode ?? b.courseCode}`} actions={[
          { label: 'Mở diễn đàn', to: boardPath(b) },
          b.canConfigure && { label: 'Cài đặt diễn đàn', to: `${boardPath(b)}#cai-dat` },
          b.classId ? { label: 'Xem lớp', to: `/classes/${b.classId}` } : { label: 'Xem khóa đào tạo', to: `/courses/${b.courseId}` },
        ]} />
      ),
    }] : []),
  ]

  return (
    <>
      <PageHeader title="Diễn đàn" sub={isManager ? 'Quản lý thảo luận theo khóa đào tạo và lớp đào tạo. Mỗi khóa, mỗi lớp có tối đa một diễn đàn.' : undefined} />
      <Card>
        <FilterBar active={active} onClear={clear}>
          <SearchBox label="Tìm diễn đàn" placeholder="Mã, tên khóa hoặc lớp" value={filter.keyword} onSearch={(keyword) => patch({ keyword })} />
          {isManager && (
            <Select aria-label="Phạm vi" style={{ width: 200 }} value={filter.scope} onChange={(scope) => patch({ scope })}
              options={[{ value: 'all', label: 'Tất cả diễn đàn' }, { value: 'mine', label: 'Tôi đang tham gia' }]} />
          )}
          <Select allowClear aria-label="Loại diễn đàn" placeholder="Loại diễn đàn" style={{ width: 170 }} value={filter.kind} onChange={(kind) => patch({ kind })}
            options={[{ value: 'COURSE', label: 'Chung khóa đào tạo' }, { value: 'CLASS', label: 'Riêng lớp' }]} />
          <Select allowClear aria-label="Trạng thái" placeholder="Trạng thái" style={{ width: 150 }} value={filter.state} onChange={(state) => patch({ state })}
            options={[{ value: 'OPEN', label: 'Đang mở' }, { value: 'READONLY', label: 'Chỉ đọc' }, ...(isManager ? [{ value: 'OFF', label: 'Đã tắt' }] : [])]} />
        </FilterBar>
        <DataTable rowKey={(b) => `${b.courseId}-${b.classId ?? 0}`} size="middle" loading={isFetching} columns={columns} dataSource={rows} scroll={{ x: isManager ? 960 : 860 }}
          locale={emptyTable(active, clear, isManager ? 'Chưa có diễn đàn nào.' : 'Bạn chưa tham gia diễn đàn nào. Diễn đàn mở khi bạn học hoặc dạy một khóa, lớp.', 'Không có diễn đàn phù hợp bộ lọc.')}
          pagination={{
            defaultPageSize: 20, pageSizeOptions: [20, 50, 100], showSizeChanger: true,
            showTotal: (t, [a, b]) => (t ? `Hiển thị ${a}–${b} trên ${t} diễn đàn` : '0 diễn đàn'),
          }} />
      </Card>
    </>
  )
}
