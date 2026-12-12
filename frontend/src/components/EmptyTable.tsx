import type { ReactNode } from 'react'
import { Button } from 'antd'
import EmptyState from './EmptyState'

/** Trạng thái rỗng của bảng: phân biệt "chưa có dữ liệu" với "không khớp bộ lọc" (kèm nút xóa bộ lọc). */
export const emptyTable = (filtered: boolean, onClear: () => void, none: ReactNode, noMatch = 'Không có kết quả phù hợp bộ lọc.') => ({
  emptyText: (
    <EmptyState kind={filtered ? 'search' : 'list'} description={filtered ? noMatch : none}>
      {filtered && <Button size="small" onClick={onClear}>Xóa bộ lọc</Button>}
    </EmptyState>
  ),
})
