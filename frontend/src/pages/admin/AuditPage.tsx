import { useState } from 'react'
import { Card, DatePicker, Select, Space, Table, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { useAuditFacets, useAuditLogs, type AuditFilter } from '../../api/admin'
import type { AuditLogItem } from '../../api/types'
import { fmtDateTime } from '../../lib/time'
import { AUDIT_ACTIONS, ENTITY_TYPES } from '../../lib/labels'

/** FR01-10: tra cứu nhật ký hoạt động (chỉ đọc). */
export default function AuditPage() {
  const [filter, setFilter] = useState<AuditFilter>({ page: 1, pageSize: 20 })
  const { data, isFetching } = useAuditLogs(filter)
  const { data: facets } = useAuditFacets()
  const patch = (p: Partial<AuditFilter>) => setFilter((f) => ({ ...f, ...p, page: 1 }))

  const columns: ColumnsType<AuditLogItem> = [
    { title: 'Thời gian', dataIndex: 'createdAt', width: 150, render: fmtDateTime },
    {
      title: 'Người thực hiện',
      render: (_, a) => (a.userId ? <>{a.fullName} <Typography.Text type="secondary">({a.username})</Typography.Text></> : 'Hệ thống'),
    },
    { title: 'Thao tác', dataIndex: 'action', render: (v: string) => AUDIT_ACTIONS[v] ?? v },
    {
      title: 'Đối tượng',
      render: (_, a) => `${ENTITY_TYPES[a.entityType] ?? a.entityType}${a.entityId ? ` #${a.entityId}` : ''}`,
    },
    { title: 'Ghi chú', dataIndex: 'note', ellipsis: true },
    { title: 'IP', dataIndex: 'ipAddress', width: 130, responsive: ['xl'] },
  ]

  return (
    <Card title="Nhật ký hoạt động">
      <Space wrap style={{ marginBottom: 16 }}>
        <DatePicker.RangePicker
          format="DD/MM/YYYY"
          placeholder={['Từ ngày', 'Đến ngày']}
          onChange={(r) => patch({ from: r?.[0]?.format('YYYY-MM-DD'), to: r?.[1]?.format('YYYY-MM-DD') })}
        />
        <Select
          placeholder="Thao tác"
          allowClear
          showSearch
          optionFilterProp="label"
          style={{ width: 230 }}
          options={facets?.actions.map((a) => ({ value: a, label: AUDIT_ACTIONS[a] ?? a }))}
          onChange={(v) => patch({ action: v })}
        />
        <Select
          placeholder="Loại đối tượng"
          allowClear
          style={{ width: 170 }}
          options={facets?.entityTypes.map((e) => ({ value: e, label: ENTITY_TYPES[e] ?? e }))}
          onChange={(v) => patch({ entityType: v })}
        />
      </Space>
      <Table
        rowKey="auditLogId"
        size="middle"
        loading={isFetching}
        columns={columns}
        dataSource={data?.items}
        scroll={{ x: 'max-content' }}
        expandable={{
          rowExpandable: (a) => !!a.dataJson,
          expandedRowRender: (a) => (
            <pre style={{ margin: 0, whiteSpace: 'pre-wrap', fontSize: 12 }}>
              {JSON.stringify(JSON.parse(a.dataJson!), null, 2)}
            </pre>
          ),
        }}
        pagination={{
          current: filter.page,
          pageSize: filter.pageSize,
          total: data?.total,
          showSizeChanger: true,
          showTotal: (t) => `${t} sự kiện`,
          onChange: (page, pageSize) => setFilter((f) => ({ ...f, page, pageSize })),
        }}
      />
    </Card>
  )
}
