import { CalendarOutlined, FileTextOutlined, FormOutlined, PlayCircleOutlined, QuestionCircleOutlined } from '@ant-design/icons'

export default function ActivityIcon({ type }: { type: string }) {
  switch (type) {
    case 'VIDEO': return <PlayCircleOutlined />
    case 'DOCUMENT': return <FileTextOutlined />
    case 'QUIZ': return <QuestionCircleOutlined />
    case 'ASSIGNMENT': return <FormOutlined />
    case 'SESSION': return <CalendarOutlined />
    default: return null
  }
}
