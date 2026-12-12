import { useMemo } from 'react'
import type { TablePaginationConfig } from 'antd'
import { useLocation, useSearchParams } from 'react-router-dom'

/** Tham số lọc gần nhất của từng danh sách, để breadcrumb đưa về đúng chỗ đang xem (NFR-U07). */
export const lastSearch = new Map<string, string>()

interface Paged { page?: number; pageSize?: number }

const parse = (key: string, raw: string): unknown =>
  key === 'q' || key === 'keyword' ? raw : raw === 'true' ? true : raw === 'false' ? false : /^\d+$/.test(raw) ? Number(raw) : raw

/**
 * Bộ lọc của danh sách lưu trên URL: tải lại trang, quay lại bằng trình duyệt hay breadcrumb đều giữ nguyên bộ lọc và trang.
 * Chỉ lưu giá trị khác mặc định. Ô tìm kiếm người (tên, email) không đưa lên URL — dùng `useState` riêng cho ô đó.
 */
export function useListFilter<T extends Paged>(defaults: T) {
  const [params, setParams] = useSearchParams()
  const { pathname } = useLocation()
  // Giá trị mặc định là hằng của từng trang
  const filter = useMemo(() => {
    const f = { ...defaults } as Record<string, unknown>
    params.forEach((v, k) => { if (k !== 'tab') f[k] = v === '' ? undefined : parse(k, v) })
    return f as T
  }, [params]) // eslint-disable-line react-hooks/exhaustive-deps

  const write = (next: T) => {
    const out = new URLSearchParams()
    const tab = params.get('tab')
    if (tab) out.set('tab', tab)
    for (const k of new Set([...Object.keys(defaults), ...Object.keys(next)])) {
      const v = next[k as keyof T]
      if (v !== defaults[k as keyof T]) out.set(k, v == null ? '' : String(v))
    }
    const s = out.toString()
    lastSearch.set(pathname, s && `?${s}`)
    setParams(out, { replace: true })
  }

  return {
    filter,
    /** Đổi điều kiện lọc và về trang 1. */
    patch: (p: Partial<T>) => write({ ...filter, ...p, page: 1 }),
    clear: () => write({ ...defaults, pageSize: filter.pageSize }),
    active: Object.keys(filter).some((k) => k !== 'page' && k !== 'pageSize' && filter[k as keyof T] !== defaults[k as keyof T]),
    setPage: (page: number, pageSize: number) => write({ ...filter, page, pageSize }),
  }
}

/** Phân trang chuẩn (design.md 8.12): khoảng đang xem trên tổng số kèm đơn vị, chọn 20/50/100 dòng. */
export const pager = (f: Paged, total: number | undefined, unit: string, onChange: (page: number, pageSize: number) => void): TablePaginationConfig => ({
  current: f.page, pageSize: f.pageSize, total, onChange,
  showSizeChanger: true, pageSizeOptions: [20, 50, 100],
  showTotal: (t, [a, b]) => (t === 0 ? `0 ${unit}` : `Hiển thị ${a}–${b} trên ${t.toLocaleString('vi-VN')} ${unit}`),
})
