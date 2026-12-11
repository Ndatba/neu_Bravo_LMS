import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Button, Card, Empty, Input, Space, Table, Tag, Tooltip, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { DownloadOutlined, EyeOutlined, SettingOutlined } from '@ant-design/icons'
import { documentFileUrl, useLibrary, type DocumentFilter } from '../../api/documents'
import { useMe } from '../../api/auth'
import type { DocumentListItem } from '../../api/types'
import { hasAnyRole } from '../../auth/roles'
import { fmtDateTime } from '../../lib/time'
import { fmtSize } from '../../lib/labels'
import { CategorySelect } from '../courses/CategoriesPage'
import { FileIcon } from './shared'

/**
 * FR02-14, FR02-15: kho tài liệu dùng chung. Chỉ hiện tài liệu đã công bố mà người dùng được xem
 * (máy chủ lọc theo phạm vi — kể cả tìm kiếm). Tìm không phân biệt dấu trong tiêu đề, từ khóa, mô tả.
 */
export default function LibraryPage() {
  const [filter, setFilter] = useState<DocumentFilter>({ page: 1, pageSize: 20 })
  const { data, isFetching } = useLibrary(filter)
  const { data: me } = useMe()
  const navigate = useNavigate()
  const patch = (p: Partial<DocumentFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))
  const managePath = hasAnyRole(me?.roles, ['TM']) ? '/manage/documents' : hasAnyRole(me?.roles, ['INS']) ? '/teach/documents' : null

  const columns: ColumnsType<DocumentListItem> = [
    {
      title: 'Tài liệu',
      render: (_, d) => (
        <Space align="start">
          <FileIcon mime={d.mimeType} name={d.fileName} />
          <div>
            <Typography.Link strong onClick={() => navigate(`/documents/${d.documentId}`)}>{d.title}</Typography.Link>
            {d.description && (
              <Typography.Paragraph type="secondary" ellipsis={{ rows: 2 }} style={{ margin: 0, fontSize: 13 }}>
                {d.description}
              </Typography.Paragraph>
            )}
            {d.keywords && (
              <div style={{ marginTop: 4 }}>
                {d.keywords.split(',').map((k) => <Tag key={k} style={{ fontSize: 12 }}>{k.trim()}</Tag>)}
              </div>
            )}
          </div>
        </Space>
      ),
    },
    { title: 'Danh mục', dataIndex: 'categoryName', width: 180, responsive: ['md'] },
    {
      title: 'Phiên bản', width: 130, responsive: ['lg'],
      render: (_, d) => <>Bản {d.currentVersionNo}<div><Typography.Text type="secondary" style={{ fontSize: 12 }}>{fmtSize(d.fileSizeBytes)}</Typography.Text></div></>,
    },
    { title: 'Cập nhật', width: 150, responsive: ['lg'], render: (_, d) => fmtDateTime(d.currentUploadedAt) },
    {
      title: '', width: 96, align: 'right',
      render: (_, d) => (
        <Space size={0}>
          <Tooltip title="Xem chi tiết">
            <Button type="text" icon={<EyeOutlined />} aria-label={`Xem ${d.title}`} onClick={() => navigate(`/documents/${d.documentId}`)} />
          </Tooltip>
          <Tooltip title="Tải về">
            <Button type="text" icon={<DownloadOutlined />} aria-label={`Tải ${d.title}`}
              href={documentFileUrl(d.documentId, { download: true })} />
          </Tooltip>
        </Space>
      ),
    },
  ]

  return (
    <Card title="Kho tài liệu" extra={managePath && <Link to={managePath}><SettingOutlined /> Quản lý tài liệu</Link>}>
      <Space wrap style={{ marginBottom: 16 }}>
        <Input.Search allowClear placeholder="Tìm theo tiêu đề, từ khóa, mô tả" style={{ width: 340 }}
          onSearch={(q) => patch({ q: q.trim() || undefined })} enterButton aria-label="Tìm tài liệu" />
        <CategorySelect type="DOCUMENT" placeholder="Tất cả danh mục" style={{ width: 260 }}
          value={filter.categoryId} onChange={(v) => patch({ categoryId: v ?? undefined })} />
      </Space>
      <Table
        rowKey="documentId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items}
        locale={{ emptyText: <Empty description={filter.q || filter.categoryId ? 'Không tìm thấy tài liệu phù hợp' : 'Chưa có tài liệu nào bạn được xem'} /> }}
        pagination={{
          current: filter.page, pageSize: filter.pageSize, total: data?.total, showSizeChanger: true,
          showTotal: (t) => `${t} tài liệu`,
          onChange: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
        }}
      />
    </Card>
  )
}
