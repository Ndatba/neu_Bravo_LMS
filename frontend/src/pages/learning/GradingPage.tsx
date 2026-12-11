import { useState } from 'react'
import { App, Button, Card, Form, Input, InputNumber, Modal, Segmented, Space, Table, Tag, Typography } from 'antd'
import { DownloadOutlined } from '@ant-design/icons'
import { gradingFileUrl, useGrade, useGrading, type GradingFilter } from '../../api/learning'
import type { ApiError } from '../../api/http'
import type { GradingRow } from '../../api/types'
import { LabelTag } from '../../components/StatusTag'
import { SUBMISSION_STATUS } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'

/**
 * Chấm bài tập (FR04-13): danh sách bài nộp thuộc khóa GV phụ trách nội dung hoặc lớp GV dạy; chờ chấm đứng trước.
 * Nhập điểm 0–100 và nhận xét; chấm lại được (ghi nhật ký).
 */
export default function GradingPage() {
  const [f, setF] = useState<GradingFilter>({ page: 1, pageSize: 20, status: 'SUBMITTED' })
  const { data, isFetching } = useGrading(f)
  const [editing, setEditing] = useState<GradingRow>()

  return (
    <Card title="Chấm bài tập">
      <Space wrap style={{ marginBottom: 16 }}>
        <Segmented value={f.status ?? ''} onChange={(v) => setF({ ...f, page: 1, status: (v as string) || undefined })}
          options={[{ label: 'Chờ chấm', value: 'SUBMITTED' }, { label: 'Đã chấm', value: 'GRADED' }, { label: 'Tất cả', value: '' }]} />
        <Input.Search allowClear placeholder="Tên hoặc mã nhân viên" style={{ width: 240 }}
          onSearch={(v) => setF({ ...f, page: 1, keyword: v || undefined })} />
      </Space>
      <Table<GradingRow>
        rowKey="submissionId"
        loading={isFetching}
        dataSource={data?.items}
        scroll={{ x: 900 }}
        pagination={{ current: f.page, pageSize: f.pageSize, total: data?.total, showSizeChanger: true,
          onChange: (page, pageSize) => setF({ ...f, page, pageSize }) }}
        columns={[
          { title: 'Học viên', render: (_, r) => <Space direction="vertical" size={0}><strong>{r.fullName}</strong>
            <Typography.Text type="secondary">{r.employeeCode}{r.departmentName ? ` · ${r.departmentName}` : ''}</Typography.Text></Space> },
          { title: 'Khóa / lớp', render: (_, r) => <Space direction="vertical" size={0}><span>{r.courseCode} – {r.courseName}</span>
            {r.classCode && <Typography.Text type="secondary">Lớp {r.classCode}</Typography.Text>}</Space> },
          { title: 'Bài tập', render: (_, r) => <Space direction="vertical" size={0}><span>{r.activityTitle}</span>
            <a href={gradingFileUrl(r.submissionId)} target="_blank" rel="noreferrer"><DownloadOutlined /> {r.fileName}</a></Space> },
          { title: 'Nộp', width: 170, render: (_, r) => <Space direction="vertical" size={0}><span>Lần {r.submissionNo} · {fmtDateTime(r.submittedAt)}</span>
            {r.isLate && <Tag color="orange">Nộp muộn</Tag>}</Space> },
          { title: 'Trạng thái', width: 110, render: (_, r) => <LabelTag map={SUBMISSION_STATUS} code={r.status} /> },
          { title: 'Điểm', width: 90, render: (_, r) => r.score == null ? '—'
            : <Typography.Text type={r.score >= (r.passScore ?? 0) ? 'success' : 'warning'} strong>{r.score}</Typography.Text> },
          { title: '', width: 90, fixed: 'right', render: (_, r) =>
            <Button size="small" type={r.status === 'SUBMITTED' ? 'primary' : 'default'} onClick={() => setEditing(r)}>
              {r.status === 'SUBMITTED' ? 'Chấm' : 'Chấm lại'}</Button> },
        ]}
      />
      {editing && <GradeModal row={editing} onClose={() => setEditing(undefined)} />}
    </Card>
  )
}

function GradeModal({ row, onClose }: { row: GradingRow; onClose: () => void }) {
  const [form] = Form.useForm<{ score: number; feedback?: string }>()
  const grade = useGrade()
  const { message } = App.useApp()
  const save = (v: { score: number; feedback?: string }) =>
    grade.mutate({ id: row.submissionId, score: v.score, feedback: v.feedback }, {
      onSuccess: () => { message.success('Đã lưu điểm'); onClose() },
      onError: (e) => message.error((e as ApiError).message),
    })
  return (
    <Modal open title={`${row.status === 'GRADED' ? 'Chấm lại' : 'Chấm'} bài của ${row.fullName}`} okText="Lưu điểm" cancelText="Hủy"
      onCancel={onClose} onOk={() => form.submit()} confirmLoading={grade.isPending} destroyOnClose>
      <Space direction="vertical" style={{ width: '100%', marginBottom: 12 }}>
        <span>{row.activityTitle} · lần nộp {row.submissionNo}</span>
        <a href={gradingFileUrl(row.submissionId)} target="_blank" rel="noreferrer"><DownloadOutlined /> Mở bài làm: {row.fileName}</a>
        <Typography.Text type="secondary">Điểm đạt {row.passScore ?? 0}/100.
          {row.status === 'GRADED' && ' Chấm lại sẽ được ghi vào nhật ký thao tác.'}</Typography.Text>
      </Space>
      <Form form={form} layout="vertical" onFinish={save}
        initialValues={{ score: row.score ?? undefined, feedback: row.feedback ?? undefined }}>
        <Form.Item name="score" label="Điểm (0–100)" rules={[{ required: true, message: 'Nhập điểm' },
          { type: 'number', min: 0, max: 100, message: 'Điểm trong thang 0–100' }]}>
          <InputNumber min={0} max={100} step={0.5} style={{ width: 160 }} autoFocus />
        </Form.Item>
        <Form.Item name="feedback" label="Nhận xét" rules={[{ max: 2000 }]}>
          <Input.TextArea rows={4} showCount maxLength={2000} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
