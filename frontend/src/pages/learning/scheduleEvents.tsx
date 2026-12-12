import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Button, Calendar, Descriptions, Drawer, Space, Spin } from 'antd'
import { EnvironmentOutlined, FlagOutlined, LinkOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import type { ScheduleEvent } from '../../api/types'
import { LabelTag } from '../../components/StatusTag'
import { ATTENDANCE_STATUS, SESSION_STATUS } from '../../lib/labels'
import dayjs, { APP_TZ, fmtDate } from '../../lib/time'

const local = (v: string) => dayjs.utc(v).tz(APP_TZ)
export const dayKey = (e: ScheduleEvent) => (e.startTime ? local(e.startTime).format('YYYY-MM-DD') : dayjs(e.date).format('YYYY-MM-DD'))

export function groupByDay(events: ScheduleEvent[]) {
  const map = new Map<string, ScheduleEvent[]>()
  for (const e of events) map.set(dayKey(e), [...(map.get(dayKey(e)) ?? []), e])
  return map
}

// Bốn loại sự kiện (design.md 8.18); đã hủy dùng xám + gạch ngang + chữ
const kindOf = (e: ScheduleEvent) =>
  e.status === 'CANCELLED' ? 'is-cancelled' : e.kind === 'DUE' ? 'is-due' : e.role === 'TEACHER' ? 'is-teach' : 'is-learn'
const timeOf = (e: ScheduleEvent, sep = ' – ') =>
  e.startTime ? `${local(e.startTime).format('HH:mm')}${sep}${local(e.endTime!).format('HH:mm')}` : 'Cả ngày'
const codeOf = (e: ScheduleEvent) => e.classCode ?? e.courseCode
const speak = (e: ScheduleEvent) => [
  e.kind === 'DUE' ? `Hạn hoàn thành khóa ${e.courseCode}` : timeOf(e, ' đến '),
  e.classCode && `lớp ${e.classCode}`, e.location, e.status === 'CANCELLED' && 'đã hủy',
].filter(Boolean).join(', ')

/** Một sự kiện trong ô lịch tháng: nút thật, đọc đủ thông tin bằng trình đọc màn hình. */
export function EventChip({ e, onClick }: { e: ScheduleEvent; onClick: () => void }) {
  return (
    <button type="button" className={`bravo-event ${kindOf(e)}`} aria-label={speak(e)} title={speak(e)} onClick={(ev) => { ev.stopPropagation(); onClick() }}>
      {e.startTime ? local(e.startTime).format('HH:mm') : <FlagOutlined aria-hidden />} {codeOf(e)}{e.status === 'CANCELLED' && ' (đã hủy)'}
    </button>
  )
}

export function EventList({ items, onOpen, empty, showDate }: { items: ScheduleEvent[]; onOpen: (e: ScheduleEvent) => void; empty: string; showDate?: boolean }) {
  if (items.length === 0) return <div className="bravo-sub" style={{ paddingBlock: 12 }}>{empty}</div>
  return (
    <ul className="bravo-plain-list">
      {items.map((e, i) => (
        <li key={`${e.kind}-${e.sessionId ?? e.enrollmentId ?? i}-${e.role}`} className={`bravo-event-row ${kindOf(e)}`}>
          <div className="bravo-list-line">
            <span>{showDate && `${dayjs(dayKey(e)).format('dd DD/MM')} · `}{e.kind === 'DUE' ? <><FlagOutlined aria-hidden /> Hạn hoàn thành</> : timeOf(e)}</span>
            {e.status === 'CANCELLED' ? <LabelTag map={SESSION_STATUS} code={e.status} /> : e.attendanceStatus && <LabelTag map={ATTENDANCE_STATUS} code={e.attendanceStatus} />}
          </div>
          <div><Button type="link" className="bravo-inline-link" onClick={() => onOpen(e)}>{e.title}</Button></div>
          <div className="bravo-sub">{[e.classCode, e.courseName, e.location].filter(Boolean).join(' · ')}</div>
        </li>
      ))}
    </ul>
  )
}

/** Ngăn kéo chi tiết một buổi học hoặc hạn hoàn thành. */
export function EventDrawer({ e, onClose }: { e: ScheduleEvent | null; onClose: () => void }) {
  return (
    <Drawer open={!!e} onClose={onClose} title={e?.title} width="min(420px, 100vw)">
      {e && (e.kind === 'DUE' ? (
        <Space direction="vertical">
          <span>Hạn hoàn thành khóa <strong>{e.courseCode} – {e.courseName}</strong>: {fmtDate(e.date)}.</span>
          {e.enrollmentId && <Link to={`/learn/${e.enrollmentId}`}>Mở trang học</Link>}
        </Space>
      ) : (
        <>
          <Descriptions size="small" column={1}>
            <Descriptions.Item label="Thời gian">{local(e.startTime!).format('dddd DD/MM/YYYY, HH:mm')} – {local(e.endTime!).format('HH:mm')}</Descriptions.Item>
            <Descriptions.Item label="Lớp">{e.classCode}</Descriptions.Item>
            <Descriptions.Item label="Khóa đào tạo">{e.courseCode} – {e.courseName}</Descriptions.Item>
            <Descriptions.Item label="Giảng viên">{e.instructorName ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Trạng thái">
              <Space wrap><LabelTag map={SESSION_STATUS} code={e.status} />{e.attendanceStatus && <LabelTag map={ATTENDANCE_STATUS} code={e.attendanceStatus} />}</Space>
            </Descriptions.Item>
            {e.location && <Descriptions.Item label="Địa điểm"><EnvironmentOutlined aria-hidden />&nbsp;{e.location}</Descriptions.Item>}
            {e.meetingUrl && <Descriptions.Item label="Trực tuyến"><a href={e.meetingUrl} target="_blank" rel="noreferrer"><LinkOutlined aria-hidden /> Link họp</a></Descriptions.Item>}
            {e.preparation && <Descriptions.Item label="Chuẩn bị">{e.preparation}</Descriptions.Item>}
          </Descriptions>
          {e.role === 'LEARNER' && e.enrollmentId && <Link to={`/learn/${e.enrollmentId}`}>Mở trang học của lớp</Link>}
          {e.role !== 'LEARNER' && e.classId && <Link to={`/classes/${e.classId}`}>Mở lớp (điểm danh, theo dõi)</Link>}
        </>
      ))}
    </Drawer>
  )
}

/** Lưới tháng. `compact`: ô nhỏ chỉ có số sự kiện (trang Tổng quan, màn hình hẹp); ngược lại tối đa 3 sự kiện mỗi ô. */
export function MonthGrid({ month, selected, events, loading, compact, onSelect, onOpen }: {
  month: Dayjs
  selected: Dayjs
  events: ScheduleEvent[]
  loading?: boolean
  compact?: boolean
  onSelect: (d: Dayjs) => void
  onOpen?: (e: ScheduleEvent) => void
}) {
  const byDay = groupByDay(events)
  const today = dayjs().tz(APP_TZ)
  return (
    <Spin spinning={!!loading}>
      <Calendar className={`bravo-calendar${compact ? ' is-compact' : ''}`} fullscreen={!compact} headerRender={() => null}
        value={selected.isSame(month, 'month') ? selected : month} onSelect={onSelect}
        fullCellRender={(d: Dayjs, info) => {
          if (info.type !== 'date') return info.originNode
          const items = byDay.get(d.format('YYYY-MM-DD')) ?? []
          const isToday = d.isSame(today, 'day')
          const cls = ['bravo-cal-cell', d.isSame(month, 'month') ? '' : 'is-outside', d.isSame(selected, 'day') ? 'is-selected' : '', isToday ? 'is-today' : '']
          return (
            <div className={cls.filter(Boolean).join(' ')}>
              <span className="bravo-cal-day" aria-label={`${d.format('DD/MM/YYYY')}${isToday ? ', hôm nay' : ''}${items.length ? `, ${items.length} sự kiện` : ''}`}>{d.date()}</span>
              {compact ? items.length > 0 && <span className="bravo-cal-count" aria-hidden>{items.length}</span> : (
                <>
                  {items.slice(0, 3).map((e, i) => <EventChip key={i} e={e} onClick={() => onOpen?.(e)} />)}
                  {items.length > 3 && <span className="bravo-sub">+{items.length - 3} sự kiện</span>}
                </>
              )}
            </div>
          )
        }} />
    </Spin>
  )
}

/** Trạng thái tháng đang xem và ngày đang chọn, dùng chung cho trang Lịch và lịch nhỏ ở trang Tổng quan. */
export function useMonth() {
  const now = dayjs().tz(APP_TZ)
  const [month, setMonth] = useState(() => now.startOf('month'))
  const [selected, setSelected] = useState(() => now)
  return {
    month,
    selected,
    from: month.startOf('month').startOf('week').format('YYYY-MM-DD'),
    to: month.endOf('month').endOf('week').format('YYYY-MM-DD'),
    select: (d: Dayjs) => {
      setSelected(d)
      if (!d.isSame(month, 'month')) setMonth(d.startOf('month'))
    },
    /** Đổi tháng: chọn hôm nay nếu là tháng này, ngược lại ngày đầu tháng. */
    go: (d: Dayjs) => {
      setMonth(d.startOf('month'))
      setSelected(d.isSame(now, 'month') ? now : d.startOf('month'))
    },
    goToday: () => {
      setMonth(now.startOf('month'))
      setSelected(now)
    },
  }
}
