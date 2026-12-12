import { Link } from 'react-router-dom'
import { Button, Card, Space, Tooltip } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { DownloadOutlined } from '@ant-design/icons'
import { documentFileUrl, useLibrary, type DocumentFilter } from '../../api/documents'
import { useActiveRole } from '../../auth/activeRole'
import RouteTabs from '../../components/RouteTabs'
import { documentTabs } from '../../lib/sections'
import type { DocumentListItem } from '../../api/types'
import { fmtDateTime } from '../../lib/time'
import { fmtSize } from '../../lib/labels'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { pager, useListFilter } from '../../lib/listFilter'
import { CategorySelect } from '../courses/CategoriesPage'
import { FileIcon } from './shared'

/**
 * FR02-14, FR02-15: kho tài liệu dùng chung. Chỉ hiện tài liệu đã công bố mà người dùng được xem
 * (máy chủ lọc theo phạm vi — kể cả tìm kiếm). Tìm không phân biệt dấu trong tiêu đề, từ khóa, mô tả.
 */
export default function LibraryPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<DocumentFilter>({ page: 1, pageSize: 20 })
  const { data, isFetching } = useLibrary(filter)
  const tabs = documentTabs(useActiveRole())

  const columns: ColumnsType<DocumentListItem> = [
    {
      title: 'Tài liệu',
      render: (_, d) => (
        <Space align="start">
          <FileIcon mime={d.mimeType} name={d.fileName} />
          <div>
            <Link to={`/documents/${d.documentId}`}>{d.title}</Link>
            {d.description && <div className="bravo-sub bravo-clamp-2" style={{ fontSize: 13, maxWidth: '72ch' }}>{d.description}</div>}
            {d.keywords && <div className="bravo-sub">Từ khóa: {d.keywords.split(',').map((k) => k.trim()).join(', ')}</div>}
          </div>
        </Space>
      ),
    },
    { title: 'Danh mục', dataIndex: 'categoryName', width: 180, responsive: ['md'] },
    {
      title: 'Phiên bản', width: 130, responsive: ['lg'],
      render: (_, d) => <>Bản {d.currentVersionNo}<div className="bravo-sub">{fmtSize(d.fileSizeBytes)}</div></>,
    },
    { title: 'Cập nhật', width: 150, responsive: ['lg'], render: (_, d) => fmtDateTime(d.currentUploadedAt) },
    {
      title: 'Thao tác', width: 96, align: 'right',
      render: (_, d) => (
        <Tooltip title="Tải về">
          <Button type="text" size="small" icon={<DownloadOutlined />} aria-label={`Tải ${d.title}`}
            href={documentFileUrl(d.documentId, { download: true })} />
        </Tooltip>
      ),
    },
  ]

  return (
    <>
      <PageHeader title="Kho tài liệu" sub={tabs && 'Tra cứu: chỉ hiện tài liệu đã công bố mà bạn được xem, như nhân viên nhìn thấy. Bản nháp và bản chờ duyệt nằm ở tab quản lý.'} />
      {tabs && <RouteTabs label="Kho tài liệu" tabs={tabs} />}
      <Card>
      <FilterBar active={active} onClear={clear}>
        <SearchBox label="Tìm tài liệu" placeholder="Tiêu đề, từ khóa, mô tả" width={280} value={filter.q} onSearch={(q) => patch({ q })} />
        <CategorySelect type="DOCUMENT" placeholder="Tất cả danh mục" style={{ width: 260 }}
          value={filter.categoryId} onChange={(v) => patch({ categoryId: v ?? undefined })} />
      </FilterBar>
      <DataTable
        rowKey="documentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        locale={{ emptyText: active ? 'Không có tài liệu phù hợp bộ lọc.' : 'Chưa có tài liệu nào bạn được xem.' }}
        pagination={pager(filter, data?.total, 'tài liệu', setPage)}
      />
      </Card>
    </>
  )
}
