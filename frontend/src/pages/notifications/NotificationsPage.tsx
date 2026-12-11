import { Button, Card, List, Segmented, Space } from 'antd'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useMarkRead, useNotifications } from '../../api/notifications'
import type { NotificationDto } from '../../api/types'
import { NotificationRow } from '../../components/NotificationBell'

/** Danh sách thông báo đầy đủ (FR01-05): lọc chưa đọc, đánh dấu đã đọc, mở tài nguyên liên quan. */
export default function NotificationsPage() {
  const [unreadOnly, setUnreadOnly] = useState(false)
  const [page, setPage] = useState(1)
  const { data, isLoading } = useNotifications({ page, pageSize: 20, unreadOnly })
  const mark = useMarkRead()
  const navigate = useNavigate()

  const open = (n: NotificationDto) => {
    if (!n.isRead) mark.one.mutate(n.notificationId)
    if (n.link) navigate(n.link)
  }

  return (
    <Card
      title={`Thông báo${data?.unreadCount ? ` (${data.unreadCount} chưa đọc)` : ''}`}
      extra={
        <Space wrap>
          <Segmented
            value={unreadOnly ? 'unread' : 'all'}
            onChange={(v) => { setUnreadOnly(v === 'unread'); setPage(1) }}
            options={[{ value: 'all', label: 'Tất cả' }, { value: 'unread', label: 'Chưa đọc' }]}
          />
          <Button disabled={!data?.unreadCount} loading={mark.all.isPending} onClick={() => mark.all.mutate()}>
            Đánh dấu đã đọc tất cả
          </Button>
        </Space>
      }
    >
      <List
        loading={isLoading}
        dataSource={data?.items}
        locale={{ emptyText: unreadOnly ? 'Không có thông báo chưa đọc' : 'Chưa có thông báo' }}
        renderItem={(n) => <NotificationRow n={n} onOpen={open} />}
        pagination={data && data.total > 20 ? { current: page, total: data.total, pageSize: 20, onChange: setPage } : false}
      />
    </Card>
  )
}
