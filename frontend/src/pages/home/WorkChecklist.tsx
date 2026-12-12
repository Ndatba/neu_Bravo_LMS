import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Button, Card, Skeleton } from 'antd'
import { CheckCircleFilled, CheckOutlined, RightOutlined } from '@ant-design/icons'
import { usePendingReviews } from '../../api/courses'
import { useManagedDocuments } from '../../api/documents'
import { useWorkQueue } from '../../api/reports'
import { useClasses, useEnrollments } from '../../api/training'
import type { WorkQueue } from '../../api/types'
import { BlockError } from '../../components/home'
import { fmtNumber, fmtRate } from '../../lib/format'
import { fmtDate } from '../../lib/time'
import { markWork, rememberWork, useWorkBook, type WorkItem } from '../../lib/workDone'

type GroupKey = keyof WorkQueue
interface Group { key: GroupKey; label: string; to: string; items?: WorkItem[]; /** Số việc máy chủ trả về cho danh sách này; lớn hơn `items` là chưa tải hết. */ total?: number; error?: Error | null; retry: () => unknown }

const PAGE = 50 // đủ cho mọi hàng đợi thường gặp; nhiều hơn thì mở danh sách đầy đủ
const SHOWN = 5

/** Từng việc trong năm hàng đợi. Hàng nào đang có việc mới tải danh sách. */
function useGroups(count: WorkQueue | undefined, has: (g: GroupKey) => boolean): Group[] {
  const on = (g: GroupKey) => !!count?.[g] || has(g)
  const versions = usePendingReviews(on('versionsPending'))
  const docs = useManagedDocuments({ page: 1, pageSize: PAGE, pendingReview: true }, on('documentsPending'))
  const drafts = useClasses({ page: 1, pageSize: PAGE, status: 'DRAFT' }, on('classesDraft'))
  const ended = useClasses({ page: 1, pageSize: PAGE, needsFinalize: true }, on('classesToFinalize'))
  const late = useEnrollments({ page: 1, pageSize: PAGE, overdue: true }, on('enrollmentsOverdue'))
  const line = (...parts: (string | false | null | undefined)[]) => parts.filter(Boolean).join(' · ')
  return [
    {
      key: 'versionsPending', label: 'Phiên bản khóa đào tạo chờ duyệt', to: '/manage/reviews', error: versions.error, retry: versions.refetch, total: versions.data?.length,
      items: versions.data?.map((v) => ({
        key: `v${v.courseVersionId}-${v.submittedAt}`, title: `${v.courseCode} – ${v.courseName}`, to: `/courses/${v.courseId}/versions/${v.courseVersionId}`,
        sub: line(`Bản ${v.versionNo}`, v.submittedBy, v.submittedAt && `gửi ${fmtDate(v.submittedAt)}`),
      })),
    },
    {
      key: 'documentsPending', label: 'Phiên bản tài liệu chờ duyệt', to: '/manage/reviews?tab=documents', error: docs.error, retry: docs.refetch, total: docs.data?.total,
      items: docs.data?.items.map((d) => ({
        key: `d${d.documentId}-${d.submittedAt}`, title: d.title, to: `/documents/${d.documentId}`,
        sub: line(`Bản ${d.openVersionNo}`, d.submittedByName, d.submittedAt && `gửi ${fmtDate(d.submittedAt)}`),
      })),
    },
    {
      key: 'classesDraft', label: 'Lớp nháp, chưa công bố lịch', to: '/manage/classes?status=DRAFT', error: drafts.error, retry: drafts.refetch, total: drafts.data?.total,
      items: drafts.data?.items.map((c) => ({ key: `n${c.classId}`, title: `${c.code} – ${c.name}`, to: `/classes/${c.classId}`, sub: `Dự kiến khai giảng ${fmtDate(c.startDate)}` })),
    },
    {
      key: 'classesToFinalize', label: 'Lớp đã hết lịch, cần chốt kết quả', to: '/manage/classes?needsFinalize=true', error: ended.error, retry: ended.refetch, total: ended.data?.total,
      items: ended.data?.items.map((c) => ({ key: `c${c.classId}`, title: `${c.code} – ${c.name}`, to: `/classes/${c.classId}`, sub: `Kết thúc ${fmtDate(c.endDate)} · ${c.enrolledCount} học viên` })),
    },
    {
      key: 'enrollmentsOverdue', label: 'Lượt ghi danh quá hạn chưa hoàn thành', to: '/manage/enrollments?overdue=true', error: late.error, retry: late.refetch, total: late.data?.total,
      items: late.data?.items.map((e) => ({
        key: `e${e.enrollmentId}-${e.dueDate}`, title: `${e.fullName} – ${e.courseCode}`, to: `/manage/profiles/${e.userId}`,
        sub: line(`Hạn ${fmtDate(e.dueDate)}`, `tiến độ ${fmtRate(e.progressPercent)}`, e.departmentName),
      })),
    },
  ]
}

/**
 * Công việc cần xử lý của QLĐT (QL-01): danh sách mở/gập theo hàng đợi. Bấm "Hoàn thành" thì dòng chuyển sang đã hoàn thành;
 * việc vừa xử lý xong trong hệ thống (đã duyệt, đã chốt…) cũng tự chuyển. Số bên phải luôn là số hệ thống đang đếm.
 */
export default function WorkChecklist({ userId }: { userId: number }) {
  const queue = useWorkQueue()
  const book = useWorkBook(userId)
  const seen = Object.values(book.seen)
  const groups = useGroups(queue.data, (g) => seen.some((s) => s.group === g))
  const [toggled, setToggled] = useState<Partial<Record<GroupKey, boolean>>>({})

  useEffect(() => {
    for (const g of groups) if (g.items) rememberWork(userId, g.key, g.items)
  })

  const rows = groups.map((g) => {
    const loaded = !!g.items && g.items.length >= (g.total ?? 0)
    const open = g.items?.filter((i) => !book.marks[i.key]) ?? []
    const marked = g.items?.filter((i) => book.marks[i.key]).map((i) => ({ ...i, at: book.marks[i.key], undo: true })) ?? []
    // Đã thấy trong ngày mà nay không còn trong hàng đợi: đã được xử lý
    const gone = loaded ? seen.filter((s) => s.group === g.key && !g.items!.some((i) => i.key === s.key)).map((i) => ({ ...i, at: undefined, undo: false })) : []
    return { ...g, open, done: [...marked, ...gone] }
  })
  // Chỉ mở sẵn hàng đầu tiên có việc để cả năm hàng đợi đều thấy được mà không phải cuộn
  const first = rows.find((g) => queue.data?.[g.key] || g.done.length > 0)?.key
  const expanded = (key: GroupKey) => toggled[key] ?? key === first
  const done = rows.reduce((n, g) => n + g.done.length, 0)
  const all = done + rows.reduce((n, g) => n + Math.max(g.open.length, (g.total ?? 0) - g.done.filter((d) => d.undo).length), 0)

  return (
    <Card size="small" title="Công việc cần xử lý" className="bravo-fill-card" extra={all > 0 && <span className="bravo-sub" aria-live="polite">Đã xong {fmtNumber(done)}/{fmtNumber(all)}</span>}>
      <div className="bravo-fill-scroll">
        {queue.error ? <BlockError error={queue.error} onRetry={() => queue.refetch()} />
          : !queue.data ? <Skeleton active title={false} paragraph={{ rows: 6 }} /> : (
            <ul className="bravo-work">
              {rows.map((g) => {
                const count = queue.data[g.key]
                const empty = !count && g.done.length === 0
                const finished = !empty && g.items !== undefined && g.open.length === 0
                return (
                  <li key={g.key} className={empty ? 'is-empty' : undefined}>
                    <div className="bravo-work-head">
                      <button type="button" aria-expanded={!empty && expanded(g.key)} disabled={empty} onClick={() => setToggled({ ...toggled, [g.key]: !expanded(g.key) })}>
                        {empty || finished ? <CheckCircleFilled className="bravo-work-ok" aria-hidden /> : <RightOutlined className="bravo-work-caret" aria-hidden />}
                        <span>{g.label}</span>
                      </button>
                      <strong className={count ? g.key === 'enrollmentsOverdue' ? 'is-late' : 'is-waiting' : undefined}>{fmtNumber(count)}</strong>
                      <Link to={g.to} aria-label={`Xem tất cả: ${g.label}`}>Xem tất cả</Link>
                    </div>
                    {!empty && expanded(g.key) && (
                      g.error ? <BlockError error={g.error} onRetry={() => g.retry()} />
                        : !g.items ? <Skeleton active title={false} paragraph={{ rows: 1 }} /> : (
                          <ul className="bravo-work-items">
                            {g.open.slice(0, SHOWN).map((i) => (
                              <li key={i.key}>
                                <div><Link to={i.to}>{i.title}</Link><div className="bravo-sub">{i.sub}</div></div>
                                <Button size="small" icon={<CheckOutlined />} aria-label={`Đánh dấu hoàn thành: ${i.title}`} onClick={() => markWork(userId, i.key, true)}>Hoàn thành</Button>
                              </li>
                            ))}
                            {g.open.length > SHOWN && <li className="bravo-sub">Còn {fmtNumber(g.open.length - SHOWN)} việc khác trong danh sách đầy đủ.</li>}
                            {g.done.map((i) => (
                              <li key={i.key} className="is-done">
                                <CheckCircleFilled className="bravo-work-ok" aria-hidden />
                                <div><Link to={i.to}>{i.title}</Link><div className="bravo-sub">{i.at ? `Hoàn thành lúc ${i.at}` : 'Hoàn thành, đã xử lý trong hệ thống'}</div></div>
                                {i.undo && <Button size="small" type="text" aria-label={`Bỏ đánh dấu hoàn thành: ${i.title}`} onClick={() => markWork(userId, i.key, false)}>Hoàn tác</Button>}
                              </li>
                            ))}
                          </ul>
                        )
                    )}
                  </li>
                )
              })}
            </ul>
          )}
      </div>
      <div className="bravo-sub bravo-fill-foot">Đánh dấu chỉ để bạn theo dõi trong ngày; duyệt hay chốt kết quả vẫn làm ở trang của việc đó.</div>
    </Card>
  )
}
