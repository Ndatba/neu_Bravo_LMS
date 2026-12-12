import { useState } from 'react'
import { Alert, Button, Card, Col, DatePicker, Grid, Row, Segmented, Space, Typography } from 'antd'
import { LeftOutlined, RightOutlined } from '@ant-design/icons'
import { useSchedule } from '../../api/blended'
import type { ScheduleEvent } from '../../api/types'
import dayjs from '../../lib/time'
import { EventDrawer, EventList, MonthGrid, dayKey, groupByDay, useMonth } from './scheduleEvents'

export type ScheduleMode = 'my' | 'teach' | 'manage'
type View = 'month' | 'list'

/**
 * Lịch tháng đầy đủ (FR04-06, FR04-14): nằm ở Tổng quan của NV (lịch học), GV (lịch giảng dạy) và trang Lịch đào tạo của QLĐT.
 * Tài khoản vừa học vừa dạy chỉ thấy phần của vai trò đang dùng. Bấm một buổi để xem địa điểm, link họp, yêu cầu chuẩn bị.
 */
export default function ScheduleCard({ mode, title }: { mode: ScheduleMode; title?: string }) {
  const narrow = Grid.useBreakpoint().md === false
  const { month, selected, from, to, select, go, goToday } = useMonth()
  const [picked, setPicked] = useState<View>()
  const view = picked ?? (narrow ? 'list' : 'month')
  const [open, setOpen] = useState<ScheduleEvent | null>(null)
  const { data: all = [], isFetching, error, refetch } = useSchedule(from, to, mode === 'manage')
  const data = mode === 'manage' ? all : all.filter((e) => (e.role === 'TEACHER') === (mode === 'teach'))

  const dayEvents = groupByDay(data).get(selected.format('YYYY-MM-DD')) ?? []
  const monthEvents = data.filter((e) => dayjs(dayKey(e)).isSame(month, 'month'))

  return (
    <Card id="lich" className="bravo-schedule">
      <div className="bravo-filter-bar">
        {title && <Typography.Title level={2} className="bravo-card-title">{title}</Typography.Title>}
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
        <span className="bravo-legend-note">Giờ Việt Nam</span>
      </div>
      {error ? <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />
        : view === 'month' ? (
          <Row gutter={[24, 16]}>
            <Col xs={24} xl={17}>
              <MonthGrid month={month} selected={selected} events={data} loading={isFetching} compact={narrow} onSelect={select} onOpen={setOpen} />
            </Col>
            <Col xs={24} xl={7}>
              <Typography.Title level={3} className="bravo-card-title" style={{ textTransform: 'capitalize' }}>{selected.format('dddd, DD/MM/YYYY')}</Typography.Title>
              <EventList items={dayEvents} onOpen={setOpen} empty={mode === 'teach' ? 'Không có buổi dạy nào trong ngày.' : 'Không có buổi học hay hạn nào trong ngày.'} />
            </Col>
          </Row>
        ) : (
          <EventList items={monthEvents} onOpen={setOpen} showDate empty={mode === 'teach' ? 'Không có buổi dạy nào trong tháng.' : 'Không có buổi học hay hạn nào trong tháng.'} />
        )}
      <EventDrawer e={open} onClose={() => setOpen(null)} />
    </Card>
  )
}
