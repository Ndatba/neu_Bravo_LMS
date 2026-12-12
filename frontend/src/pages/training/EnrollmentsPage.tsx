import { Button, Card } from 'antd'
import { PlusOutlined } from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'
import PageHeader from '../../components/PageHeader'
import EnrollmentTable from './EnrollmentTable'

/** QL-08 Quản lý ghi danh: mọi ghi danh tự học và học theo lớp (FR03-10). Giao bổ sung đi qua Triển khai đào tạo. */
export default function EnrollmentsPage() {
  const navigate = useNavigate()
  return (
    <>
      <PageHeader title="Quản lý ghi danh" actions={<Button type="primary" icon={<PlusOutlined />} onClick={() => navigate('/manage/assign/new')}>Giao học</Button>} />
      <Card><EnrollmentTable canManage full /></Card>
    </>
  )
}
