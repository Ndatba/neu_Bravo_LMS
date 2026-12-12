import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Button, Card, Select, Skeleton, Table, Typography } from 'antd'
import { LeftOutlined, RightOutlined } from '@ant-design/icons'
import { useSchedule } from '../../api/blended'
import { qs } from '../../api/http'
import { useDashboard, type ReportFilter } from '../../api/reports'
import type { ScheduleEvent } from '../../api/types'
import FilterBar from '../../components/FilterBar'
import { KpiRow } from '../../components/KpiCard'
import { DepartmentSelect } from '../../components/OrgSelects'
import PeriodSelect, { periods } from '../../components/PeriodSelect'
import { CHART, GroupedBarChart, RateBar } from '../../components/charts'
import { BlockError } from '../../components/home'
import { fmtNumber } from '../../lib/format'
import { DELIVERY_OPTIONS, deliveryMode } from '../../lib/labels'
import { useListFilter } from '../../lib/listFilter'
import dayjs, { APP_TZ } from '../../lib/time'
import { EventDrawer, EventList, MonthGrid, groupByDay, useMonth } from '../learning/scheduleEvents'
import { StatusBreakdown, periodText } from '../reports/shared'
import WorkChecklist from './WorkChecklist'

/**
 * Tổng quan QLĐT (QL-01). Ba hàng trên cùng một lưới 7/5: lịch và việc cần xử lý, dải chỉ số, biểu đồ và tình hình học tập.
 * Hai thẻ cùng hàng luôn cao bằng nhau; danh sách dài thì cuộn trong thẻ.
 */
export default function ManagerHome({ userId }: { userId: number }) {
  const month = periods().month
  const { filter, patch, clear, active } = useListFilter<ReportFilter & { page?: number }>({ from: month.from, to: month.to })
  const { from, to, departmentId, deliveryMode: mode } = filter
  const scope = { from, to, departmentId, deliveryMode: mode }
  const dashboard = useDashboard(scope)
  // Bỏ kỳ thì máy chủ trả 6 tháng gần nhất: xem được xu hướng dù đang lọc "Tháng này"
  const trend = useDashboard({ departmentId, deliveryMode: mode })
  return (
    <div className="bravo-board">
      <div className="is-main"><TrainingCalendar /></div>
      <div className="is-side"><WorkChecklist userId={userId} /></div>
      <div className="is-full">
        <Card size="small" title="Chỉ số trong kỳ" extra={<Link to={`/manage/reports${qs(scope)}`}>Xem báo cáo</Link>}>
          <FilterBar active={active} onClear={clear} extra={<span className="bravo-sub">{periodText(scope)}</span>}>
            <PeriodSelect from={from} to={to} onChange={(a, b) => patch({ from: a, to: b })} />
            <DepartmentSelect aria-label="Phòng ban" placeholder="Phòng ban" allowClear style={{ width: 200 }} value={departmentId} onChange={(v) => patch({ departmentId: v })} />
            <Select aria-label="Hình thức học" placeholder="Hình thức học" allowClear style={{ width: 180 }} options={DELIVERY_OPTIONS} value={mode} onChange={(v) => patch({ deliveryMode: v })} />
          </FilterBar>
          <KpiRow strip kpis={dashboard.data?.kpis} error={dashboard.error} onRetry={() => dashboard.refetch()} />
          {mode && <div className="bravo-sub" style={{ marginTop: 12 }}>Tỷ lệ hoàn thành chương trình không tách theo hình thức học.</div>}
        </Card>
      </div>
      <div className="is-main">
        <Card size="small" title="Ghi danh và hoàn thành 6 tháng gần nhất" extra={<span className="bravo-sub">Không theo kỳ đã chọn</span>}>
          {trend.error ? <BlockError error={trend.error} onRetry={() => trend.refetch()} />
            : !trend.data ? <Skeleton active title={false} paragraph={{ rows: 6 }} /> : (
              <GroupedBarChart unit="lượt" height={260}
                labels={trend.data.months.map((m) => `${String(m.month).padStart(2, '0')}/${String(m.year).slice(2)}`)}
                series={[
                  { name: 'Ghi danh mới', color: CHART.enrolled, values: trend.data.months.map((m) => m.enrolled) },
                  { name: 'Hoàn thành', color: CHART.done, values: trend.data.months.map((m) => m.completed) },
                ]} />
            )}
        </Card>
      </div>
      <div className="is-side">
        <Card size="small" title="Tình hình học tập" extra={<span className="bravo-sub">Trong kỳ</span>}>
          {dashboard.data ? (
            <>
              <StatusBreakdown data={dashboard.data} />
              {dashboard.data.enrollments > 0 && (
                <Table size="small" style={{ marginTop: 12 }} pagination={false} rowKey="deliveryMode" dataSource={dashboard.data.modes}
                  columns={[
                    { title: 'Hình thức', render: (_, m) => deliveryMode(m.deliveryMode) },
                    { title: 'Ghi danh', dataIndex: 'total', align: 'right', render: fmtNumber },
                    { title: 'Hoàn thành', align: 'right', render: (_, m) => <RateBar value={m.completionRate} width={50} /> },
                  ]} />
              )}
            </>
          ) : !dashboard.error && <Skeleton active title={false} />}
        </Card>
      </div>
    </div>
  )
}

/** Lịch tháng của mọi lớp; bên cạnh là buổi học của ngày đang chọn và các buổi trong 7 ngày tới. */
function TrainingCalendar() {
  const { month, selected, from, to, select, go, goToday } = useMonth()
  const { data = [], isFetching, error, refetch } = useSchedule(from, to, true)
  const now = dayjs().tz(APP_TZ)
  const ahead = useSchedule(now.format('YYYY-MM-DD'), now.add(7, 'day').format('YYYY-MM-DD'), true)
  const coming = ahead.data?.filter((e) => e.kind === 'SESSION' && e.status === 'PLANNED' && dayjs.utc(e.endTime).isAfter(now)) ?? []
  const [open, setOpen] = useState<ScheduleEvent | null>(null)
  return (
    <Card size="small" title="Lịch đào tạo" extra={<Link to="/manage/schedule">Mở lịch</Link>}>
      {error ? <BlockError error={error} onRetry={() => refetch()} /> : (
        <div className="bravo-home-calendar">
          <div>
            <div className="bravo-list-line" style={{ alignItems: 'center', marginBottom: 8 }}>
              <strong>Tháng {month.format('MM/YYYY')}</strong>
              <span className="bravo-nowrap">
                <Button type="text" size="small" icon={<LeftOutlined />} aria-label="Tháng trước" onClick={() => go(month.subtract(1, 'month'))} />
                <Button type="text" size="small" onClick={goToday}>Hôm nay</Button>
                <Button type="text" size="small" icon={<RightOutlined />} aria-label="Tháng sau" onClick={() => go(month.add(1, 'month'))} />
              </span>
            </div>
            <MonthGrid compact month={month} selected={selected} events={data} loading={isFetching} onSelect={select} />
          </div>
          <div className="bravo-home-agenda">
            <div className="bravo-fill-scroll">
              <Typography.Title level={3} className="bravo-card-title">{selected.format('dddd, DD/MM').replace(/^./, (c) => c.toUpperCase())}</Typography.Title>
              <EventList items={groupByDay(data).get(selected.format('YYYY-MM-DD')) ?? []} onOpen={setOpen} empty="Không có buổi học trong ngày." />
              <Typography.Title level={3} className="bravo-card-title" style={{ marginTop: 12 }}>7 ngày tới</Typography.Title>
              {ahead.error ? <BlockError error={ahead.error} onRetry={() => ahead.refetch()} />
                : <EventList showDate items={coming.slice(0, 5)} onOpen={setOpen} empty={ahead.isLoading ? 'Đang tải…' : 'Không có buổi học nào.'} />}
              {coming.length > 5 && <Link to="/manage/schedule">Xem thêm {coming.length - 5} buổi</Link>}
            </div>
          </div>
        </div>
      )}
      <EventDrawer e={open} onClose={() => setOpen(null)} />
    </Card>
  )
}
