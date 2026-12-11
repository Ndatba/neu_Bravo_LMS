import { Badge, Button, Empty, List, Popover, Space, Typography } from 'antd'
import { BellOutlined } from '@ant-design/icons'
import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useMarkRead, useNotifications, useUnreadCount } from '../api/notifications'
import type { NotificationDto } from '../api/types'
import { fmtDateTime } from '../lib/time'

/** Chuông trên thanh tiêu đề: số chưa đọc (gọi lại 60 giây) và 8 thông báo mới nhất (FR01-05). */
export default function NotificationBell() {
  const [open, setOpen] = useState(false)
  const navigate = useNavigate()
  const unread = useUnreadCount(true)
  const list = useNotifications({ page: 1, pageSize: 8 }, open)
  const mark = useMarkRead()

  const openItem = (n: NotificationDto) => {
    if (!n.isRead) mark.one.mutate(n.notificationId)
    setOpen(false)
    if (n.link) navigate(n.link)
  }

  const content = (
    <div style={{ width: 360, maxWidth: '80vw' }}>
      <Space style={{ width: '100%', justifyContent: 'space-between', marginBottom: 8 }}>
        <Typography.Text strong>Thông báo</Typography.Text>
        <Button size="small" type="link" disabled={!unread.data?.count} onClick={() => mark.all.mutate()}>
          Đánh dấu đã đọc tất cả
        </Button>
      </Space>
      {list.data?.items.length === 0 ? (
        <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="Chưa có thông báo" />
      ) : (
        <List
          loading={list.isLoading}
          dataSource={list.data?.items}
          style={{ maxHeight: 400, overflow: 'auto' }}
          renderItem={(n) => <NotificationRow n={n} onOpen={openItem} compact />}
        />
      )}
      <Button block type="link" onClick={() => { setOpen(false); navigate('/notifications') }}>Xem tất cả</Button>
    </div>
  )

  return (
    <Popover trigger="click" placement="bottomRight" open={open} onOpenChange={setOpen} content={content} arrow={false}>
      <Badge count={unread.data?.count ?? 0} size="small" overflowCount={99}>
        <Button type="text" aria-label="Thông báo" icon={<BellOutlined />} />
      </Badge>
    </Popover>
  )
}

export function NotificationRow({ n, onOpen, compact }: { n: NotificationDto; onOpen: (n: NotificationDto) => void; compact?: boolean }) {
  return (
    <List.Item
      onClick={() => onOpen(n)}
      style={{ cursor: 'pointer', padding: '8px 4px', background: n.isRead ? undefined : 'rgba(200, 16, 46, 0.04)' }}
    >
      <List.Item.Meta
        avatar={<Badge dot={!n.isRead} offset={[-2, 6]}><span style={{ display: 'inline-block', width: 4 }} /></Badge>}
        title={<Typography.Text strong={!n.isRead}>{n.title}</Typography.Text>}
        description={
          <>
            {n.content && (
              <Typography.Paragraph type="secondary" ellipsis={compact ? { rows: 2 } : false} style={{ marginBottom: 2 }}>
                {n.content}
              </Typography.Paragraph>
            )}
            <Typography.Text type="secondary" style={{ fontSize: 12 }}>{fmtDateTime(n.createdAt)}</Typography.Text>
          </>
        }
      />
    </List.Item>
  )
}
