import { useSyncExternalStore } from 'react'
import dayjs, { APP_TZ } from './time'

/**
 * Sổ việc trong ngày của danh sách "Công việc cần xử lý": việc đã thấy và việc người dùng tự đánh dấu hoàn thành.
 * Chỉ nằm ở trình duyệt, theo từng tài khoản, sang ngày mới thì làm lại từ đầu. Không thay cho thao tác nghiệp vụ:
 * việc chưa duyệt, chưa chốt vẫn còn trong hệ thống và hiện lại hôm sau.
 */
export interface WorkItem { key: string; title: string; to: string; sub?: string }
interface Book { day: string; seen: Record<string, WorkItem & { group: string }>; marks: Record<string, string> }

const storageKey = (userId: number) => `bravo.viec.${userId}`
const today = () => dayjs().tz(APP_TZ).format('YYYY-MM-DD')
const listeners = new Set<() => void>()
const cache = new Map<number, Book>()

function read(userId: number): Book {
  const day = today()
  let book = cache.get(userId)
  if (!book) {
    try { book = JSON.parse(localStorage.getItem(storageKey(userId)) ?? 'null') ?? undefined } catch { /* dữ liệu hỏng thì làm lại */ }
  }
  if (!book || book.day !== day || !book.seen || !book.marks) book = { day, seen: {}, marks: {} }
  cache.set(userId, book)
  return book
}

function write(userId: number, book: Book) {
  cache.set(userId, book)
  try { localStorage.setItem(storageKey(userId), JSON.stringify(book)) } catch { /* hết chỗ hoặc bị chặn: vẫn dùng được tới khi đóng trang */ }
  listeners.forEach((l) => l())
}

const subscribe = (l: () => void) => {
  listeners.add(l)
  return () => { listeners.delete(l) }
}

export const useWorkBook = (userId: number) => useSyncExternalStore(subscribe, () => read(userId))

/** Ghi lại việc đang chờ để lần sau biết việc nào đã được xử lý xong trong hệ thống. */
export function rememberWork(userId: number, group: string, items: WorkItem[]) {
  const book = read(userId)
  const fresh = items.filter((i) => book.seen[i.key]?.title !== i.title || book.seen[i.key]?.sub !== i.sub)
  if (fresh.length === 0) return
  write(userId, { ...book, seen: { ...book.seen, ...Object.fromEntries(fresh.map((i) => [i.key, { ...i, group }])) } })
}

/** Đánh dấu hoàn thành (kèm giờ) hoặc bỏ đánh dấu. */
export function markWork(userId: number, key: string, done: boolean) {
  const book = read(userId)
  const marks = { ...book.marks }
  if (done) marks[key] = dayjs().tz(APP_TZ).format('HH:mm')
  else delete marks[key]
  write(userId, { ...book, marks })
}
