import { Card, DatePicker, Select } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { useAuditFacets, useAuditLogs, type AuditFilter } from '../../api/admin'
import type { AuditLogItem } from '../../api/types'
import FilterBar from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import { pager, useListFilter } from '../../lib/listFilter'
import dayjs, { fmtDateTime } from '../../lib/time'
import { AUDIT_ACTIONS, ENTITY_TYPES } from '../../lib/labels'

/** FR01-10: tra cứu nhật ký hoạt động (chỉ đọc). */
export default function AuditPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<AuditFilter>({ page: 1, pageSize: 20 })
  const { data, isFetching } = useAuditLogs(filter)
  const { data: facets } = useAuditFacets()

  const columns: ColumnsType<AuditLogItem> = [
    { title: 'Thời gian', dataIndex: 'createdAt', width: 150, render: fmtDateTime },
    {
      title: 'Người thực hiện',
      render: (_, a) => (a.userId ? <>{a.fullName}<div className="bravo-sub">{a.username}</div></> : 'Hệ thống'),
    },
    { title: 'Thao tác', dataIndex: 'action', render: (v: string) => AUDIT_ACTIONS[v] ?? v },
    {
      title: 'Đối tượng',
      render: (_, a) => `${ENTITY_TYPES[a.entityType] ?? a.entityType}${a.entityId ? ` #${a.entityId}` : ''}`,
    },
    { title: 'Ghi chú', dataIndex: 'note', ellipsis: true, render: (v) => v || '—' },
    { title: 'IP', dataIndex: 'ipAddress', width: 130, responsive: ['xl'], render: (v) => v || '—' },
  ]

  return (
    <>
      <PageHeader title="Nhật ký hoạt động" />
      <Card>
      <FilterBar active={active} onClear={clear}>
        <DatePicker.RangePicker
          format="DD/MM/YYYY"
          placeholder={['Từ ngày', 'Đến ngày']}
          value={filter.from && filter.to ? [dayjs(filter.from), dayjs(filter.to)] : null}
          onChange={(r) => patch({ from: r?.[0]?.format('YYYY-MM-DD'), to: r?.[1]?.format('YYYY-MM-DD') })}
        />
        <Select
          placeholder="Thao tác"
          aria-label="Thao tác"
          value={filter.action}
          allowClear
          showSearch
          optionFilterProp="label"
          style={{ width: 230 }}
          options={facets?.actions.map((a) => ({ value: a, label: AUDIT_ACTIONS[a] ?? a }))}
          onChange={(v) => patch({ action: v })}
        />
        <Select
          placeholder="Loại đối tượng"
          aria-label="Loại đối tượng"
          value={filter.entityType}
          allowClear
          style={{ width: 170 }}
          options={facets?.entityTypes.map((e) => ({ value: e, label: ENTITY_TYPES[e] ?? e }))}
          onChange={(v) => patch({ entityType: v })}
        />
      </FilterBar>
      <DataTable
        rowKey="auditLogId"
        size="middle"
        loading={isFetching}
        columns={columns}
        dataSource={data?.items}
        scroll={{ x: 900 }}
        locale={{ emptyText: 'Không có sự kiện phù hợp bộ lọc.' }}
        expandable={{
          rowExpandable: (a) => !!a.dataJson,
          expandedRowRender: (a) => (
            <pre style={{ margin: 0, whiteSpace: 'pre-wrap', fontSize: 12 }}>
              {JSON.stringify(JSON.parse(a.dataJson!), null, 2)}
            </pre>
          ),
        }}
        pagination={pager(filter, data?.total, 'sự kiện', setPage)}
      />
      </Card>
    </>
  )
}
