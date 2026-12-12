import PageHeader from '../../components/PageHeader'
import ProfileView from './ProfileView'

/** /my/profile — hồ sơ đào tạo của chính mình (FR06-05). */
export default function MyProfilePage() {
  return (
    <>
      <PageHeader title="Hồ sơ đào tạo" />
      <ProfileView />
    </>
  )
}
