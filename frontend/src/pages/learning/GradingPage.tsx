import { useState } from 'react'
import { App, Button, Card, Form, Input, InputNumber, Modal, Segmented, Space, Typography } from 'antd'
import DataTable from '../../components/DataTable'
import { DownloadOutlined } from '@ant-design/icons'
import { gradingFileUrl, useGrade, useGrading, type GradingFilter } from '../../api/learning'
import type { ApiError } from '../../api/http'
import type { GradingRow } from '../../api/types'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { fmtScore } from '../../lib/format'
import { pager } from '../../lib/listFilter'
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
    <>
      <PageHeader title="Chấm bài" />
      <Card>
      <FilterBar active={!!f.keyword} onClear={() => setF({ ...f, page: 1, keyword: undefined })}>
        <Segmented value={f.status ?? ''} onChange={(v) => setF({ ...f, page: 1, status: (v as string) || undefined })}
          options={[{ label: 'Chờ chấm', value: 'SUBMITTED' }, { label: 'Đã chấm', value: 'GRADED' }, { label: 'Tất cả', value: '' }]} />
        <SearchBox label="Tìm học viên" placeholder="Tên hoặc mã nhân viên" value={f.keyword} onSearch={(keyword) => setF({ ...f, page: 1, keyword })} />
      </FilterBar>
      <DataTable<GradingRow>
        rowKey="submissionId"
        size="middle"
        locale={{ emptyText: f.keyword ? 'Không có bài nộp phù hợp bộ lọc.' : f.status === 'SUBMITTED' ? 'Không có bài chờ chấm.' : 'Chưa có bài nộp nào.' }}
        loading={isFetching}
        dataSource={data?.items}
        scroll={{ x: 900 }}
        pagination={pager(f, data?.total, 'bài nộp', (page, pageSize) => setF({ ...f, page, pageSize }))}
        columns={[
          { title: 'Học viên', render: (_, r) => <>{r.fullName}
            <div className="bravo-sub">{r.employeeCode}{r.departmentName ? ` · ${r.departmentName}` : ''}</div></> },
          { title: 'Khóa / lớp', render: (_, r) => <>{r.courseCode} – {r.courseName}
            {r.classCode && <div className="bravo-sub">Lớp {r.classCode}</div>}</> },
          { title: 'Bài tập', render: (_, r) => <Space direction="vertical" size={0}><span>{r.activityTitle}</span>
            <a href={gradingFileUrl(r.submissionId)} target="_blank" rel="noreferrer"><DownloadOutlined aria-hidden /> {r.fileName}</a></Space> },
          { title: 'Nộp', width: 170, render: (_, r) => <>{fmtDateTime(r.submittedAt)}<div className="bravo-sub">Lần {r.submissionNo}</div></> },
          { title: 'Điểm', width: 80, align: 'right', render: (_, r) => fmtScore(r.score) },
          { title: 'Trạng thái', width: 190, render: (_, r) => <Space size={4}><LabelTag map={SUBMISSION_STATUS} code={r.status} />
            {r.isLate && <StatusTag tone="warning">Nộp muộn</StatusTag>}</Space> },
          { title: 'Thao tác', width: 100, align: 'right', fixed: 'right', render: (_, r) =>
            <Button size="small" onClick={() => setEditing(r)}>
              {r.status === 'SUBMITTED' ? 'Chấm' : 'Chấm lại'}</Button> },
        ]}
      />
      </Card>
      {editing && <GradeModal row={editing} onClose={() => setEditing(undefined)} />}
    </>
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
    <Modal open title={`${row.status === 'GRADED' ? 'Chấm lại' : 'Chấm'} bài của ${row.fullName}`} okText="Lưu điểm"
      onCancel={onClose} onOk={() => form.submit()} confirmLoading={grade.isPending} destroyOnHidden>
      <Space direction="vertical" style={{ width: '100%', marginBottom: 16 }}>
        <span>{row.activityTitle} · lần nộp {row.submissionNo}</span>
        <a href={gradingFileUrl(row.submissionId)} target="_blank" rel="noreferrer"><DownloadOutlined aria-hidden /> Mở bài làm: {row.fileName}</a>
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
