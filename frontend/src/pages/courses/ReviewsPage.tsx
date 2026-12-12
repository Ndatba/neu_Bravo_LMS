import { Alert, Button, Card, Table, Tabs } from 'antd'
import { Link, useSearchParams } from 'react-router-dom'
import { usePendingReviews } from '../../api/courses'
import { useManagedDocuments, type DocumentFilter } from '../../api/documents'
import type { DocumentListItem, PendingReview } from '../../api/types'
import PageHeader from '../../components/PageHeader'
import { deliveryMode } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'
import { fmtDateTime } from '../../lib/time'

/** QL-03 Kiểm duyệt nội dung: hàng đợi phiên bản khóa học (AD01) và tài liệu. Duyệt, trả về thực hiện ở trang chi tiết. */
export default function ReviewsPage() {
  const [params, setParams] = useSearchParams()
  const courses = usePendingReviews()
  const { filter, setPage } = useListFilter<DocumentFilter>({ page: 1, pageSize: 20 })
  const docs = useManagedDocuments({ ...filter, pendingReview: true })
  const error = courses.error ?? docs.error
  const count = (n?: number) => (n === undefined ? '' : ` (${n})`)
  return (
    <>
      <PageHeader title="Kiểm duyệt nội dung" sub="Mở từng mục để xem nội dung, rồi duyệt hoặc trả về kèm lý do." />
      <Card>
        {error && <Alert type="error" showIcon style={{ marginBottom: 16 }} message={error.message} action={<Button size="small" onClick={() => { void courses.refetch(); void docs.refetch() }}>Thử lại</Button>} />}
        <Tabs activeKey={params.get('tab') ?? 'courses'} onChange={(k) => setParams({ tab: k }, { replace: true })} items={[
          {
            key: 'courses', label: `Phiên bản khóa học${count(courses.data?.length)}`,
            children: (
              <Table<PendingReview> rowKey="courseVersionId" size="middle" pagination={false} loading={courses.isLoading} dataSource={courses.data} scroll={{ x: 820 }}
                locale={{ emptyText: 'Không có phiên bản nào chờ duyệt.' }}
                columns={[
                  { title: 'Khóa học', render: (_, r) => <><Link to={`/courses/${r.courseId}/versions/${r.courseVersionId}`}>{r.courseCode} – {r.courseName}</Link>{r.changeNote && <div className="bravo-sub">{r.changeNote}</div>}</> },
                  { title: 'Phiên bản', dataIndex: 'versionNo', width: 100, align: 'right' },
                  { title: 'Hình thức', dataIndex: 'deliveryMode', width: 120, render: deliveryMode },
                  { title: 'Người gửi', dataIndex: 'submittedBy', width: 180, render: (v?: string) => v ?? '—' },
                  { title: 'Gửi lúc', dataIndex: 'submittedAt', width: 150, render: (v?: string) => fmtDateTime(v) || '—' },
                ]} />
            ),
          },
          {
            key: 'documents', label: `Phiên bản tài liệu${count(docs.data?.total)}`,
            children: (
              <Table<DocumentListItem> rowKey="documentId" size="middle" loading={docs.isFetching} dataSource={docs.data?.items} scroll={{ x: 720 }}
                locale={{ emptyText: 'Không có tài liệu nào chờ duyệt.' }}
                columns={[
                  { title: 'Tài liệu', render: (_, d) => <><Link to={`/documents/${d.documentId}`}>{d.title}</Link><div className="bravo-sub">{d.categoryName}</div></> },
                  { title: 'Bản chờ duyệt', dataIndex: 'openVersionNo', width: 130, align: 'right' },
                  { title: 'Bản hiện hành', dataIndex: 'currentVersionNo', width: 130, align: 'right', render: (v?: number) => v ?? '—' },
                  { title: 'Người đăng', dataIndex: 'ownerName', width: 200 },
                ]}
                pagination={pager(filter, docs.data?.total, 'tài liệu', setPage)} />
            ),
          },
        ]} />
      </Card>
    </>
  )
}
