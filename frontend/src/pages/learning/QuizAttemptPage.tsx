import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import {
  Alert, App, Button, Card, Checkbox, Col, Grid, List, Radio, Result, Row, Space, Spin, Statistic, Tag, Typography,
} from 'antd'
import { ArrowLeftOutlined, CheckCircleFilled, ClockCircleOutlined, CloseCircleFilled, LeftOutlined, RightOutlined } from '@ant-design/icons'
import { quizApi, useAttempt } from '../../api/learning'
import type { ApiError } from '../../api/http'
import type { AnswerInput, AttemptQuestion, AttemptView } from '../../api/types'
import { LabelTag } from '../../components/StatusTag'
import { ATTEMPT_STATUS, QUESTION_TYPES } from '../../lib/labels'
import dayjs from 'dayjs'
import { fmtDateTime } from '../../lib/time'

/**
 * Làm bài kiểm tra (FR04-10, FR04-11): đồng hồ theo giờ máy chủ, từng câu một có bảng số câu, tự lưu khi chọn,
 * xác nhận trước khi nộp, tự nộp khi hết giờ. Đã nộp → xem kết quả; đáp án đúng chỉ hiện theo PL-02.
 */
export default function QuizAttemptPage() {
  const { id, attemptId } = useParams()
  const enrollmentId = Number(id)
  const { data, isLoading, error } = useAttempt(Number(attemptId))
  const navigate = useNavigate()
  const back = () => navigate(`/learn/${enrollmentId}?a=${data?.activityId ?? ''}`)

  if (isLoading) return <Spin style={{ display: 'block', margin: 48 }} />
  if (error || !data)
    return <Result status="warning" title="Không mở được lần làm bài" subTitle={(error as ApiError | null)?.message}
      extra={<Button onClick={() => navigate(`/learn/${enrollmentId}`)}>Về trang học</Button>} />

  return data.status === 'IN_PROGRESS'
    ? <TakeQuiz key={data.attemptId} attempt={data} onBack={back} />
    : <QuizResult attempt={data} onBack={back} />
}

const toMap = (qs: AttemptQuestion[]) => Object.fromEntries(qs.map((q) => [q.questionId, q.selected])) as Record<number, string[]>

function TakeQuiz({ attempt, onBack }: { attempt: AttemptView; onBack: () => void }) {
  const qc = useQueryClient()
  const { modal, message } = App.useApp()
  const screens = Grid.useBreakpoint()
  const [answers, setAnswers] = useState<Record<number, string[]>>(() => toMap(attempt.questions))
  const [index, setIndex] = useState(0)
  const [saving, setSaving] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const dirty = useRef(new Set<number>())
  const timer = useRef<number>()
  const answersRef = useRef(answers)
  answersRef.current = answers

  // Lệch giờ máy khách so với máy chủ: hạn nộp tính theo giờ máy chủ
  const offset = useMemo(() => dayjs.utc(attempt.serverNow).valueOf() - Date.now(), [attempt.serverNow])
  const deadline = attempt.deadline ? dayjs.utc(attempt.deadline).valueOf() : null

  const pending = (): AnswerInput[] => [...dirty.current].map((qid) => ({ questionId: qid, selected: answersRef.current[qid] ?? [] }))

  const finish = useCallback((result: AttemptView) => {
    qc.setQueryData(['attempt', result.attemptId], result)
    qc.invalidateQueries({ queryKey: ['learn', attempt.enrollmentId] })
    qc.invalidateQueries({ queryKey: ['my'] })
  }, [qc, attempt.enrollmentId])

  const flush = useCallback(async () => {
    window.clearTimeout(timer.current)
    const items = pending()
    if (items.length === 0) return
    dirty.current.clear()
    setSaving(true)
    try {
      await quizApi.save(attempt.attemptId, items)
    } catch (e) {
      const err = e as ApiError
      items.forEach((i) => dirty.current.add(i.questionId))
      if (err.problem.code === 'ATTEMPT_EXPIRED' || err.problem.code === 'ATTEMPT_CLOSED') {
        message.warning(err.message)
        qc.invalidateQueries({ queryKey: ['attempt', attempt.attemptId] })
        qc.invalidateQueries({ queryKey: ['learn', attempt.enrollmentId] })
      } else message.error(err.message)
    } finally {
      setSaving(false)
    }
  }, [attempt.attemptId, attempt.enrollmentId, message, qc])

  const choose = (qid: number, selected: string[]) => {
    setAnswers((a) => ({ ...a, [qid]: selected }))
    dirty.current.add(qid)
    window.clearTimeout(timer.current)
    timer.current = window.setTimeout(flush, 800)
  }

  const submit = useCallback(async () => {
    window.clearTimeout(timer.current)
    setSubmitting(true)
    try {
      finish(await quizApi.submit(attempt.attemptId, pending()))
      dirty.current.clear()
    } catch (e) {
      message.error((e as ApiError).message)
      qc.invalidateQueries({ queryKey: ['attempt', attempt.attemptId] })
    } finally {
      setSubmitting(false)
    }
  }, [attempt.attemptId, finish, message, qc])

  // Rời trang khi còn câu chưa lưu → lưu ngay
  useEffect(() => () => { void flush() }, [flush])

  const unanswered = attempt.questions.filter((q) => (answers[q.questionId] ?? []).length === 0).length
  const confirmSubmit = () => modal.confirm({
    title: 'Nộp bài?',
    content: unanswered > 0 ? `Còn ${unanswered} câu chưa trả lời. Câu chưa trả lời được tính sai.` : 'Bạn đã trả lời tất cả các câu.',
    okText: 'Nộp bài', cancelText: 'Làm tiếp', onOk: submit,
  })

  const q = attempt.questions[index]
  const total = attempt.questions.length
  const palette = (
    <Space wrap size={6}>
      {attempt.questions.map((x, i) => (
        <Button key={x.questionId} size="small" shape="circle" onClick={() => setIndex(i)}
          type={i === index ? 'primary' : (answers[x.questionId] ?? []).length > 0 ? 'dashed' : 'default'}
          aria-label={`Câu ${i + 1}${(answers[x.questionId] ?? []).length > 0 ? ' (đã trả lời)' : ''}`}>{i + 1}</Button>
      ))}
    </Space>
  )

  return (
    <Space direction="vertical" size="middle" style={{ width: '100%', maxWidth: 960, margin: '0 auto', display: 'flex' }}>
      <Card size="small">
        <Row gutter={[12, 12]} align="middle" justify="space-between">
          <Col flex="auto">
            <Space direction="vertical" size={0}>
              <Typography.Text strong>{attempt.title}</Typography.Text>
              <Typography.Text type="secondary">Lần làm thứ {attempt.attemptNo} · điểm đạt {attempt.passScore ?? 0}/100 ·
                {saving ? ' đang lưu…' : ' đã lưu'}</Typography.Text>
            </Space>
          </Col>
          <Col>
            <Space>
              {deadline && <Countdown deadline={deadline} offset={offset} onEnd={submit} />}
              <Button type="primary" loading={submitting} onClick={confirmSubmit}>Nộp bài</Button>
            </Space>
          </Col>
        </Row>
      </Card>

      <Row gutter={[16, 16]}>
        <Col xs={24} md={17}>
          <Card title={`Câu ${index + 1}/${total}`} extra={<Tag>{QUESTION_TYPES[q.questionType] ?? q.questionType}</Tag>}>
            <Typography.Paragraph style={{ whiteSpace: 'pre-line', fontSize: 16 }}>{q.content}</Typography.Paragraph>
            {q.questionType === 'MULTIPLE' ? (
              // Không dùng Checkbox.Group: bấm ngay khi câu vừa hiện thì nhóm bỏ qua lựa chọn nhưng ô vẫn hiện dấu tích
              <div role="group" style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
                {q.options.map((o, i) => {
                  const selected = answers[q.questionId] ?? []
                  return (
                    <Checkbox key={`${q.questionId}-${o.key}`} checked={selected.includes(o.key)}
                      onChange={(e) => choose(q.questionId, e.target.checked ? [...selected, o.key] : selected.filter((k) => k !== o.key))}>
                      {String.fromCharCode(97 + i)}. {o.text}
                    </Checkbox>
                  )
                })}
              </div>
            ) : (
              <Radio.Group value={(answers[q.questionId] ?? [])[0]} onChange={(e) => choose(q.questionId, [e.target.value])}
                style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
                {q.options.map((o, i) => <Radio key={o.key} value={o.key}>{String.fromCharCode(97 + i)}. {o.text}</Radio>)}
              </Radio.Group>
            )}
            {q.questionType === 'MULTIPLE' && <Typography.Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
              Chọn tất cả phương án đúng; chọn thiếu hoặc thừa đều tính sai.</Typography.Paragraph>}
            <Row justify="space-between" style={{ marginTop: 24 }}>
              <Button icon={<LeftOutlined />} disabled={index === 0} onClick={() => setIndex(index - 1)}>Câu trước</Button>
              {index < total - 1
                ? <Button onClick={() => setIndex(index + 1)}>Câu sau <RightOutlined /></Button>
                : <Button type="primary" onClick={confirmSubmit}>Nộp bài</Button>}
            </Row>
          </Card>
        </Col>
        <Col xs={24} md={7}>
          <Card size="small" title={`Đã trả lời ${total - unanswered}/${total}`}>
            {palette}
            {!screens.md ? null : <Typography.Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
              Câu trả lời được lưu tự động; tải lại trang vẫn làm tiếp được.</Typography.Paragraph>}
          </Card>
          <Button type="link" icon={<ArrowLeftOutlined />} style={{ paddingLeft: 0, marginTop: 8 }}
            onClick={() => { void flush(); onBack() }}>Về trang học (bài vẫn tính giờ)</Button>
        </Col>
      </Row>
    </Space>
  )
}

/** Đồng hồ đếm ngược theo giờ máy chủ; hết giờ gọi <c>onEnd</c> một lần. */
function Countdown({ deadline, offset, onEnd }: { deadline: number; offset: number; onEnd: () => void }) {
  const left = () => Math.max(0, Math.floor((deadline - (Date.now() + offset)) / 1000))
  const [sec, setSec] = useState(left)
  const ended = useRef(false)
  useEffect(() => {
    const t = window.setInterval(() => setSec(left()), 500)
    return () => window.clearInterval(t)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [deadline, offset])
  useEffect(() => {
    if (sec === 0 && !ended.current) { ended.current = true; onEnd() }
  }, [sec, onEnd])
  const mm = String(Math.floor(sec / 60)).padStart(2, '0')
  const ss = String(sec % 60).padStart(2, '0')
  return (
    <Tag icon={<ClockCircleOutlined />} color={sec <= 60 ? 'error' : sec <= 300 ? 'warning' : 'blue'}
      style={{ fontSize: 16, padding: '4px 10px', fontVariantNumeric: 'tabular-nums' }} role="timer" aria-label="Thời gian còn lại">
      {mm}:{ss}
    </Tag>
  )
}

function QuizResult({ attempt, onBack }: { attempt: AttemptView; onBack: () => void }) {
  const total = attempt.questions.length
  return (
    <Space direction="vertical" size="middle" style={{ width: '100%', maxWidth: 960, margin: '0 auto', display: 'flex' }}>
      <Card>
        <Result
          status={attempt.passed ? 'success' : 'warning'}
          title={attempt.passed ? 'Bạn đã đạt bài kiểm tra' : 'Chưa đạt điểm yêu cầu'}
          subTitle={<Space wrap><span>{attempt.title} · lần {attempt.attemptNo}</span><LabelTag map={ATTEMPT_STATUS} code={attempt.status} />
            {attempt.submittedAt && <span>nộp lúc {fmtDateTime(attempt.submittedAt)}</span>}</Space>}
          extra={<Button type="primary" icon={<ArrowLeftOutlined />} onClick={onBack}>Về trang học</Button>}
        >
          <Row gutter={24} justify="center">
            <Col><Statistic title="Điểm" value={attempt.score ?? 0} suffix="/ 100" precision={2} /></Col>
            <Col><Statistic title="Số câu đúng" value={attempt.correctCount ?? 0} suffix={`/ ${total}`} /></Col>
            <Col><Statistic title="Điểm đạt" value={attempt.passScore ?? 0} /></Col>
          </Row>
        </Result>
        {attempt.status === 'EXPIRED' && <Alert type="warning" showIcon message="Hết thời gian làm bài: bài được chấm theo các câu đã lưu." />}
        {!attempt.showCorrectAnswers && <Alert type="info" showIcon style={{ marginTop: 12 }}
          message="Đáp án đúng sẽ hiện khi bạn đạt bài kiểm tra hoặc đã dùng hết số lần làm." />}
      </Card>
      <List
        header={<strong>Chi tiết từng câu</strong>}
        bordered
        dataSource={attempt.questions}
        renderItem={(q, i) => (
          <List.Item>
            <Space direction="vertical" style={{ width: '100%' }}>
              <Space align="start">
                {q.isCorrect ? <CheckCircleFilled style={{ color: '#52c41a' }} aria-label="Đúng" /> : <CloseCircleFilled style={{ color: '#ff4d4f' }} aria-label="Sai" />}
                <Typography.Text strong>Câu {i + 1}. {q.content}</Typography.Text>
              </Space>
              {q.options.map((o, k) => {
                const chosen = q.selected.includes(o.key)
                const right = q.correctKeys?.includes(o.key)
                return (
                  <div key={o.key} style={{ paddingLeft: 24 }}>
                    <Typography.Text strong={chosen} type={right ? 'success' : undefined}>
                      {String.fromCharCode(97 + k)}. {o.text}
                    </Typography.Text>
                    {chosen && <Tag style={{ marginLeft: 8 }}>Bạn chọn</Tag>}
                    {right && <Tag color="success">Đáp án đúng</Tag>}
                  </div>
                )
              })}
            </Space>
          </List.Item>
        )}
      />
    </Space>
  )
}
