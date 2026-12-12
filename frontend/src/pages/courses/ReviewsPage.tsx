import { useState, type ReactNode } from 'react'
import { Alert, Button, Card, Select, Tabs } from 'antd'
import DataTable from '../../components/DataTable'
import EmptyState from '../../components/EmptyState'
import { Link, useSearchParams } from 'react-router-dom'
import { usePendingReviews } from '../../api/courses'
import { useManagedDocuments, type DocumentFilter } from '../../api/documents'
import type { DocumentListItem, PendingReview } from '../../api/types'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { deliveryMode } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import dayjs, { fmtDateTime } from '../../lib/time'
import { CategorySelect } from './CategoriesPage'
import { FileIcon, fileType } from '../documents/shared'

/** QL-03 Kiểm duyệt nội dung: hàng đợi phiên bản khóa đào tạo (AD01) và tài liệu, bản chờ lâu nhất đứng trước. Duyệt, trả về ở trang chi tiết. */
export default function ReviewsPage() {
  const [params, setParams] = useSearchParams()
  const courses = usePendingReviews()
  const { filter, patch, clear, active, setPage } = useListFilter<DocumentFilter>({ page: 1, pageSize: 20 })
  const docs = useManagedDocuments({ ...filter, pendingReview: true })
  const docTotal = useManagedDocuments({ page: 1, pageSize: 1, pendingReview: true }).data?.total
  const error = courses.error ?? docs.error
  const count = (n?: number) => (n === undefined ? '' : ` (${n})`)
  return (
    <>
      <PageHeader title="Kiểm duyệt nội dung" sub="Mở từng mục để xem nội dung, rồi duyệt hoặc trả về kèm lý do. Mục chờ lâu nhất đứng trước." />
      <Card>
        {error && <Alert type="error" showIcon style={{ marginBottom: 16 }} message={error.message} action={<Button size="small" onClick={() => { void courses.refetch(); void docs.refetch() }}>Thử lại</Button>} />}
        <Tabs activeKey={params.get('tab') ?? 'courses'} onChange={(k) => setParams({ tab: k }, { replace: true })} items={[
          {
            key: 'courses', label: `Phiên bản khóa đào tạo${count(courses.data?.length)}`,
            children: courses.data?.length === 0 ? <Nothing>Không có phiên bản khóa đào tạo chờ duyệt.</Nothing> : <CourseQueue rows={courses.data} loading={courses.isLoading} />,
          },
          {
            key: 'documents', label: `Phiên bản tài liệu${count(docTotal)}`,
            children: docTotal === 0 ? <Nothing>Không có phiên bản tài liệu chờ duyệt.</Nothing> : <>
              <FilterBar active={active} onClear={clear}>
                <SearchBox label="Tìm tài liệu" placeholder="Tiêu đề, từ khóa, mô tả" value={filter.q} onSearch={(q) => patch({ q })} />
                <CategorySelect type="DOCUMENT" placeholder="Danh mục" style={{ width: 220 }} value={filter.categoryId} onChange={(v) => patch({ categoryId: v })} />
              </FilterBar>
              <DataTable<DocumentListItem> rowKey="documentId" size="middle" loading={docs.isFetching} dataSource={docs.data?.items} scroll={{ x: 900 }}
                locale={emptyTable(active, clear, 'Không có phiên bản tài liệu chờ duyệt.')}
                columns={[
                  { title: 'Tài liệu', render: (_, d) => <><Link to={`/documents/${d.documentId}`}>{d.title}</Link><div className="bravo-sub">{d.categoryName}</div></> },
                  { title: 'Bản gửi', width: 130, render: (_, d) => <>v{d.openVersionNo}<div className="bravo-sub">{d.currentVersionNo ? `Hiện hành v${d.currentVersionNo}` : 'Chưa công bố'}</div></> },
                  { title: 'Loại tệp', width: 110, render: (_, d) => <><FileIcon name={d.openFileName} /> {fileType(d.openFileName)}</> },
                  { title: 'Người gửi duyệt', width: 180, render: (_, d) => d.submittedByName ?? '—' },
                  { title: 'Gửi lúc', width: 160, render: (_, d) => <Waiting at={d.submittedAt} /> },
                  { title: 'Thao tác', width: 110, align: 'right', render: (_, d) => <Link to={`/documents/${d.documentId}`} aria-label={`Xem duyệt ${d.title}`}>Xem duyệt</Link> },
                ]}
                pagination={pager(filter, docs.data?.total, 'tài liệu', setPage)} />
            </>,
          },
        ]} />
      </Card>
    </>
  )
}

const Nothing = ({ children }: { children: ReactNode }) => <EmptyState kind="done" description={children} />

/** Thời điểm gửi kèm số ngày đã chờ. */
function Waiting({ at }: { at?: string | null }) {
  if (!at) return <>—</>
  const days = dayjs.utc().diff(dayjs.utc(at), 'day')
  return <>{fmtDateTime(at)}{days > 0 && <div className="bravo-sub">Đã chờ {days} ngày</div>}</>
}

/** Bản khóa đào tạo chờ duyệt: máy chủ trả trọn danh sách nên lọc ngay trên trang. */
function CourseQueue({ rows = [], loading }: { rows?: PendingReview[]; loading: boolean }) {
  const [q, setQ] = useState<string>()
  const [by, setBy] = useState<string>()
  const text = q?.toLocaleLowerCase('vi')
  const shown = rows
    .filter((r) => (!text || `${r.courseCode} ${r.courseName}`.toLocaleLowerCase('vi').includes(text)) && (!by || r.submittedBy === by))
    .sort((a, b) => (a.submittedAt ?? '').localeCompare(b.submittedAt ?? ''))
  const clear = () => { setQ(undefined); setBy(undefined) }
  const senders = [...new Set(rows.flatMap((r) => (r.submittedBy ? [r.submittedBy] : [])))]
  return (
    <>
      <FilterBar active={!!(q || by)} onClear={clear}>
        <SearchBox label="Tìm khóa đào tạo" placeholder="Mã hoặc tên khóa" value={q} onSearch={setQ} />
        <Select allowClear placeholder="Người gửi" aria-label="Người gửi" style={{ width: 200 }} value={by} onChange={setBy} options={senders.map((s) => ({ value: s, label: s }))} />
      </FilterBar>
      <DataTable<PendingReview> rowKey="courseVersionId" size="middle" pagination={false} loading={loading} dataSource={shown} scroll={{ x: 880 }}
        locale={emptyTable(!!(q || by), clear, 'Không có phiên bản khóa đào tạo chờ duyệt.')}
        columns={[
          { title: 'Khóa đào tạo', render: (_, r) => <><Link to={`/courses/${r.courseId}/versions/${r.courseVersionId}`}>{r.courseCode} – {r.courseName}</Link>{r.changeNote && <div className="bravo-sub">{r.changeNote}</div>}</> },
          { title: 'Phiên bản', width: 100, render: (_, r) => `v${r.versionNo}` },
          { title: 'Hình thức', dataIndex: 'deliveryMode', width: 150, render: deliveryMode },
          { title: 'Người gửi', dataIndex: 'submittedBy', width: 180, render: (v?: string) => v ?? '—' },
          { title: 'Gửi lúc', width: 160, render: (_, r) => <Waiting at={r.submittedAt} /> },
          { title: 'Thao tác', width: 110, align: 'right', render: (_, r) => <Link to={`/courses/${r.courseId}/versions/${r.courseVersionId}`} aria-label={`Xem duyệt ${r.courseCode}`}>Xem duyệt</Link> },
        ]} />
    </>
  )
}
