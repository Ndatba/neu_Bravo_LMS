import { Result } from 'antd'
import { ToolOutlined } from '@ant-design/icons'

/** Trang chờ cho chức năng chưa làm; ghi rõ sprint dự kiến. */
export default function PlaceholderPage({ title, sprint }: { title: string; sprint?: string }) {
  return (
    <Result
      icon={<ToolOutlined />}
      title={title}
      subTitle={sprint ? `Chức năng sẽ được xây dựng ở sprint ${sprint}.` : 'Chức năng đang được xây dựng.'}
    />
  )
}
