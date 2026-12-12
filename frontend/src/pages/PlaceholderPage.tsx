import { Result } from 'antd'
import { ToolOutlined } from '@ant-design/icons'

/** Trang chờ cho mục menu chưa có trang. */
export default function PlaceholderPage({ title }: { title: string }) {
  return (
    <Result
      icon={<ToolOutlined />}
      title={title}
      subTitle="Chức năng chưa có trong phiên bản này."
    />
  )
}
