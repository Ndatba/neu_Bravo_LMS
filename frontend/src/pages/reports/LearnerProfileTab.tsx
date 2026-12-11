import { useState } from 'react'
import { Empty, Select, Space } from 'antd'
import { useLearners } from '../../api/training'
import ProfileView from './ProfileView'

/** QLĐT tra cứu hồ sơ đào tạo của một nhân viên (FR06-05). */
export default function LearnerProfileTab() {
  const [search, setSearch] = useState('')
  const [userId, setUserId] = useState<number>()
  const { data = [], isFetching } = useLearners(search, true)
  return (
    <Space direction="vertical" size={16} style={{ width: '100%' }}>
      <Select showSearch allowClear filterOption={false} loading={isFetching} style={{ width: 420 }}
        placeholder="Tìm nhân viên theo tên, mã, tên đăng nhập" value={userId}
        onSearch={setSearch} onChange={setUserId}
        options={data.map((u) => ({ value: u.userId, label: `${u.fullName} (${u.username}) — ${u.departmentName ?? ''}` }))} />
      {userId ? <ProfileView userId={userId} /> : <Empty description="Chọn nhân viên để xem hồ sơ đào tạo" />}
    </Space>
  )
}
