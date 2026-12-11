import { Card } from 'antd'
import ProfileView from './ProfileView'

/** /my/profile — hồ sơ đào tạo của chính mình (FR06-05). */
export default function MyProfilePage() {
  return (
    <Card title="Hồ sơ đào tạo">
      <ProfileView />
    </Card>
  )
}
