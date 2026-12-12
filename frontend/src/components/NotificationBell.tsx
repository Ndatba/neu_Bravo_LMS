import { Badge, Button, List, Popover, Space, Typography } from 'antd'
import { BellOutlined } from '@ant-design/icons'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMarkRead, useNotifications, useUnreadCount } from '../api/notifications'
import type { NotificationDto } from '../api/types'
import { fmtDateTime } from '../lib/time'

/** Chuông trên thanh tiêu đề: số chưa đọc (gọi lại 60 giây) và 8 thông báo mới nhất (FR01-05). */
export default function NotificationBell() {
  const [open, setOpen] = useState(false)
  const unread = useUnreadCount(true)
  const list = useNotifications({ page: 1, pageSize: 8 }, open)
  const mark = useMarkRead()

  const openItem = (n: NotificationDto) => {
    if (!n.isRead) mark.one.mutate(n.notificationId)
    setOpen(false)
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
        <Typography.Paragraph type="secondary" style={{ margin: '16px 0', textAlign: 'center' }}>Chưa có thông báo.</Typography.Paragraph>
      ) : (
        <List
          loading={list.isLoading}
          dataSource={list.data?.items}
          style={{ maxHeight: 400, overflow: 'auto' }}
          renderItem={(n) => <NotificationRow n={n} onOpen={openItem} compact />}
        />
      )}
      <Link to="/notifications" onClick={() => setOpen(false)} style={{ display: 'block', textAlign: 'center', paddingTop: 12 }}>Xem tất cả</Link>
    </div>
  )

  return (
    <Popover trigger="click" placement="bottomRight" open={open} onOpenChange={setOpen} content={content} arrow={false}>
      <Badge count={unread.data?.count ?? 0} size="small" overflowCount={99} offset={[-8, 8]}>
        <Button type="text" aria-label="Thông báo" icon={<BellOutlined />} />
      </Badge>
    </Popover>
  )
}

/** Một thông báo. Cả dòng bấm được nhưng phần nhận focus là liên kết thật để dùng được bàn phím. */
export function NotificationRow({ n, onOpen, compact }: { n: NotificationDto; onOpen: (n: NotificationDto) => void; compact?: boolean }) {
  const style = { color: 'inherit', fontWeight: n.isRead ? 400 : 600 }
  return (
    <List.Item className="bravo-row-link bravo-notification" style={{ background: n.isRead ? undefined : 'var(--bravo-primary-subtle)' }}>
      <span className="bravo-dot" style={{ visibility: n.isRead ? 'hidden' : 'visible' }} aria-hidden />
      <div style={{ flex: 1, minWidth: 0 }}>
        {n.link
          ? <Link className="bravo-stretch" to={n.link} style={style} onClick={() => onOpen(n)}>{n.title}</Link>
          : n.isRead ? <span style={style}>{n.title}</span>
            : <a className="bravo-stretch" href="#da-doc" style={style} onClick={(e) => { e.preventDefault(); onOpen(n) }}>{n.title}</a>}
        {!n.isRead && <span className="bravo-sr-only"> (chưa đọc)</span>}
        {n.content && <div className={compact ? 'bravo-clamp-2' : undefined} style={{ color: 'var(--bravo-text-secondary)', fontSize: 13 }}>{n.content}</div>}
        <div className="bravo-sub">{fmtDateTime(n.createdAt)}</div>
      </div>
    </List.Item>
  )
}
