import { Navigate } from 'react-router-dom'
import { useActiveRole } from '../../auth/activeRole'
import PageHeader from '../../components/PageHeader'
import RouteTabs from '../../components/RouteTabs'
import { CLASS_TABS } from '../../lib/sections'
import ScheduleCard from './ScheduleCard'

/** Lịch đào tạo của QLĐT: buổi học của mọi lớp. Lịch học của NV và lịch giảng dạy của GV nằm ở trang Tổng quan. */
export default function SchedulePage() {
  return (
    <>
      <PageHeader title="Lịch đào tạo" />
      <RouteTabs label="Lớp đào tạo" tabs={CLASS_TABS} />
      <ScheduleCard mode="manage" />
    </>
  )
}

/** Liên kết trong thông báo (/schedule) và liên kết cũ: QLĐT mở Lịch đào tạo, NV và GV mở phần lịch ở Tổng quan. */
export function ScheduleRedirect() {
  return <Navigate to={useActiveRole() === 'TM' ? '/manage/schedule' : '/#lich'} replace />
}
