import { Tabs } from 'antd'
import { useLocation, useNavigate } from 'react-router-dom'
import { lastSearch } from '../lib/listFilter'

/** Các trang cùng một mục menu, hiện thành tab ngay dưới tiêu đề (vd. Khóa đào tạo: danh sách, danh mục). Mỗi tab có địa chỉ riêng. */
export default function RouteTabs({ tabs, label }: { tabs: [label: string, path: string][]; label: string }) {
  const { pathname } = useLocation()
  const navigate = useNavigate()
  return (
    <Tabs className="bravo-route-tabs" aria-label={label} activeKey={pathname} onChange={(p) => navigate(p + (lastSearch.get(p) ?? ''))}
      items={tabs.map(([text, path]) => ({ key: path, label: text }))} />
  )
}
