import dayjs, { APP_TZ, fmtDate } from '../lib/time'

/** Hạn hoàn thành. "Quá hạn" là cờ tính toán nên ghi bằng chữ cạnh ngày, không dùng nhãn trạng thái (design.md 8.15). */
export default function DueDate({ date, overdue, none = '—' }: { date?: string | null; overdue?: boolean; none?: string }) {
  if (!date) return <span className="bravo-sub">{none}</span>
  if (!overdue) return <span className="bravo-nowrap">{fmtDate(date)}</span>
  const days = dayjs().tz(APP_TZ).startOf('day').diff(dayjs.tz(date, APP_TZ).startOf('day'), 'day')
  return (
    <span className="bravo-danger">
      <span className="bravo-nowrap">{fmtDate(date)}</span>{' '}
      <span className="bravo-nowrap">quá hạn{days > 0 ? ` ${days} ngày` : ''}</span>
    </span>
  )
}
