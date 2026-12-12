import type { ReactNode } from 'react'
import { Button, Empty } from 'antd'

/** Trạng thái rỗng của bảng: phân biệt "chưa có dữ liệu" với "không khớp bộ lọc" (kèm nút xóa bộ lọc). */
export const emptyTable = (filtered: boolean, onClear: () => void, none: ReactNode, noMatch = 'Không có kết quả phù hợp bộ lọc.') => ({
  emptyText: (
    <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={filtered ? noMatch : none}>
      {filtered && <Button size="small" onClick={onClear}>Xóa bộ lọc</Button>}
    </Empty>
  ),
})
