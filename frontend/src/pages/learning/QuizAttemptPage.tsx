import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import {
  Alert, App, Button, Card, Checkbox, Col, Grid, List, Radio, Result, Row, Space, Spin, Statistic, Typography,
} from 'antd'
import { CheckCircleFilled, ClockCircleOutlined, CloseCircleFilled, LeftOutlined, RightOutlined } from '@ant-design/icons'
import { quizApi, useAttempt } from '../../api/learning'
import type { ApiError } from '../../api/http'
import type { AnswerInput, AttemptQuestion, AttemptView } from '../../api/types'
import PageHeader from '../../components/PageHeader'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { ATTEMPT_STATUS, QUESTION_TYPES } from '../../lib/labels'
import { fmtScore } from '../../lib/format'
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
  const [saveError, setSaveError] = useState<string>()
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
      setSaveError(undefined)
    } catch (e) {
      const err = e as ApiError
      items.forEach((i) => dirty.current.add(i.questionId))
      if (err.problem.code === 'ATTEMPT_EXPIRED' || err.problem.code === 'ATTEMPT_CLOSED') {
        message.warning(err.message)
        qc.invalidateQueries({ queryKey: ['attempt', attempt.attemptId] })
        qc.invalidateQueries({ queryKey: ['learn', attempt.enrollmentId] })
      } else setSaveError(err.message)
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
    <div className="bravo-quiz-numbers">
      {attempt.questions.map((x, i) => (
        <Button key={x.questionId} onClick={() => setIndex(i)} type={i === index ? 'primary' : 'default'} aria-current={i === index || undefined}
          className={(answers[x.questionId] ?? []).length > 0 ? 'is-answered' : undefined}
          aria-label={`Câu ${i + 1}${(answers[x.questionId] ?? []).length > 0 ? ' (đã trả lời)' : ''}`}>{i + 1}</Button>
      ))}
    </div>
  )

  return (
    <div className="bravo-stack bravo-narrow" style={{ margin: '0 auto' }}>
      <div className="bravo-sticky-head bravo-quiz-head">
        <PageHeader title={attempt.title}
          back={{ label: 'Về trang học (bài vẫn tính giờ)', onClick: () => { void flush(); onBack() } }}
          sub={<>Lần làm thứ {attempt.attemptNo} · điểm đạt {attempt.passScore ?? 0}/100 · {saving ? 'đang lưu' : saveError ? 'chưa lưu được' : 'đã lưu'}</>}
          actions={<>
            {deadline && <Countdown deadline={deadline} offset={offset} onEnd={submit} />}
            <Button type="primary" loading={submitting} onClick={confirmSubmit}>Nộp bài</Button>
          </>} />
      </div>
      {saveError && (
        <Alert type="warning" showIcon message={`Chưa lưu được câu trả lời: ${saveError}`}
          action={<Button size="small" loading={saving} onClick={() => void flush()}>Thử lại</Button>} />
      )}

      <Row gutter={[16, 16]}>
        <Col xs={24} md={17}>
          <Card title={`Câu ${index + 1}/${total}`} extra={<span className="bravo-sub">{QUESTION_TYPES[q.questionType] ?? q.questionType}</span>}>
            <Typography.Paragraph style={{ whiteSpace: 'pre-line', fontSize: 16 }}>{q.content}</Typography.Paragraph>
            {q.questionType === 'MULTIPLE' ? (
              // Không dùng Checkbox.Group: bấm ngay khi câu vừa hiện thì nhóm bỏ qua lựa chọn nhưng ô vẫn hiện dấu tích
              <div role="group" aria-label={`Phương án câu ${index + 1}`} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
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
              <Radio.Group aria-label={`Phương án câu ${index + 1}`} value={(answers[q.questionId] ?? [])[0]} onChange={(e) => choose(q.questionId, [e.target.value])}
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
                : <Button onClick={confirmSubmit}>Nộp bài</Button>}
            </Row>
          </Card>
        </Col>
        <Col xs={24} md={7}>
          <Card size="small" title={`Đã trả lời ${total - unanswered}/${total}`}>
            {palette}
            {!screens.md ? null : <Typography.Paragraph type="secondary" style={{ marginTop: 12, marginBottom: 0 }}>
              Câu trả lời được lưu tự động; tải lại trang vẫn làm tiếp được.</Typography.Paragraph>}
          </Card>
        </Col>
      </Row>
    </div>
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
    <span className={`bravo-timer${sec <= 60 ? ' is-danger' : sec <= 300 ? ' is-warning' : ''}`} role="timer" aria-label="Thời gian còn lại">
      <ClockCircleOutlined aria-hidden /> {mm}:{ss}{sec <= 300 && <span style={{ fontSize: 12, fontWeight: 400 }}>{sec <= 60 ? 'dưới 1 phút' : 'sắp hết giờ'}</span>}
    </span>
  )
}

function QuizResult({ attempt, onBack }: { attempt: AttemptView; onBack: () => void }) {
  const total = attempt.questions.length
  return (
    <div className="bravo-stack bravo-narrow" style={{ margin: '0 auto' }}>
      <PageHeader title={attempt.title} back={{ label: 'Quay lại hoạt động', onClick: onBack }} status={<LabelTag map={ATTEMPT_STATUS} code={attempt.status} />}
        sub={`Lần làm thứ ${attempt.attemptNo}${attempt.submittedAt ? ` · nộp lúc ${fmtDateTime(attempt.submittedAt)}` : ''}`}
        actions={<Button type="primary" onClick={onBack}>Về trang học</Button>} />
      <Alert type={attempt.passed ? 'success' : 'warning'} showIcon message={attempt.passed ? 'Bạn đã đạt bài kiểm tra' : 'Chưa đạt điểm yêu cầu'}
        description={[
          attempt.status === 'EXPIRED' && 'Hết thời gian làm bài: bài được chấm theo các câu đã lưu.',
          !attempt.showCorrectAnswers && 'Đáp án đúng sẽ hiện khi bạn đạt bài kiểm tra hoặc đã dùng hết số lần làm.',
        ].filter(Boolean).join(' ') || undefined} />
      <Card>
        <Row gutter={[48, 16]}>
          <Col><Statistic title="Điểm" value={fmtScore(attempt.score ?? 0)} suffix="/ 100" /></Col>
          <Col><Statistic title="Số câu đúng" value={attempt.correctCount ?? 0} suffix={`/ ${total}`} /></Col>
          <Col><Statistic title="Điểm đạt" value={attempt.passScore ?? 0} /></Col>
        </Row>
      </Card>
      <Card title="Chi tiết từng câu">
      <List
        dataSource={attempt.questions}
        renderItem={(q, i) => (
          <List.Item>
            <Space direction="vertical" style={{ width: '100%' }}>
              <Space align="start">
                {q.isCorrect ? <CheckCircleFilled style={{ color: 'var(--bravo-success)' }} aria-label="Đúng" /> : <CloseCircleFilled style={{ color: 'var(--bravo-danger)' }} aria-label="Sai" />}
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
                    {chosen && <span className="bravo-sub" style={{ margin: '0 8px' }}>Bạn chọn</span>}
                    {right && <StatusTag tone="success">Đáp án đúng</StatusTag>}
                  </div>
                )
              })}
            </Space>
          </List.Item>
        )}
      />
      </Card>
    </div>
  )
}
