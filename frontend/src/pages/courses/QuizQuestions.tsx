import { useEffect, useState } from 'react'
import {
  Alert, App, Button, Card, Checkbox, Form, Input, List, Modal, Popconfirm, Radio, Segmented, Select, Space, Typography,
} from 'antd'
import EmptyState from '../../components/EmptyState'
import {
  ArrowDownOutlined, ArrowUpOutlined, CheckOutlined, CopyOutlined, DeleteOutlined, EditOutlined, MinusCircleOutlined, PlusOutlined,
} from '@ant-design/icons'
import { useQuestionMutations, useQuestions, useQuizSources } from '../../api/courses'
import type { QuestionDto, SaveQuestionRequest } from '../../api/types'
import StatusTag from '../../components/StatusTag'
import { QUESTION_TYPES, VERSION_STATUS } from '../../lib/labels'

interface Props {
  activityId: number
  versionId: number
  readOnly: boolean
}

/** Soạn câu hỏi của một quiz (FR04-08): một/nhiều đáp án, đúng/sai; sao chép từ quiz khác. */
export default function QuizQuestions({ activityId, versionId, readOnly }: Props) {
  const { data, isLoading } = useQuestions(activityId)
  const ops = useQuestionMutations(activityId, versionId)
  const [editing, setEditing] = useState<QuestionDto | 'new'>()
  const [copying, setCopying] = useState(false)
  const questions = data ?? []

  return (
    <Card
      size="small"
      style={{ marginTop: 16 }}
      title={`Câu hỏi (${questions.length})`}
      extra={!readOnly && (
        <Space wrap>
          <Button size="small" icon={<CopyOutlined />} onClick={() => setCopying(true)}>Sao chép từ quiz khác</Button>
          <Button size="small" icon={<PlusOutlined />} onClick={() => setEditing('new')}>Thêm câu hỏi</Button>
        </Space>
      )}
    >
      <Typography.Paragraph type="secondary">
        Khi làm bài, thứ tự câu luôn được xáo trộn; mọi câu cùng trọng số; lấy điểm cao nhất trong các lần làm.
      </Typography.Paragraph>
      {questions.length === 0 && !isLoading ? (
        <EmptyState kind="list" description="Quiz chưa có câu hỏi nên chưa gửi duyệt được." />
      ) : (
        <List
          loading={isLoading}
          dataSource={questions}
          renderItem={(q, i) => (
            <List.Item
              actions={readOnly ? undefined : [
                <Button key="up" size="small" type="text" icon={<ArrowUpOutlined />} aria-label={`Đưa câu ${i + 1} lên`} disabled={i === 0}
                  onClick={() => ops.move.mutate({ id: q.questionId, direction: 'up' })} />,
                <Button key="down" size="small" type="text" icon={<ArrowDownOutlined />} aria-label={`Đưa câu ${i + 1} xuống`} disabled={i === questions.length - 1}
                  onClick={() => ops.move.mutate({ id: q.questionId, direction: 'down' })} />,
                <Button key="edit" size="small" type="text" icon={<EditOutlined />} aria-label={`Sửa câu ${i + 1}`} onClick={() => setEditing(q)} />,
                <Popconfirm key="del" title="Xóa câu hỏi này?" okText="Xóa" onConfirm={() => ops.remove.mutate(q.questionId)}>
                  <Button size="small" type="text" danger icon={<DeleteOutlined />} aria-label={`Xóa câu ${i + 1}`} />
                </Popconfirm>,
              ]}
            >
              <div style={{ width: '100%' }}>
                <Space size={4} wrap>
                  <Typography.Text strong>Câu {i + 1}.</Typography.Text>
                  <span className="bravo-sub">{QUESTION_TYPES[q.questionType] ?? q.questionType}</span>
                  {q.issue && <StatusTag tone="error">{q.issue}</StatusTag>}
                </Space>
                <Typography.Paragraph style={{ margin: '4px 0', whiteSpace: 'pre-wrap' }}>{q.content}</Typography.Paragraph>
                {q.options.map((o) => (
                  <div key={o.key} style={{ color: o.isCorrect ? 'var(--bravo-success-text)' : undefined }}>
                    {o.key}. {o.text} {o.isCorrect && <CheckOutlined aria-label="Đáp án đúng" />}
                  </div>
                ))}
              </div>
            </List.Item>
          )}
        />
      )}

      {editing && (
        <QuestionModal
          question={editing === 'new' ? undefined : editing}
          saving={ops.create.isPending || ops.update.isPending}
          onCancel={() => setEditing(undefined)}
          onSave={(v) => {
            const done = { onSuccess: () => setEditing(undefined) }
            if (editing === 'new') ops.create.mutate(v, done)
            else ops.update.mutate({ id: editing.questionId, ...v }, done)
          }}
        />
      )}
      {copying && (
        <CopyModal activityId={activityId} saving={ops.copy.isPending} onCancel={() => setCopying(false)}
          onCopy={(v) => ops.copy.mutate(v, { onSuccess: () => setCopying(false) })} />
      )}
    </Card>
  )
}

interface OptionRow { text: string; isCorrect: boolean }
interface QuestionForm { questionType: string; content: string; options: OptionRow[] }

const TRUE_FALSE: OptionRow[] = [{ text: 'Đúng', isCorrect: true }, { text: 'Sai', isCorrect: false }]
const EMPTY: OptionRow[] = [{ text: '', isCorrect: true }, { text: '', isCorrect: false }, { text: '', isCorrect: false }, { text: '', isCorrect: false }]

function QuestionModal({ question, saving, onSave, onCancel }: {
  question?: QuestionDto
  saving: boolean
  onSave: (v: SaveQuestionRequest) => void
  onCancel: () => void
}) {
  const [form] = Form.useForm<QuestionForm>()
  const { message } = App.useApp()
  const type = Form.useWatch('questionType', form) ?? question?.questionType ?? 'SINGLE'
  const options = Form.useWatch('options', form) as OptionRow[] | undefined

  const changeType = (t: string) => {
    form.setFieldValue('questionType', t)
    if (t === 'TRUE_FALSE') form.setFieldValue('options', TRUE_FALSE)
    else if (question?.questionType === 'TRUE_FALSE' || (options ?? []).length === 2 && options?.[0].text === 'Đúng') form.setFieldValue('options', EMPTY)
  }

  /** Một đáp án / Đúng-Sai: chọn đáp án này thì bỏ chọn các phương án khác. */
  const markCorrect = (index: number, checked: boolean) => {
    const list = [...(form.getFieldValue('options') as OptionRow[])]
    form.setFieldValue('options', list.map((o, i) =>
      type === 'MULTIPLE' ? (i === index ? { ...o, isCorrect: checked } : o) : { ...o, isCorrect: i === index }))
  }

  const finish = (v: QuestionForm) => {
    const opts = v.options.filter((o) => o.text?.trim())
    if (opts.length < 2) return message.warning('Nhập ít nhất 2 phương án.')
    if (!opts.some((o) => o.isCorrect)) return message.warning('Chọn đáp án đúng.')
    onSave({ questionType: v.questionType, content: v.content, options: opts.map((o) => ({ key: '', text: o.text, isCorrect: !!o.isCorrect })) })
  }

  return (
    <Modal open title={question ? 'Sửa câu hỏi' : 'Thêm câu hỏi'} onCancel={onCancel} onOk={form.submit}
      okText="Lưu" confirmLoading={saving} width={640} destroyOnHidden>
      <Form form={form} layout="vertical" onFinish={finish} initialValues={question
        ? { questionType: question.questionType, content: question.content, options: question.options }
        : { questionType: 'SINGLE', content: '', options: EMPTY }}>
        <Form.Item name="questionType" label="Loại câu hỏi">
          <Segmented options={Object.entries(QUESTION_TYPES).map(([value, label]) => ({ value, label }))} onChange={(v) => changeType(String(v))} />
        </Form.Item>
        <Form.Item name="content" label="Nội dung câu hỏi" rules={[{ required: true, whitespace: true, message: 'Nhập nội dung câu hỏi' }]}>
          <Input.TextArea rows={3} maxLength={4000} />
        </Form.Item>
        <Typography.Text>Phương án: {type === 'MULTIPLE' ? 'đánh dấu mọi đáp án đúng' : 'chọn một đáp án đúng'}</Typography.Text>
        <Form.List name="options">
          {(fields, { add, remove }) => (
            <div style={{ marginTop: 8 }}>
              {fields.map((f, i) => (
                <Space key={f.key} align="baseline" style={{ display: 'flex' }}>
                  <Form.Item name={[f.name, 'isCorrect']} valuePropName="checked" noStyle>
                    {type === 'MULTIPLE'
                      ? <Checkbox onChange={(e) => markCorrect(i, e.target.checked)} aria-label={`Đáp án ${i + 1} đúng`} />
                      : <Radio onChange={() => markCorrect(i, true)} aria-label={`Đáp án ${i + 1} đúng`} />}
                  </Form.Item>
                  <Typography.Text>{String.fromCharCode(65 + i)}.</Typography.Text>
                  <Form.Item name={[f.name, 'text']} style={{ marginBottom: 8, width: 460, maxWidth: '60vw' }}>
                    <Input disabled={type === 'TRUE_FALSE'} placeholder={`Phương án ${String.fromCharCode(65 + i)}`} />
                  </Form.Item>
                  {type !== 'TRUE_FALSE' && fields.length > 2 && (
                    <Button type="text" size="small" icon={<MinusCircleOutlined />} onClick={() => remove(f.name)} aria-label={`Bỏ phương án ${String.fromCharCode(65 + i)}`} />
                  )}
                </Space>
              ))}
              {type !== 'TRUE_FALSE' && fields.length < 8 && (
                <Button type="dashed" size="small" icon={<PlusOutlined />} onClick={() => add({ text: '', isCorrect: false })}>
                  Thêm phương án
                </Button>
              )}
            </div>
          )}
        </Form.List>
      </Form>
    </Modal>
  )
}

function CopyModal({ activityId, saving, onCopy, onCancel }: {
  activityId: number
  saving: boolean
  onCopy: (v: { sourceActivityId: number; questionIds?: number[] }) => void
  onCancel: () => void
}) {
  const sources = useQuizSources(activityId, true)
  const [sourceId, setSourceId] = useState<number>()
  const [picked, setPicked] = useState<number[]>([])
  const sourceQuestions = useQuestions(sourceId)
  useEffect(() => setPicked(sourceQuestions.data?.map((q) => q.questionId) ?? []), [sourceQuestions.data])

  return (
    <Modal open title="Sao chép câu hỏi từ quiz khác" onCancel={onCancel} okText={`Sao chép ${picked.length} câu`}
      okButtonProps={{ disabled: !sourceId || picked.length === 0 }} confirmLoading={saving} width={640}
      onOk={() => sourceId && onCopy({ sourceActivityId: sourceId, questionIds: picked })}>
      <Alert type="info" showIcon style={{ marginBottom: 12 }}
        message="Câu hỏi được sao chép thành bản riêng của quiz này; sửa bản sao không ảnh hưởng quiz nguồn." />
      <Select
        style={{ width: '100%' }} showSearch optionFilterProp="label" placeholder="Chọn quiz nguồn" aria-label="Quiz nguồn" loading={sources.isLoading}
        value={sourceId} onChange={setSourceId}
        options={(sources.data ?? []).map((s) => ({
          value: s.activityId,
          label: `${s.courseCode} v${s.versionNo} (${VERSION_STATUS[s.versionStatus]?.[0] ?? s.versionStatus}) · ${s.title}, ${s.questionCount} câu`,
        }))}
        notFoundContent="Không có quiz nào khác có câu hỏi trong phạm vi bạn phụ trách"
      />
      {sourceQuestions.data && (
        <Checkbox.Group value={picked} onChange={(v) => setPicked(v as number[])} style={{ display: 'block', marginTop: 12, maxHeight: 320, overflow: 'auto' }}>
          {sourceQuestions.data.map((q, i) => (
            <div key={q.questionId} style={{ marginBottom: 6 }}>
              <Checkbox value={q.questionId}>{i + 1}. {q.content}</Checkbox>
            </div>
          ))}
        </Checkbox.Group>
      )}
    </Modal>
  )
}
