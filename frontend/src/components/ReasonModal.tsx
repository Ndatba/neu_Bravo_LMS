import { Alert, Form, Input, Modal } from 'antd'

/** Hộp nhập lý do bắt buộc (hủy lớp, hủy buổi, rút học, hủy đợt giao…) — lý do được ghi AuditLogs. */
export default function ReasonModal({ title, okText, warning, danger, loading, onClose, onSubmit }: {
  title: string
  okText: string
  warning?: string
  danger?: boolean
  loading: boolean
  onClose: () => void
  onSubmit: (reason: string, close: () => void) => void
}) {
  const [form] = Form.useForm<{ reason: string }>()
  return (
    <Modal open title={title} okText={okText} cancelText="Đóng" onOk={form.submit} confirmLoading={loading}
      okButtonProps={{ danger }} onCancel={onClose} destroyOnHidden>
      {warning && <Alert type="warning" showIcon style={{ marginBottom: 12 }} message={warning} />}
      <Form form={form} layout="vertical" onFinish={(v) => onSubmit(v.reason.trim(), onClose)}>
        <Form.Item name="reason" label="Lý do" rules={[{ required: true, whitespace: true, message: 'Nhập lý do' }]}>
          <Input.TextArea rows={3} maxLength={1000} showCount autoFocus />
        </Form.Item>
      </Form>
    </Modal>
  )
}
