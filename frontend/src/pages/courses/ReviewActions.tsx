import { useState } from 'react'
import { Alert, App, Button, Form, Input, List, Modal, Space, Tag, Typography } from 'antd'
import { CheckCircleOutlined, RollbackOutlined, SafetyCertificateOutlined, SendOutlined } from '@ant-design/icons'
import { useMe } from '../../api/auth'
import { useCheckVersion, useWorkflow } from '../../api/courses'
import { ApiError } from '../../api/http'
import type { ContentIssue, VersionOutline } from '../../api/types'
import { hasAnyRole } from '../../auth/roles'

/**
 * Thanh thao tác AD01 trên trình soạn: kiểm tra, gửi duyệt (Nháp), yêu cầu chỉnh sửa / xuất bản (QLĐT, Chờ duyệt).
 * Lỗi cấu hình hiển thị thành danh sách; bấm một lỗi để mở đúng hoạt động.
 */
export default function ReviewActions({ outline, onSelectActivity }: {
  outline: VersionOutline
  onSelectActivity: (activityId: number) => void
}) {
  const { data: me } = useMe()
  const isTm = hasAnyRole(me?.roles, ['TM'])
  const check = useCheckVersion()
  const flow = useWorkflow(outline.courseId)
  const { message, modal } = App.useApp()
  const [issues, setIssues] = useState<ContentIssue[] | null>(null)
  const [decision, setDecision] = useState<'return' | 'publish' | null>(null)
  const vid = outline.courseVersionId

  const showIssues = (e: unknown) => {
    if (e instanceof ApiError && e.problem.issues) setIssues(e.problem.issues as ContentIssue[])
    else message.error((e as Error).message)
  }

  const runCheck = () => check.mutate(vid, {
    onSuccess: (r) => {
      setIssues(r.issues)
      if (r.valid) message.success('Nội dung hợp lệ, có thể gửi duyệt.')
    },
  })

  const submit = () => modal.confirm({
    title: 'Gửi phiên bản này để kiểm duyệt?',
    content: 'Trong thời gian chờ duyệt, nội dung không sửa được. QLĐT sẽ nhận thông báo.',
    okText: 'Gửi duyệt', cancelText: 'Hủy',
    onOk: () => flow.submit.mutateAsync(vid)
      .then(() => { setIssues(null); message.success('Đã gửi duyệt') })
      .catch(showIssues),
  })

  return (
    <>
      <Space wrap>
        {outline.status === 'DRAFT' && (
          <>
            <Button icon={<SafetyCertificateOutlined />} loading={check.isPending} onClick={runCheck}>Kiểm tra nội dung</Button>
            <Button type="primary" icon={<SendOutlined />} loading={flow.submit.isPending} onClick={submit}>Gửi duyệt</Button>
          </>
        )}
        {outline.status === 'PENDING' && isTm && (
          <>
            <Button icon={<RollbackOutlined />} onClick={() => setDecision('return')}>Yêu cầu chỉnh sửa</Button>
            <Button type="primary" icon={<CheckCircleOutlined />} onClick={() => setDecision('publish')}>Xuất bản</Button>
          </>
        )}
        {outline.status === 'PENDING' && !isTm && <Tag color="warning">Đang chờ Quản lý đào tạo duyệt</Tag>}
      </Space>

      {issues && issues.length > 0 && (
        <Alert
          style={{ marginTop: 12 }} type="error" showIcon closable onClose={() => setIssues(null)}
          message={`Chưa đủ điều kiện gửi duyệt — ${issues.length} lỗi cần sửa`}
          description={
            <List size="small" dataSource={issues} split={false}
              renderItem={(i) => (
                <List.Item style={{ padding: '2px 0' }}>
                  {i.activityId
                    ? <Typography.Link onClick={() => onSelectActivity(i.activityId!)}>{i.message}</Typography.Link>
                    : i.message}
                </List.Item>
              )} />
          }
        />
      )}

      {decision && (
        <DecisionModal
          kind={decision}
          saving={flow.returnToDraft.isPending || flow.publish.isPending}
          onCancel={() => setDecision(null)}
          onOk={(note) => {
            const done = () => { setDecision(null); setIssues(null) }
            if (decision === 'return') {
              flow.returnToDraft.mutate({ vid, note: note! }, { onSuccess: () => { done(); message.success('Đã trả về giảng viên') } })
            } else {
              flow.publish.mutateAsync({ vid, note })
                .then(() => { done(); message.success('Đã xuất bản phiên bản') })
                .catch((e) => { setDecision(null); showIssues(e) })
            }
          }}
        />
      )}
    </>
  )
}

function DecisionModal({ kind, saving, onOk, onCancel }: {
  kind: 'return' | 'publish'
  saving: boolean
  onOk: (note?: string) => void
  onCancel: () => void
}) {
  const [form] = Form.useForm<{ note?: string }>()
  const isReturn = kind === 'return'
  return (
    <Modal open title={isReturn ? 'Yêu cầu giảng viên chỉnh sửa' : 'Xác nhận xuất bản'} onCancel={onCancel} onOk={form.submit}
      okText={isReturn ? 'Trả về' : 'Xuất bản'} cancelText="Hủy" confirmLoading={saving} destroyOnClose>
      {!isReturn && (
        <Alert type="info" showIcon style={{ marginBottom: 12 }}
          message="Sau khi xuất bản, phiên bản không sửa được nữa. Nếu khóa đang có bản xuất bản cũ, bản cũ chuyển sang Lưu trữ; người đang học bản cũ vẫn học tiếp bản cũ." />
      )}
      <Form form={form} layout="vertical" onFinish={(v) => onOk(v.note?.trim() || undefined)}>
        <Form.Item name="note" label={isReturn ? 'Nội dung cần chỉnh sửa' : 'Ghi chú (không bắt buộc)'}
          rules={isReturn ? [{ required: true, whitespace: true, message: 'Nhập nội dung cần chỉnh sửa' }] : undefined}>
          <Input.TextArea rows={4} maxLength={1000} showCount autoFocus />
        </Form.Item>
      </Form>
    </Modal>
  )
}
