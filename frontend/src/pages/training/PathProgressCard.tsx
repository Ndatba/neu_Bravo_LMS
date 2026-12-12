import { useMemo, useState } from 'react'
import { Card, Segmented, Tooltip, Typography } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { usePathProgress } from '../../api/blended'
import type { PathDetail, PathProgressCell, PathProgressLearner } from '../../api/types'
import DueDate from '../../components/DueDate'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import ProgressCell from '../../components/ProgressCell'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { fmtRate } from '../../lib/format'
import { ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'

type Filter = 'all' | 'done' | 'doing' | 'overdue'

/**
 * FR04-20: tiến độ chương trình theo từng người được giao. Mỗi chương trình tính độc lập từ ghi danh Đạt cùng khóa (BR-16) —
 * khóa được công nhận từ ghi danh khác (tự học, chương trình khác) có nhãn riêng.
 */
export default function PathProgressCard({ path }: { path: PathDetail }) {
  const { data, isLoading } = usePathProgress(path.learningPathId)
  const [filter, setFilter] = useState<Filter>('all')
  const [kw, setKw] = useState<string>()

  const rows = useMemo(() => (data?.learners ?? []).filter((l) => {
    if (filter === 'done' && !l.isCompleted) return false
    if (filter === 'doing' && l.isCompleted) return false
    if (filter === 'overdue' && !(l.isOverdue && !l.isCompleted)) return false
    const k = kw?.toLowerCase()
    return !k || l.fullName.toLowerCase().includes(k) || l.employeeCode.toLowerCase().includes(k)
  }), [data, filter, kw])

  const columns: ColumnsType<PathProgressLearner> = [
    {
      title: 'Nhân viên', fixed: 'left', width: 220,
      render: (_, l) => (
        <>
          {l.fullName}
          <div className="bravo-sub">{l.employeeCode}{l.departmentName ? ` · ${l.departmentName}` : ''}</div>
        </>
      ),
    },
    {
      title: 'Hạn', width: 200,
      render: (_, l) => (
        <>
          <DueDate date={l.dueDate} overdue={l.isOverdue && !l.isCompleted} none="Không hạn" />
          <div className="bravo-sub">Giao {fmtDateTime(l.assignedAt).slice(0, 10)}</div>
        </>
      ),
    },
    {
      title: 'Tiến độ', width: 170, sorter: (a, b) => a.percent - b.percent,
      render: (_, l) => (
        <Tooltip title={`${l.passedRequired}/${data?.requiredCount ?? 0} khóa bắt buộc đã đạt`}>
          <div tabIndex={0}><ProgressCell value={l.percent} done={l.isCompleted} /></div>
        </Tooltip>
      ),
    },
    ...(data?.courses ?? []).map((c) => ({
      title: (
        <Tooltip title={c.name}>
          <span tabIndex={0}>{c.code}{!c.isRequired && <Typography.Text type="secondary"> (tự chọn)</Typography.Text>}</span>
        </Tooltip>
      ),
      key: `c${c.courseId}`,
      width: 170,
      render: (_: unknown, l: PathProgressLearner) => <CourseCell cell={l.courses.find((x) => x.courseId === c.courseId)} />,
    })),
  ]

  return (
    <Card title="Tiến độ của nhân viên được giao">
      <FilterBar active={!!kw || filter !== 'all'} onClear={() => { setKw(undefined); setFilter('all') }}>
        <SearchBox label="Tìm nhân viên" placeholder="Tên hoặc mã nhân viên" value={kw} onSearch={setKw} />
        <Segmented<Filter> value={filter} onChange={setFilter} aria-label="Tình trạng" options={[
          { value: 'all', label: `Tất cả (${data?.learnerCount ?? 0})` },
          { value: 'doing', label: `Chưa hoàn thành (${(data?.learnerCount ?? 0) - (data?.completedCount ?? 0)})` },
          { value: 'done', label: `Hoàn thành (${data?.completedCount ?? 0})` }, { value: 'overdue', label: `Quá hạn (${data?.overdueCount ?? 0})` },
        ]} />
      </FilterBar>
      <DataTable rowKey="trainingAssignmentId" size="small" loading={isLoading} columns={columns} dataSource={rows}
        scroll={{ x: 590 + (data?.courses.length ?? 0) * 170 }} pagination={{ pageSize: 20, hideOnSinglePage: true }}
        locale={{ emptyText: 'Không có nhân viên phù hợp bộ lọc.' }} />
      <Typography.Paragraph type="secondary" style={{ marginTop: 8, marginBottom: 0 }}>
        Khóa bắt buộc tính đạt khi nhân viên có một ghi danh Đạt cùng khóa (mọi phiên bản), không phụ thuộc ghi danh do chương trình nào tạo.
        “Công nhận từ ghi danh khác”: kết quả lấy từ tự học hoặc chương trình khác.
      </Typography.Paragraph>
    </Card>
  )
}

function CourseCell({ cell }: { cell?: PathProgressCell }) {
  if (!cell) return null
  if (cell.isPassed) {
    return (
      <>
        <StatusTag tone="success">Đạt{cell.passedAt ? ` ${fmtDateTime(cell.passedAt).slice(0, 10)}` : ''}</StatusTag>
        {cell.isRecognizedFromOther && <div className="bravo-sub">Công nhận từ ghi danh khác</div>}
      </>
    )
  }
  if (!cell.currentEnrollmentId) return <Typography.Text type="secondary">Chưa ghi danh</Typography.Text>
  return (
    <>
      <LabelTag map={ENROLLMENT_STATUS} code={cell.currentStatus ?? 'IN_PROGRESS'} />
      <div className="bravo-sub">{fmtRate(cell.currentProgress ?? 0)}</div>
    </>
  )
}
