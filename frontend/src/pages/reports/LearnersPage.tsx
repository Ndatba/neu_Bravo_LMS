import { useState } from 'react'
import { Card, Select, Tooltip } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { Link, useParams } from 'react-router-dom'
import { useLearnerList, type LearnerFilter } from '../../api/reports'
import type { LearnerRow } from '../../api/types'
import { emptyTable } from '../../components/EmptyTable'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import { DepartmentSelect, PositionSelect } from '../../components/OrgSelects'
import PageHeader from '../../components/PageHeader'
import PeriodSelect from '../../components/PeriodSelect'
import { pager, useListFilter } from '../../lib/listFilter'
import ProfileView from './ProfileView'
import { periodText } from './shared'

/** QL-10 Hồ sơ đào tạo: danh sách nhân viên kèm số lượt học, bấm tên để mở hồ sơ (FR06-05). */
export default function LearnersPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<LearnerFilter>({ page: 1, pageSize: 20 })
  // Tên người không đưa lên URL
  const [q, setQ] = useState<string>()
  const { data, isFetching } = useLearnerList({ ...filter, q })
  const num = (title: string, dataIndex: keyof LearnerRow, width = 100) => ({ title, dataIndex, width, align: 'right' as const })
  const clearAll = () => { setQ(undefined); clear() }
  const columns: ColumnsType<LearnerRow> = [
    { title: 'Mã', dataIndex: 'employeeCode', width: 85 },
    {
      title: 'Nhân viên', width: 200,
      render: (_, u) => <><Link to={`/manage/profiles/${u.userId}`}>{u.fullName}</Link><div className="bravo-sub">{[u.departmentName, u.positionName].filter(Boolean).join(' · ')}</div></>,
    },
    num('Lượt học', 'total', 90),
    {
      title: 'Trạng thái học',
      children: [num('Chưa bắt đầu', 'notStarted', 120), num('Đang học', 'inProgress'), num('Hoàn thành', 'completed', 110), num('Đã chốt, chưa đạt', 'closed', 130)],
    },
    { title: 'Kết quả', children: [num('Đạt', 'passed', 80), num('Không đạt', 'failed', 100)] },
    {
      ...num('Quá hạn', 'overdue'),
      title: <Tooltip trigger={['hover', 'focus']} title="Lượt chưa bắt đầu hoặc đang học đã qua hạn; nằm trong hai cột đó, không cộng thêm vào tổng."><span tabIndex={0} className="bravo-hint">Quá hạn</span></Tooltip>,
      render: (v: number) => (v > 0 ? <span className="bravo-danger">{v}</span> : v),
    },
  ]
  return (
    <>
      <PageHeader title="Hồ sơ đào tạo" sub="Tổng hợp lượt ghi danh hợp lệ theo nhân viên (không tính đã rút, đã hủy); kỳ lọc theo ngày ghi danh." />
      <Card>
        <FilterBar active={active || !!q} onClear={clearAll}>
          <SearchBox label="Tìm nhân viên" placeholder="Tên, mã, tài khoản" value={q} onSearch={(v) => { setQ(v); patch({}) }} />
          <DepartmentSelect aria-label="Phòng ban" placeholder="Phòng ban" allowClear style={{ width: 200 }} value={filter.departmentId} onChange={(v) => patch({ departmentId: v })} />
          <PositionSelect aria-label="Chức danh" placeholder="Chức danh" allowClear style={{ width: 170 }} value={filter.positionId} onChange={(v) => patch({ positionId: v })} />
          <PeriodSelect from={filter.from} to={filter.to} onChange={(from, to) => patch({ from, to })} />
          <Select allowClear placeholder="Tất cả nhân viên" aria-label="Tình trạng học" style={{ width: 190 }} value={filter.has} onChange={(v) => patch({ has: v })}
            options={[{ value: 'ANY', label: 'Có lượt học' }, { value: 'NONE', label: 'Chưa có lượt học' }, { value: 'NOT_STARTED', label: 'Có lượt chưa bắt đầu' },
              { value: 'OVERDUE', label: 'Có lượt quá hạn' }, { value: 'PASSED', label: 'Có lượt đạt' }, { value: 'FAILED', label: 'Có lượt không đạt' }]} />
          <Select aria-label="Sắp xếp" style={{ width: 190 }} value={filter.sort ?? 'NAME'} onChange={(v) => patch({ sort: v === 'NAME' ? undefined : v })}
            options={[{ value: 'NAME', label: 'Sắp theo tên' }, { value: 'OVERDUE', label: 'Quá hạn nhiều nhất' }, { value: 'TOTAL', label: 'Nhiều lượt học nhất' }]} />
        </FilterBar>
        <div className="bravo-sub" style={{ marginBottom: 12 }}>
          {periodText(filter)}.{filter.has && filter.has !== 'NONE' && ' Danh sách chỉ gồm nhân viên có ít nhất một lượt phù hợp; các cột vẫn đếm mọi lượt hợp lệ của họ trong kỳ.'}
        </div>
        <DataTable rowKey="userId" size="middle" bordered loading={isFetching} columns={columns} dataSource={data?.items} scroll={{ x: 1100 }}
          locale={emptyTable(active || !!q, clearAll, 'Chưa có nhân viên nào.', 'Không có nhân viên phù hợp bộ lọc.')}
          pagination={pager(filter, data?.total, 'nhân viên', setPage)} />
      </Card>
    </>
  )
}

/** Hồ sơ của một nhân viên, mở từ danh sách hoặc từ chi tiết ghi danh. */
export function LearnerProfilePage() {
  const { userId } = useParams()
  return (
    <>
      <PageHeader title="Hồ sơ nhân viên" parents={[['Hồ sơ đào tạo', '/manage/profiles']]} />
      <ProfileView userId={Number(userId)} />
    </>
  )
}
