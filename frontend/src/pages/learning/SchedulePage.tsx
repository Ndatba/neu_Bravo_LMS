import { useState } from 'react'
import { Button, Card, Col, DatePicker, Grid, Row, Segmented, Space, Typography } from 'antd'
import { LeftOutlined, RightOutlined } from '@ant-design/icons'
import { useSchedule } from '../../api/blended'
import type { ScheduleEvent } from '../../api/types'
import { useActiveRole } from '../../auth/activeRole'
import RouteTabs from '../../components/RouteTabs'
import { CLASS_TABS } from '../../lib/sections'
import PageHeader from '../../components/PageHeader'
import dayjs from '../../lib/time'
import { EventDrawer, EventList, MonthGrid, dayKey, groupByDay, useMonth } from './scheduleEvents'

type Mode = 'my' | 'teach' | 'manage'
type View = 'month' | 'list'

const TITLE: Record<Mode, string> = { my: 'Lịch học', teach: 'Lịch giảng dạy', manage: 'Lịch đào tạo' }

/**
 * `mode` trống (liên kết trong thông báo /schedule): lịch theo vai trò đang dùng.
 * Lịch học / lịch dạy dạng tháng (FR04-06, FR04-14): buổi học của lớp mình học (kèm kết quả điểm danh), buổi mình dạy,
 * hạn hoàn thành khóa; QLĐT xem toàn bộ lớp. Bấm một buổi để xem địa điểm, link họp, yêu cầu chuẩn bị.
 */
export default function SchedulePage({ mode: fixed }: { mode?: Mode }) {
  const screens = Grid.useBreakpoint()
  const narrow = screens.md === false
  const role = useActiveRole()
  const mode = fixed ?? (role === 'TM' ? 'manage' : role === 'INS' ? 'teach' : 'my')
  const showAll = mode === 'manage'
  const { month, selected, from, to, select, go, goToday } = useMonth()
  const [picked, setPicked] = useState<View>()
  const view = picked ?? (narrow ? 'list' : 'month')
  const [open, setOpen] = useState<ScheduleEvent | null>(null)
  const { data = [], isFetching } = useSchedule(from, to, showAll)

  const dayEvents = groupByDay(data).get(selected.format('YYYY-MM-DD')) ?? []
  const monthEvents = data.filter((e) => dayjs(dayKey(e)).isSame(month, 'month'))

  return (
    <>
      <PageHeader title={TITLE[mode]} sub="Giờ Việt Nam" />
      {mode === 'manage' && <RouteTabs label="Lớp đào tạo" tabs={CLASS_TABS} />}
      <Card>
        <div className="bravo-filter-bar">
          <Space.Compact>
            <Button icon={<LeftOutlined />} aria-label="Tháng trước" title="Tháng trước" onClick={() => go(month.subtract(1, 'month'))} />
            <DatePicker picker="month" format="[Tháng] MM/YYYY" allowClear={false} aria-label="Tháng" style={{ width: 160 }} value={month} onChange={(d) => d && go(d)} />
            <Button icon={<RightOutlined />} aria-label="Tháng sau" title="Tháng sau" onClick={() => go(month.add(1, 'month'))} />
          </Space.Compact>
          <Button onClick={goToday}>Hôm nay</Button>
          <Segmented style={{ marginInlineStart: narrow ? 0 : 'auto' }} aria-label="Cách xem" value={view} onChange={(v) => setPicked(v)}
            options={[{ value: 'month' as View, label: 'Tháng' }, { value: 'list' as View, label: 'Danh sách' }]} />
        </div>
        <div className="bravo-legend">
          {mode === 'teach' ? <span className="is-teach">Buổi tôi dạy</span> : <span className="is-learn">Buổi học</span>}
          {mode === 'my' && <span className="is-due">Hạn hoàn thành khóa</span>}
          <span className="is-cancelled">Đã hủy</span>
        </div>
        {view === 'month' ? (
          <Row gutter={[16, 16]}>
            <Col xs={24} xl={17}>
              <MonthGrid month={month} selected={selected} events={data} loading={isFetching} compact={narrow} onSelect={select} onOpen={setOpen} />
            </Col>
            <Col xs={24} xl={7}>
              <Typography.Title level={2} className="bravo-card-title" style={{ textTransform: 'capitalize' }}>{selected.format('dddd, DD/MM/YYYY')}</Typography.Title>
              <EventList items={dayEvents} onOpen={setOpen} empty="Không có buổi học hay hạn nào trong ngày." />
            </Col>
          </Row>
        ) : (
          <EventList items={monthEvents} onOpen={setOpen} showDate empty="Không có buổi học hay hạn nào trong tháng." />
        )}
      </Card>
      <EventDrawer e={open} onClose={() => setOpen(null)} />
    </>
  )
}
