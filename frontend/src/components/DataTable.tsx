import { useState, type Key, type ReactNode } from 'react'
import { Grid, Pagination, Spin, Table } from 'antd'
import type { ColumnsType, ColumnType, TableProps } from 'antd/es/table'

/** Cột lá kèm tên đầy đủ: cột trong nhóm đọc là "Nhóm: tên cột". */
function leaves<T>(columns: ColumnsType<T>, group?: ReactNode): { label: ReactNode; col: ColumnType<T> }[] {
  return columns.flatMap((c) => {
    const title = typeof c.title === 'function' ? null : c.title
    const label = group && title ? <>{group}: {title}</> : title
    return 'children' in c ? leaves(c.children, title) : [{ label, col: c as ColumnType<T> }]
  })
}

const cell = <T,>(col: ColumnType<T>, row: T, i: number) => {
  const value = typeof col.dataIndex === 'string' ? (row as Record<string, unknown>)[col.dataIndex] : undefined
  return (col.render ? col.render(value, row, i) : value) as ReactNode
}

/**
 * Bảng của Ant Design; dưới 768px mỗi dòng thành một thẻ: cột đầu làm tiêu đề (kèm mã hoặc số thứ tự nếu có), các cột sau là cặp tên – giá trị, "Thao tác" nằm cuối.
 * Bảng có ô chọn dòng, dòng mở rộng, dòng tổng hoặc sắp xếp, lọc qua `onChange` thì giữ nguyên dạng bảng cuộn ngang.
 */
export default function DataTable<T extends object>(props: TableProps<T>) {
  const { md } = Grid.useBreakpoint()
  const [local, setLocal] = useState(1)
  const { columns = [], dataSource = [], rowKey, pagination, loading, locale, rowSelection, expandable, summary, onChange } = props
  if (md !== false || rowSelection || expandable || summary || onChange) return <Table<T> {...props} />

  const cols = leaves(columns).filter(({ col }) => !col.hidden)
  const page = pagination || undefined
  const size = page?.pageSize ?? 10
  const current = page?.current ?? local
  // Không có tổng số nghĩa là máy chủ trả trọn danh sách, trình duyệt tự cắt trang
  const total = page?.total ?? dataSource.length
  const rows = pagination !== false && page?.total === undefined ? dataSource.slice((current - 1) * size, current * size) : dataSource
  // Cột mã hoặc số thứ tự đứng đầu thì ghép với cột tên thành tiêu đề thẻ
  const lead = typeof cols[0]?.label === 'string' && /^(Mã|Mã NV|STT|#)$/.test(cols[0].label) ? 2 : 1
  const heads = cols.slice(0, lead)
  const rest = cols.slice(lead)
  const isAction = (label: ReactNode) => label === 'Thao tác' || label == null || label === ''
  const keyOf = (r: T, i: number) => (typeof rowKey === 'function' ? rowKey(r, i) : (r as Record<string, Key>)[rowKey as string]) ?? i
  const empty = typeof locale?.emptyText === 'function' ? locale.emptyText() : locale?.emptyText
  return (
    <Spin spinning={typeof loading === 'object' ? !!loading.spinning : !!loading}>
      {rows.length === 0 ? <div className="bravo-cards-empty">{empty ?? 'Chưa có dữ liệu.'}</div> : (
        <ul className="bravo-cards">
          {rows.map((r, i) => (
            <li key={keyOf(r, i)}>
              <div className="bravo-cards-head">{heads.map(({ col }, n) => <div key={n}>{cell(col, r, i)}</div>)}</div>
              <dl>
                {rest.filter(({ label }) => !isAction(label)).map(({ label, col }, n) => (
                  <div key={n}><dt>{label}</dt><dd>{cell(col, r, i) ?? '—'}</dd></div>
                ))}
              </dl>
              {rest.some(({ label }) => isAction(label)) && (
                <div className="bravo-cards-actions">{rest.filter(({ label }) => isAction(label)).map(({ col }, n) => <span key={n}>{cell(col, r, i)}</span>)}</div>
              )}
            </li>
          ))}
        </ul>
      )}
      {pagination !== false && total > size && (
        <Pagination simple align="center" current={current} pageSize={size} total={total} onChange={(p, s) => { setLocal(p); page?.onChange?.(p, s) }} />
      )}
    </Spin>
  )
}
