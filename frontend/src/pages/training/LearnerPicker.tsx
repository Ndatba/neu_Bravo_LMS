import { useState } from 'react'
import { Alert, Button, Select, Switch, Table } from 'antd'
import { CloseOutlined } from '@ant-design/icons'
import type { ColumnsType } from 'antd/es/table'
import { useDepartments, usePositions } from '../../api/admin'
import { useLearners, type LearnerFilter } from '../../api/training'
import type { LearnerOption } from '../../api/types'
import EmptyState from '../../components/EmptyState'
import FilterBar, { countSet, SearchBox } from '../../components/FilterBar'
import StatusTag from '../../components/StatusTag'
import { fmtNumber } from '../../lib/format'
import { CONTENT_STATE } from '../../lib/labels'
import { fmtDate } from '../../lib/time'

type Content = Pick<LearnerFilter, 'courseId' | 'classId' | 'learningPathId'>

/**
 * Chọn học viên khi giao học: bảng nhân viên lọc đồng thời theo phòng ban, chức danh và ngày vào làm, tích từng người hoặc cả nhóm đang lọc;
 * danh sách đã chọn ở bên phải giữ nguyên khi đổi bộ lọc nên gộp được nhiều nhóm. Dùng làm ô của Form (value/onChange).
 */
export default function LearnerPicker({ value = [], onChange, content }: {
  value?: LearnerOption[]
  onChange?: (v: LearnerOption[]) => void
  content: Content
}) {
  const [f, setF] = useState<LearnerFilter>({})
  const [page, setPage] = useState({ current: 1, pageSize: 10 })
  const { data: departments } = useDepartments()
  const { data: positions } = usePositions()
  const { data, isFetching, error } = useLearners({ ...f, withoutContent: f.withoutContent || undefined, ...content })
  const patch = (v: LearnerFilter) => { setF((x) => ({ ...x, ...v })); setPage((p) => ({ ...p, current: 1 })) }

  const active = countSet(f.q, f.departmentIds?.length, f.positionIds?.length, f.hiredWithinDays, f.withoutContent) > 0
  const items = data?.items ?? []
  const chosen = new Set(value.map((u) => u.userId))
  const rest = items.filter((u) => !chosen.has(u.userId))
  const remove = (id: number) => onChange?.(value.filter((u) => u.userId !== id))

  const columns: ColumnsType<LearnerOption> = [
    { title: 'Nhân viên', render: (_, u) => <>{u.fullName}<div className="bravo-sub">{u.employeeCode} · {u.username}</div></> },
    { title: 'Phòng ban', dataIndex: 'departmentName', width: 150 },
    { title: 'Chức danh', dataIndex: 'positionName', width: 130, render: (v) => v ?? '—' },
    { title: 'Ngày vào làm', dataIndex: 'hireDate', width: 115, render: (v) => (v ? fmtDate(v) : '—') },
    {
      title: 'Nội dung này', width: 120,
      render: (_, u) => (u.contentState ? <StatusTag tone={CONTENT_STATE[u.contentState][1]}>{CONTENT_STATE[u.contentState][0]}</StatusTag> : <span className="bravo-sub">Chưa có</span>),
    },
  ]

  return (
    <div className="bravo-picker">
      <div>
        <FilterBar active={active} onClear={() => { setF({}); setPage((p) => ({ ...p, current: 1 })) }}>
          <SearchBox label="Tìm nhân viên" placeholder="Tên, mã nhân viên" width={210} value={f.q} onSearch={(q) => patch({ q })} />
          <Select mode="multiple" allowClear maxTagCount="responsive" optionFilterProp="label" aria-label="Lọc phòng ban" placeholder="Phòng ban" style={{ width: 190 }}
            value={f.departmentIds} onChange={(departmentIds) => patch({ departmentIds })}
            options={departments?.filter((d) => d.isActive).map((d) => ({ value: d.departmentId, label: d.name }))} />
          <Select mode="multiple" allowClear maxTagCount="responsive" optionFilterProp="label" aria-label="Lọc chức danh" placeholder="Chức danh" style={{ width: 190 }}
            value={f.positionIds} onChange={(positionIds) => patch({ positionIds })}
            options={positions?.filter((p) => p.isActive).map((p) => ({ value: p.positionId, label: p.name }))} />
          <Select allowClear aria-label="Lọc nhân viên mới" placeholder="Nhân viên mới" style={{ width: 190 }}
            value={f.hiredWithinDays} onChange={(hiredWithinDays) => patch({ hiredWithinDays })}
            options={[30, 60, 90].map((d) => ({ value: d, label: `Vào làm trong ${d} ngày` }))} />
          <label className="bravo-picker-switch">
            <Switch size="small" checked={!!f.withoutContent} onChange={(withoutContent) => patch({ withoutContent })} /> Chưa có nội dung này
          </label>
        </FilterBar>
        {error && <Alert type="error" showIcon message={error.message} style={{ marginBottom: 12 }} />}
        <div className="bravo-list-line" style={{ marginBottom: 8 }}>
          <span className="bravo-sub">
            {data ? `${fmtNumber(data.total)} nhân viên${active ? ' khớp bộ lọc' : ''}` : 'Đang tải…'}
            {data && data.total > items.length && `, hiện ${fmtNumber(items.length)} người đầu; hãy lọc hẹp hơn`}
          </span>
          <Button size="small" disabled={isFetching || rest.length === 0} onClick={() => onChange?.([...value, ...rest])}>
            {rest.length === 0 && items.length > 0 ? 'Đã chọn hết' : `Chọn cả ${fmtNumber(rest.length)} người`}
          </Button>
        </div>
        <Table rowKey="userId" size="small" loading={isFetching} columns={columns} dataSource={items} scroll={{ x: 720 }}
          locale={{ emptyText: <EmptyState kind="search" description="Không có nhân viên nào khớp bộ lọc." /> }}
          pagination={{ ...page, showSizeChanger: true, pageSizeOptions: [10, 20, 50], hideOnSinglePage: items.length <= 10, onChange: (current, pageSize) => setPage({ current, pageSize }) }}
          rowSelection={{
            selectedRowKeys: [...chosen],
            onSelect: (u, on) => (on ? onChange?.([...value, u]) : remove(u.userId)),
            onSelectAll: (on, _, changed) => {
              const ids = new Set(changed.map((u) => u.userId))
              onChange?.(on ? [...value, ...changed.filter((u) => !chosen.has(u.userId))] : value.filter((u) => !ids.has(u.userId)))
            },
            getCheckboxProps: (u) => ({ 'aria-label': `Chọn ${u.fullName} (${u.username})` }) as object,
          }} />
      </div>
      <section className="bravo-picker-chosen" aria-label="Học viên đã chọn">
        <div className="bravo-list-line">
          <strong aria-live="polite">Đã chọn {fmtNumber(value.length)} người</strong>
          {value.length > 0 && <Button size="small" type="text" onClick={() => onChange?.([])}>Bỏ chọn hết</Button>}
        </div>
        {value.length === 0 ? <p className="bravo-sub">Tích vào từng người, hoặc lọc rồi bấm “Chọn cả … người”. Đổi bộ lọc không làm mất người đã chọn.</p> : (
          <ul>
            {value.map((u) => (
              <li key={u.userId}>
                <span>{u.fullName}<span className="bravo-sub"> · {u.departmentName}</span></span>
                <Button size="small" type="text" icon={<CloseOutlined />} aria-label={`Bỏ ${u.fullName}`} onClick={() => remove(u.userId)} />
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}
