import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Badge, Calendar, Card, Col, Descriptions, Drawer, Empty, Grid, List, Row, Segmented, Space, Switch, Tag, Typography } from 'antd'
import { EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { useSchedule } from '../../api/blended'
import type { ScheduleEvent } from '../../api/types'
import { useMe } from '../../api/auth'
import { LabelTag } from '../../components/StatusTag'
import { ATTENDANCE_STATUS, SESSION_STATUS } from '../../lib/labels'
import dayjs, { APP_TZ, fmtDate } from '../../lib/time'

type Mode = 'my' | 'teach' | 'manage'

const ROLE: Record<string, [string, string]> = {
  LEARNER: ['Học', 'blue'],
  TEACHER: ['Dạy', 'purple'],
  MANAGER: ['Lớp', 'cyan'],
}

const local = (v: string) => dayjs.utc(v).tz(APP_TZ)
const dayKey = (e: ScheduleEvent) => (e.startTime ? local(e.startTime).format('YYYY-MM-DD') : dayjs(e.date).format('YYYY-MM-DD'))

/**
 * Lịch học / lịch dạy dạng tháng (FR04-06, FR04-14): buổi học của lớp mình học (kèm kết quả điểm danh), buổi mình dạy,
 * hạn hoàn thành khóa; QLĐT xem toàn bộ lớp. Bấm một buổi để xem địa điểm, link họp, yêu cầu chuẩn bị.
 */
export default function SchedulePage({ mode }: { mode: Mode }) {
  const screens = Grid.useBreakpoint()
  const { data: me } = useMe()
  const isManager = !!me?.roles.includes('TM')
  const [all, setAll] = useState(mode === 'manage')
  const [month, setMonth] = useState(() => dayjs().tz(APP_TZ).startOf('month'))
  const [selected, setSelected] = useState(() => dayjs().tz(APP_TZ))
  const [view, setView] = useState<'month' | 'list'>(screens.md === false ? 'list' : 'month')
  const [open, setOpen] = useState<ScheduleEvent | null>(null)

  const from = month.startOf('month').startOf('week')
  const to = month.endOf('month').endOf('week')
  const { data = [], isFetching } = useSchedule(from.format('YYYY-MM-DD'), to.format('YYYY-MM-DD'), all && isManager)

  const byDay = useMemo(() => {
    const map = new Map<string, ScheduleEvent[]>()
    for (const e of data) {
      const k = dayKey(e)
      map.set(k, [...(map.get(k) ?? []), e])
    }
    return map
  }, [data])

  const title = mode === 'teach' ? 'Lịch dạy' : mode === 'manage' ? 'Lịch đào tạo' : 'Lịch học'
  const dayEvents = byDay.get(selected.format('YYYY-MM-DD')) ?? []
  const monthEvents = data.filter((e) => dayjs(dayKey(e)).isSame(month, 'month'))

  return (
    <Card title={title} loading={!data && isFetching}
      extra={(
        <Space wrap>
          {isManager && <><Switch checked={all} onChange={setAll} /> <span>Tất cả lớp</span></>}
          <Segmented value={view} onChange={(v) => setView(v as 'month' | 'list')} options={[{ value: 'month', label: 'Tháng' }, { value: 'list', label: 'Danh sách' }]} />
        </Space>
      )}>
      <Space wrap style={{ marginBottom: 8 }}>
        {Object.entries(ROLE).filter(([k]) => (all && isManager) === (k === 'MANAGER')).map(([k, [label, color]]) => <Tag key={k} color={color}>{label === 'Lớp' ? 'Buổi học' : label === 'Học' ? 'Buổi học của tôi' : 'Buổi tôi dạy'}</Tag>)}
        {!(all && isManager) && <Tag color="red">Hạn hoàn thành khóa</Tag>}
        <Typography.Text type="secondary">Giờ Việt Nam</Typography.Text>
      </Space>
      {view === 'month' ? (
        <Row gutter={16}>
          <Col xs={24} xl={17}>
            <Calendar value={selected} fullscreen={screens.md !== false}
              onSelect={(d, info) => { setSelected(d); if (info.source !== 'date') setMonth(d.startOf('month')) }}
              onPanelChange={(d) => setMonth(d.startOf('month'))}
              cellRender={(d: Dayjs, info) => {
                if (info.type !== 'date') return info.originNode
                const items = byDay.get(d.format('YYYY-MM-DD')) ?? []
                if (screens.md === false) return items.length ? <Badge count={items.length} size="small" /> : null
                return (
                  <div style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    {items.slice(0, 3).map((e, i) => <EventChip key={i} e={e} onClick={() => setOpen(e)} />)}
                    {items.length > 3 && <Typography.Text type="secondary" style={{ fontSize: 11 }}>+{items.length - 3} sự kiện</Typography.Text>}
                  </div>
                )
              }} />
          </Col>
          <Col xs={24} xl={7}>
            <Typography.Title level={5}>{selected.format('dddd, DD/MM/YYYY')}</Typography.Title>
            <EventList items={dayEvents} onOpen={setOpen} empty="Không có buổi học hay hạn nào trong ngày" />
          </Col>
        </Row>
      ) : (
        <>
          <Space style={{ marginBottom: 12 }}>
            <a onClick={() => setMonth(month.subtract(1, 'month'))}>‹ Tháng trước</a>
            <strong>Tháng {month.format('MM/YYYY')}</strong>
            <a onClick={() => setMonth(month.add(1, 'month'))}>Tháng sau ›</a>
          </Space>
          <EventList items={monthEvents} onOpen={setOpen} showDate empty="Không có sự kiện trong tháng" />
        </>
      )}
      <Drawer open={!!open} onClose={() => setOpen(null)} title={open?.title} width={screens.md === false ? '100%' : 420}>
        {open && <EventDetail e={open} />}
      </Drawer>
    </Card>
  )
}

function color(e: ScheduleEvent) {
  return e.kind === 'DUE' ? 'red' : (ROLE[e.role]?.[1] ?? 'blue')
}

function EventChip({ e, onClick }: { e: ScheduleEvent; onClick: () => void }) {
  const cancelled = e.status === 'CANCELLED'
  return (
    <Tag color={color(e)} onClick={(ev) => { ev.stopPropagation(); onClick() }}
      style={{ margin: 0, cursor: 'pointer', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap', maxWidth: '100%', textDecoration: cancelled ? 'line-through' : undefined }}>
      {e.startTime ? `${local(e.startTime).format('HH:mm')} ` : '⚑ '}{e.classCode ?? e.courseCode}
    </Tag>
  )
}

function EventList({ items, onOpen, empty, showDate }: { items: ScheduleEvent[]; onOpen: (e: ScheduleEvent) => void; empty: string; showDate?: boolean }) {
  if (items.length === 0) return <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={empty} />
  return (
    <List size="small" dataSource={items} renderItem={(e) => (
      <List.Item style={{ cursor: 'pointer' }} onClick={() => onOpen(e)}>
        <List.Item.Meta
          avatar={<Badge color={color(e)} />}
          title={(
            <Space wrap size={4}>
              <span style={{ textDecoration: e.status === 'CANCELLED' ? 'line-through' : undefined }}>
                {showDate && `${dayjs(dayKey(e)).format('dd DD/MM')} · `}
                {e.startTime ? `${local(e.startTime).format('HH:mm')}–${local(e.endTime!).format('HH:mm')}` : 'Cả ngày'}
              </span>
              {e.status === 'CANCELLED' && <Tag color="error">Đã hủy</Tag>}
              {e.attendanceStatus && <LabelTag map={ATTENDANCE_STATUS} code={e.attendanceStatus} />}
            </Space>
          )}
          description={<>{e.title}<br /><Typography.Text type="secondary">{e.classCode ? `${e.classCode} · ` : ''}{e.courseName}</Typography.Text></>}
        />
      </List.Item>
    )} />
  )
}

function EventDetail({ e }: { e: ScheduleEvent }) {
  if (e.kind === 'DUE') {
    return (
      <Space direction="vertical">
        <Typography.Text>Hạn hoàn thành khóa <strong>{e.courseCode} – {e.courseName}</strong>: {fmtDate(e.date)}.</Typography.Text>
        {e.enrollmentId && <Link to={`/learn/${e.enrollmentId}`}>Vào học</Link>}
      </Space>
    )
  }
  return (
    <Space direction="vertical" size={12} style={{ width: '100%' }}>
      <Descriptions size="small" column={1} bordered>
        <Descriptions.Item label="Thời gian">{local(e.startTime!).format('dddd DD/MM/YYYY, HH:mm')} – {local(e.endTime!).format('HH:mm')}</Descriptions.Item>
        <Descriptions.Item label="Lớp">{e.classCode}</Descriptions.Item>
        <Descriptions.Item label="Khóa học">{e.courseCode} – {e.courseName}</Descriptions.Item>
        <Descriptions.Item label="Giảng viên">{e.instructorName}</Descriptions.Item>
        <Descriptions.Item label="Trạng thái">
          <Space wrap><LabelTag map={SESSION_STATUS} code={e.status} />{e.attendanceStatus && <LabelTag map={ATTENDANCE_STATUS} code={e.attendanceStatus} />}</Space>
        </Descriptions.Item>
        {e.location && <Descriptions.Item label="Địa điểm"><EnvironmentOutlined /> {e.location}</Descriptions.Item>}
        {e.meetingUrl && <Descriptions.Item label="Trực tuyến"><a href={e.meetingUrl} target="_blank" rel="noreferrer"><LinkOutlined /> Link họp</a></Descriptions.Item>}
        {e.preparation && <Descriptions.Item label="Chuẩn bị">{e.preparation}</Descriptions.Item>}
      </Descriptions>
      {e.role === 'LEARNER' && e.enrollmentId && <Link to={`/learn/${e.enrollmentId}`}>Mở trang học của lớp</Link>}
      {e.role !== 'LEARNER' && e.classId && <Link to={`/classes/${e.classId}`}>Mở lớp (điểm danh, theo dõi)</Link>}
    </Space>
  )
}
