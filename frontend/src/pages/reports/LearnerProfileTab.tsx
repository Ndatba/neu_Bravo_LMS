import { useState } from 'react'
import { Card, Select } from 'antd'
import { useLearners } from '../../api/training'
import ProfileView from './ProfileView'

/** QLĐT tra cứu hồ sơ đào tạo của một nhân viên (FR06-05). */
export default function LearnerProfileTab() {
  const [search, setSearch] = useState('')
  const [userId, setUserId] = useState<number>()
  const { data = [], isFetching } = useLearners(search, true)
  return (
    <div className="bravo-stack">
      <Select showSearch allowClear filterOption={false} loading={isFetching} aria-label="Nhân viên" style={{ width: '100%', maxWidth: 420 }}
        placeholder="Tìm nhân viên theo tên, mã, tên đăng nhập" value={userId}
        onSearch={setSearch} onChange={setUserId}
        options={data.map((u) => ({ value: u.userId, label: `${u.fullName} (${u.username})${u.departmentName ? ` – ${u.departmentName}` : ''}` }))} />
      {userId ? <ProfileView userId={userId} /> : <Card><div className="bravo-sub">Chọn nhân viên để xem hồ sơ đào tạo.</div></Card>}
    </div>
  )
}
