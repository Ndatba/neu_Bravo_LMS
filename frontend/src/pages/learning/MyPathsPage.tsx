import { useState } from 'react'
import { Alert, Button, Card, Segmented, Skeleton } from 'antd'
import EmptyState from '../../components/EmptyState'
import { useMyTasks } from '../../api/learning'
import type { TaskPath } from '../../api/types'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import PathCard, { byUrgency } from './PathCard'

type View = 'all' | 'open' | 'overdue' | 'done'
const MATCH: Record<View, (p: TaskPath) => boolean> = {
  all: () => true,
  open: (p) => !p.isCompleted,
  overdue: (p) => p.isOverdue,
  done: (p) => p.isCompleted,
}

/** NV-04 Chương trình đào tạo đã giao cho tôi. Chương trình chỉ được giao, không tự đăng ký. */
export default function MyPathsPage() {
  const { data, isLoading, error, refetch } = useMyTasks()
  const [q, setQ] = useState<string>()
  const [view, setView] = useState<View>('all')
  const all = data?.paths ?? []
  const kw = (q ?? '').toLocaleLowerCase('vi')
  const list = all.filter(MATCH[view]).filter((p) => `${p.code} ${p.name}`.toLocaleLowerCase('vi').includes(kw)).sort(byUrgency)
  const label = (text: string, v: View) => ({ value: v, label: `${text} (${all.filter(MATCH[v]).length})` })
  return (
    <div className="bravo-stack">
      <PageHeader title="Chương trình đào tạo" />
      {isLoading && <Card><Skeleton active /></Card>}
      {error && <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />}
      {data && all.length === 0 && <Card><EmptyState kind="course" description="Bạn chưa được giao chương trình đào tạo nào." /></Card>}
      {all.length > 0 && (
        <FilterBar active={!!q || view !== 'all'} onClear={() => { setQ(undefined); setView('all') }}>
          <SearchBox label="Tìm chương trình" placeholder="Mã hoặc tên" value={q} onSearch={setQ} />
          <Segmented aria-label="Tiến độ" value={view} onChange={(v) => setView(v)}
            options={[label('Tất cả', 'all'), label('Chưa xong', 'open'), label('Quá hạn', 'overdue'), label('Hoàn thành', 'done')]} />
        </FilterBar>
      )}
      {all.length > 0 && list.length === 0 && <Card><div className="bravo-sub">Không có chương trình phù hợp bộ lọc.</div></Card>}
      {list.map((p) => <PathCard key={p.trainingAssignmentId} p={p} />)}
    </div>
  )
}
