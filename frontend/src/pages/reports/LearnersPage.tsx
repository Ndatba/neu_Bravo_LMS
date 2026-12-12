import { useState } from 'react'
import { Card, DatePicker, Select, Table } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { Link, useParams } from 'react-router-dom'
import { useLearnerList, type LearnerFilter } from '../../api/reports'
import type { LearnerRow } from '../../api/types'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import { DepartmentSelect, PositionSelect } from '../../components/OrgSelects'
import PageHeader from '../../components/PageHeader'
import { pager, useListFilter } from '../../lib/listFilter'
import dayjs from '../../lib/time'
import ProfileView from './ProfileView'

/** QL-10 Hồ sơ đào tạo: danh sách nhân viên kèm số lượt học, bấm tên để mở hồ sơ (FR06-05). */
export default function LearnersPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<LearnerFilter>({ page: 1, pageSize: 20 })
  // Tên người không đưa lên URL
  const [q, setQ] = useState<string>()
  const { data, isFetching } = useLearnerList({ ...filter, q })
  const num = (title: string, dataIndex: keyof LearnerRow, width = 100) => ({ title, dataIndex, width, align: 'right' as const })
  const columns: ColumnsType<LearnerRow> = [
    { title: 'Mã', dataIndex: 'employeeCode', width: 100 },
    {
      title: 'Nhân viên',
      render: (_, u) => <><Link to={`/manage/profiles/${u.userId}`}>{u.fullName}</Link><div className="bravo-sub">{[u.departmentName, u.positionName].filter(Boolean).join(' · ')}</div></>,
    },
    num('Lượt học', 'total'), num('Đang học', 'inProgress'), num('Hoàn thành', 'completed', 110), num('Đạt', 'passed', 80), num('Không đạt', 'failed'),
    { ...num('Quá hạn', 'overdue'), render: (v: number) => (v > 0 ? <span className="bravo-danger">{v}</span> : v) },
  ]
  return (
    <>
      <PageHeader title="Hồ sơ đào tạo" sub="Số lượt ghi danh hợp lệ theo ngày ghi danh, không tính ghi danh đã rút hoặc hủy." />
      <Card>
        <FilterBar active={active || !!q} onClear={() => { setQ(undefined); clear() }}>
          <SearchBox label="Tìm nhân viên" placeholder="Tên, mã, tài khoản" value={q} onSearch={(v) => { setQ(v); patch({}) }} />
          <DepartmentSelect aria-label="Phòng ban" placeholder="Phòng ban" allowClear style={{ width: 220 }} value={filter.departmentId} onChange={(v) => patch({ departmentId: v })} />
          <PositionSelect aria-label="Chức danh" placeholder="Chức danh" allowClear style={{ width: 180 }} value={filter.positionId} onChange={(v) => patch({ positionId: v })} />
          <DatePicker.RangePicker format="DD/MM/YYYY" aria-label="Kỳ ghi danh" placeholder={['Ghi danh từ', 'đến ngày']}
            value={filter.from && filter.to ? [dayjs(filter.from), dayjs(filter.to)] : null}
            onChange={(d) => patch({ from: d?.[0]?.format('YYYY-MM-DD'), to: d?.[1]?.format('YYYY-MM-DD') })} />
          <Select allowClear placeholder="Kết quả" aria-label="Kết quả" style={{ width: 170 }} value={filter.has} onChange={(v) => patch({ has: v })}
            options={[{ value: 'PASSED', label: 'Có lượt đạt' }, { value: 'FAILED', label: 'Có lượt không đạt' }, { value: 'OVERDUE', label: 'Đang quá hạn' }]} />
        </FilterBar>
        <Table rowKey="userId" size="middle" loading={isFetching} columns={columns} dataSource={data?.items} scroll={{ x: 900 }}
          locale={{ emptyText: 'Không có nhân viên phù hợp bộ lọc.' }}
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
