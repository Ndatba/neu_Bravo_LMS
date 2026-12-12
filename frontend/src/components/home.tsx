import { useEffect, type ReactNode } from 'react'
import { useLocation } from 'react-router-dom'
import { Button } from 'antd'
import { EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import dayjs, { APP_TZ } from '../lib/time'

/** Khối navy đầu trang Tổng quan: đúng một việc kế tiếp và nút vào thẳng việc đó (design.md 10.2). */
export function Hero({ label, title, children, progress, side }: {
  label: string
  title: string
  children?: ReactNode
  progress?: { done: number; total: number }
  side?: ReactNode
}) {
  return (
    <section className="bravo-hero" aria-label={label}>
      <div className="bravo-hero-main">
        <div className="bravo-hero-label">{label}</div>
        <h2 className="ant-typography">{title}</h2>
        {children}
        {progress && progress.total > 0 && (
          <div className="bravo-hero-bar">
            <div aria-hidden><div style={{ width: `${(progress.done * 100) / progress.total}%` }} /></div>
            <span>{progress.done}/{progress.total} bài bắt buộc</span>
          </div>
        )}
      </div>
      {side && <div className="bravo-hero-side">{side}</div>}
    </section>
  )
}

/** Một buổi học sắp tới: ô ngày lớn, giờ, nơi học, việc cần chuẩn bị. */
export function SessionRow({ start, end, title, context, location, meetingUrl, preparation }: {
  start: string
  end: string
  title: ReactNode
  context?: ReactNode
  location?: string | null
  meetingUrl?: string | null
  preparation?: string | null
}) {
  const from = dayjs.utc(start).tz(APP_TZ)
  const to = dayjs.utc(end).tz(APP_TZ)
  return (
    <div className="bravo-date-row">
      <div className="bravo-date-tile"><strong>{from.format('DD')}</strong>Tháng {from.month() + 1}</div>
      <div style={{ minWidth: 0 }}>
        <div>{title}</div>
        <div className="bravo-sub">{from.format('dddd, HH:mm').replace(/^./, (c) => c.toUpperCase())} – {to.format('HH:mm')}{context && <> · {context}</>}</div>
        {location && <div className="bravo-sub"><EnvironmentOutlined aria-hidden /> {location}</div>}
        {meetingUrl && <div className="bravo-sub"><a href={meetingUrl} target="_blank" rel="noreferrer"><LinkOutlined aria-hidden /> Link họp</a></div>}
        {preparation && <div className="bravo-sub">Chuẩn bị: {preparation}</div>}
      </div>
    </div>
  )
}

/** Cuộn tới phần tử của `#…` trên URL khi các khối phía trên đã tải xong (nếu cuộn sớm hơn, lịch sẽ bị đẩy đi chỗ khác). */
export function useHashScroll(ready: boolean) {
  const { hash, key } = useLocation()
  useEffect(() => {
    if (ready && hash) document.getElementById(hash.slice(1))?.scrollIntoView()
  }, [ready, hash, key])
}

export const BlockError = ({ error, onRetry }: { error: Error; onRetry: () => void }) => (
  <div className="bravo-danger" role="alert">{error.message} <Button size="small" onClick={onRetry}>Thử lại</Button></div>
)
