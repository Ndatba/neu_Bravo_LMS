import { useState, type ReactNode } from 'react'
import { Alert, App, Button, Form, Input, List, Modal } from 'antd'
import { useActiveRole } from '../../auth/activeRole'
import { useCheckVersion, useWorkflow } from '../../api/courses'
import { ApiError } from '../../api/http'
import type { ContentIssue, VersionOutline } from '../../api/types'

/**
 * Thanh thao tác AD01 trên trình soạn: kiểm tra, gửi duyệt (Nháp), yêu cầu chỉnh sửa / xuất bản (QLĐT, Chờ duyệt);
 * QLĐT đăng ngay được từ Nháp.
 * Lỗi cấu hình hiển thị thành danh sách; bấm một lỗi để mở đúng hoạt động. `children` đặt các nút vào tiêu đề trang.
 */
export default function ReviewActions({ outline, onSelectActivity, children }: {
  outline: VersionOutline
  onSelectActivity: (activityId: number) => void
  children: (buttons: ReactNode) => ReactNode
}) {
  const role = useActiveRole()
  const isTm = role === 'TM'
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
      if (r.valid) message.success(isTm ? 'Nội dung hợp lệ, có thể đăng.' : 'Nội dung hợp lệ, có thể gửi duyệt.')
    },
  })

  const submit = () => modal.confirm({
    title: 'Gửi phiên bản này để kiểm duyệt?',
    content: 'Trong thời gian chờ duyệt, nội dung không sửa được. QLĐT sẽ nhận thông báo.',
    okText: 'Gửi duyệt',
    onOk: () => flow.submit.mutateAsync(vid)
      .then(() => { setIssues(null); message.success('Đã gửi duyệt') })
      .catch(showIssues),
  })

  const publishNow = () => modal.confirm({
    title: 'Đăng ngay phiên bản này?',
    content: 'Phiên bản được xuất bản luôn, không qua bước chờ duyệt, và sau đó không sửa được nữa. Bản đang xuất bản (nếu có) chuyển sang Lưu trữ; người đang học bản cũ vẫn học tiếp. Giảng viên phụ trách nhận thông báo.',
    okText: 'Đăng ngay',
    onOk: () => flow.publishNow.mutateAsync(vid)
      .then(() => { setIssues(null); message.success('Đã xuất bản phiên bản') })
      .catch(showIssues),
  })

  return (
    <>
      {children(<>
        {outline.status === 'DRAFT' && (
          <>
            <Button loading={check.isPending} onClick={runCheck}>Kiểm tra nội dung</Button>
            <Button type={isTm ? 'default' : 'primary'} loading={flow.submit.isPending} onClick={submit}>Gửi duyệt</Button>
            {isTm && <Button type="primary" loading={flow.publishNow.isPending} onClick={publishNow}>Đăng ngay</Button>}
          </>
        )}
        {outline.status === 'PENDING' && isTm && (
          <>
            <Button onClick={() => setDecision('return')}>Yêu cầu chỉnh sửa</Button>
            <Button type="primary" onClick={() => setDecision('publish')}>Xuất bản</Button>
          </>
        )}
      </>)}

      {issues && issues.length > 0 && (
        <Alert
          type="error" showIcon closable onClose={() => setIssues(null)}
          message={`Chưa đủ điều kiện ${isTm ? 'xuất bản' : 'gửi duyệt'} – ${issues.length} lỗi cần sửa`}
          description={
            <List size="small" dataSource={issues} split={false}
              renderItem={(i) => (
                <List.Item style={{ padding: '2px 0' }}>
                  {i.activityId
                    ? <Button type="link" className="bravo-inline-link" onClick={() => onSelectActivity(i.activityId!)}>{i.message}</Button>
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
      okText={isReturn ? 'Trả về' : 'Xuất bản'} confirmLoading={saving} destroyOnHidden>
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
