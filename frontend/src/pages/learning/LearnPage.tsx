import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, Drawer, Grid, List, Progress, Result, Space, Spin, Tabs, Typography, Upload,
} from 'antd'
import EmptyState from '../../components/EmptyState'
import {
  CheckCircleFilled, DownloadOutlined, EnvironmentOutlined, InboxOutlined, LeftOutlined, LinkOutlined, LockOutlined,
  MenuOutlined, RightOutlined,
} from '@ant-design/icons'
import {
  learnApi, quizApi, submissionFileUrl, useApplyActivityState, useAssignment, useLearn, useQuiz, useSubmitAssignment,
} from '../../api/learning'
import type { ApiError } from '../../api/http'
import type { ActivityState, LearnActivity, LearnView } from '../../api/types'
import ActivityIcon from '../../components/ActivityIcon'
import DueDate from '../../components/DueDate'
import PageHeader from '../../components/PageHeader'
import ProgressCell from '../../components/ProgressCell'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { fmtRate, fmtScore } from '../../lib/format'
import { ACTIVITY_TYPES, ATTEMPT_STATUS, ATTENDANCE_STATUS, ENROLLMENT_STATUS, SESSION_STATUS, SUBMISSION_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'
import { AssessmentTab, ForumTab, OverviewTab, ResultTab, SessionsTab } from './LearnTabs'

const contentUrl = (activityId: number) => `/api/activities/${activityId}/content`
const isDone = (a: LearnActivity) => a.progress.status === 'COMPLETED'
const isPdf = (name?: string | null) => !!name && name.toLowerCase().endsWith('.pdf')

/**
 * Trang học (AD04, FR04-02 → FR04-05, FR04-07), 6 tab theo docs/dac-ta-dieu-huong.md NV-03. Tab nằm ở địa chỉ (?tab=);
 * mặc định là Nội dung học để "Tiếp tục" vào thẳng bài: mục lục có trạng thái/khóa bên trái, nội dung bên phải.
 * Chế độ tập trung (design.md 10.8): menu chính thu gọn, đầu trang navy có tiến độ, mục lục bám theo khi cuộn.
 * Màn hình hẹp (< 992 px) mục lục nằm trong ngăn kéo. Tiến độ ghi theo từng hoạt động; mở lại trang tiếp tục đúng chỗ.
 */
export default function LearnPage() {
  const enrollmentId = Number(useParams().id)
  const { data, isLoading, error } = useLearn(enrollmentId)
  const [params, setParams] = useSearchParams()
  const screens = Grid.useBreakpoint()
  const [outlineOpen, setOutlineOpen] = useState(false)
  const navigate = useNavigate()

  const all = useMemo(() => data?.modules.flatMap((m) => m.activities) ?? [], [data])
  // Hoạt động trong địa chỉ (?a=) nếu thuộc khóa này; nếu không thì hoạt động tiếp tục học (FR04-05)
  const requested = Number(params.get('a'))
  const selected = all.find((a) => a.activityId === requested)
    ?? all.find((a) => a.activityId === data?.resumeActivityId) ?? all[0]
  const selectedId = selected?.activityId
  const tab = params.get('tab') ?? 'content'
  const select = (id: number) => {
    setParams({ a: String(id) }, { replace: true })
    setOutlineOpen(false)
  }

  if (isLoading) return <Spin />
  if (error || !data)
    return <Result status="warning" title="Không mở được nội dung học" subTitle={(error as Error)?.message}
      extra={<Button onClick={() => navigate('/my/courses')}>Về Khóa đào tạo của tôi</Button>} />

  const index = all.findIndex((a) => a.activityId === selectedId)
  const prev = all[index - 1]
  const next = index < 0 ? undefined : all[index + 1]
  const outline = <Outline view={data} selectedId={selectedId} onSelect={select} />
  const wide = screens.lg
  const changeTab = (key: string) => setParams((p) => {
    if (key === 'content') p.delete('tab')
    else p.set('tab', key)
    return p
  }, { replace: true })

  const content = (
    <>
      {!wide && <Button icon={<MenuOutlined />} style={{ marginBottom: 12 }} onClick={() => setOutlineOpen(true)}>Mục lục</Button>}
      <div className="bravo-learn">
        {wide && (
          <Card className="bravo-learn-outline" size="small" title="Nội dung khóa đào tạo" extra={<span className="bravo-sub">{all.filter(isDone).length}/{all.length} bài</span>}>
            {outline}
          </Card>
        )}
        <div className="bravo-learn-main">
          {selected
            ? <ActivityPanel key={selected.activityId} view={data} activity={selected} />
            : <Card><EmptyState kind="course" description="Khóa đào tạo chưa có hoạt động nào." /></Card>}
          <nav className="bravo-learn-nav" aria-label="Chuyển bài">
            {prev ? (
              <Button size="large" icon={<LeftOutlined />} onClick={() => select(prev.activityId)}>
                <span><small>Bài trước</small>{prev.title}</span>
              </Button>
            ) : <span />}
            {next ? (
              <Button size="large" className="is-next" type={selected && isDone(selected) ? 'primary' : 'default'} onClick={() => select(next.activityId)}>
                <span><small>Bài tiếp theo</small>{next.title}</span><RightOutlined />
              </Button>
            ) : (
              <Button size="large" className="is-next" type={data.enrollment.status === 'COMPLETED' ? 'primary' : 'default'} onClick={() => changeTab('result')}>
                <span><small>Đã đến bài cuối</small>Xem kết quả khóa đào tạo</span><RightOutlined />
              </Button>
            )}
          </nav>
        </div>
      </div>
      <Drawer title="Nội dung khóa đào tạo" placement="left" open={outlineOpen} onClose={() => setOutlineOpen(false)} width={320}
        styles={{ body: { padding: 8 } }}>
        {outline}
      </Drawer>
    </>
  )

  const items = [
    { key: 'overview', label: 'Tổng quan', children: <OverviewTab view={data} onOpen={select} /> },
    { key: 'content', label: 'Nội dung học', children: content },
    ...(data.enrollment.classId ? [{ key: 'sessions', label: 'Lịch học', children: <SessionsTab view={data} onOpen={select} /> }] : []),
    { key: 'assessment', label: 'Đánh giá', children: <AssessmentTab view={data} onOpen={select} /> },
    { key: 'forum', label: 'Diễn đàn', children: <ForumTab e={data.enrollment} /> },
    { key: 'result', label: 'Kết quả', children: <ResultTab view={data} /> },
  ]
  return (
    <div className="bravo-stack">
      <Header view={data} />
      {/* Rời tab thì gỡ nội dung: video dừng và lưu đoạn vừa xem, không phát ngầm */}
      <Tabs className="bravo-route-tabs" aria-label="Các phần của khóa đào tạo" destroyOnHidden
        activeKey={items.some((i) => i.key === tab) ? tab : 'content'} onChange={changeTab} items={items} />
    </div>
  )
}

function Header({ view }: { view: LearnView }) {
  const e = view.enrollment
  return (
    <>
      <section className="bravo-learn-head" aria-label="Khóa đào tạo đang học">
      <PageHeader
        title={`${e.courseCode} – ${e.courseName}`}
        back={{ label: 'Về Khóa đào tạo của tôi', path: '/my/courses' }}
        status={<LabelTag map={ENROLLMENT_STATUS} code={e.status} />}
        sub={<>
          {deliveryMode(e.deliveryMode)} · Phiên bản {e.versionNo}{e.classCode && ` · Lớp ${e.classCode} – ${e.className}`}
          {' · '}{e.completedAt ? `Hoàn thành ${fmtDateTime(e.completedAt)}` : e.dueDate ? <>Hạn <DueDate date={e.dueDate} overdue={e.isOverdue} /></> : 'Không giới hạn thời gian'}
        </>}
      />
      <div className="bravo-learn-progress">
        <div className="bravo-learn-rate"><strong>{fmtRate(Number(e.progressPercent))}</strong></div>
        <div className="bravo-hero-bar">
          <div aria-hidden><div style={{ width: `${Number(e.progressPercent)}%` }} /></div>
        </div>
        <div className="bravo-hero-label">{e.completedRequiredCount}/{e.requiredCount} hoạt động bắt buộc đã hoàn thành</div>
      </div>
      </section>
        {e.status === 'COMPLETED' && <Alert type="success" showIcon message="Bạn đã hoàn thành khóa đào tạo. Bạn vẫn có thể xem lại nội dung." />}
        {!e.canRecord && <Alert type="warning" showIcon message="Lượt học đã được chốt; nội dung chỉ để xem lại, tiến độ không được ghi thêm." />}
    </>
  )
}

function StateIcon({ a }: { a: LearnActivity }) {
  if (a.lockReason) return <LockOutlined aria-label="Đang khóa" style={{ color: 'var(--bravo-text-secondary)' }} />
  if (a.progress.status === 'COMPLETED') return <CheckCircleFilled aria-label="Đã hoàn thành" style={{ color: 'var(--bravo-success)' }} />
  if (a.progress.status === 'IN_PROGRESS') return <Progress type="circle" aria-label="Đang học" size={14} percent={a.activityType === 'VIDEO' ? Number(a.progress.watchPercent) : 50} showInfo={false} />
  return <span role="img" aria-label="Chưa học" style={{ flex: 'none', width: 14, height: 14, marginTop: 4, borderRadius: 7, border: '1px solid var(--bravo-border-control)' }} />
}

function Outline({ view, selectedId, onSelect }: { view: LearnView; selectedId?: number; onSelect: (id: number) => void }) {
  return (
    <div>
      {view.modules.map((m, i) => (
        <div key={m.moduleId}>
          <div className="bravo-outline-head">
            <span>Chương {i + 1}. {m.title}</span>
            <span className="bravo-sub">{m.activities.filter(isDone).length}/{m.activities.length}</span>
          </div>
          <ul className="bravo-outline-list">
            {m.activities.map((a) => (
              <li key={a.activityId} className={`bravo-outline-item${a.activityId === selectedId ? ' is-active' : ''}`}>
                <button type="button" className="bravo-outline-button" aria-current={a.activityId === selectedId || undefined} onClick={() => onSelect(a.activityId)}>
                  <StateIcon a={a} />
                  <span>
                    {a.title}
                    <span className="bravo-sub" style={{ display: 'block' }}>
                      {ACTIVITY_TYPES[a.activityType] ?? a.activityType}
                      {a.estimatedMinutes != null && ` · ${a.estimatedMinutes} phút`}
                      {!a.isRequired && ' · tự chọn'}
                      {a.lockReason && <><br />{a.lockReason}</>}
                    </span>
                  </span>
                </button>
              </li>
            ))}
          </ul>
        </div>
      ))}
    </div>
  )
}

/** Khung nội dung: gọi "mở hoạt động" một lần khi chọn (ghi lần truy cập, bắt đầu học). */
function ActivityPanel({ view, activity: a }: { view: LearnView; activity: LearnActivity }) {
  const enrollmentId = view.enrollment.enrollmentId
  const apply = useApplyActivityState(enrollmentId)
  const { message, modal } = App.useApp()
  const [openError, setOpenError] = useState<string>()
  const [opened, setOpened] = useState(false)

  const onState = useCallback((s: ActivityState) => {
    apply(s)
    if (s.courseCompleted)
      modal.success({ title: 'Hoàn thành khóa đào tạo', content: `Bạn đã hoàn thành khóa ${view.enrollment.courseCode} – ${view.enrollment.courseName}.` })
  }, [apply, modal, view.enrollment.courseCode, view.enrollment.courseName])

  useEffect(() => {
    if (a.lockReason) return
    let cancelled = false
    learnApi.open(enrollmentId, a.activityId)
      .then((s) => { if (!cancelled) { onState(s); setOpened(true) } })
      .catch((e: ApiError) => { if (!cancelled) setOpenError(e.message) })
    return () => { cancelled = true }
    // Chỉ gọi một lần cho mỗi hoạt động (component được tạo lại theo key)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  const title = (
    <div className="bravo-learn-title">
      <span className="bravo-learn-type" aria-hidden><ActivityIcon type={a.activityType} /></span>
      <div>
        <div className="bravo-sub">
          {ACTIVITY_TYPES[a.activityType] ?? a.activityType}{a.estimatedMinutes != null && ` · ${a.estimatedMinutes} phút`}{!a.isRequired && ' · tự chọn'}
        </div>
        {a.title}
      </div>
      {isDone(a) && <StatusTag tone="success">Đã hoàn thành</StatusTag>}
    </div>
  )

  if (a.lockReason)
    return <Card className="bravo-learn-panel" title={title}><Result icon={<LockOutlined />} title="Hoạt động đang bị khóa" subTitle={a.lockReason} /></Card>

  return (
    <Card className="bravo-learn-panel" title={title}>
      <Space direction="vertical" size="middle" style={{ width: '100%' }}>
        {openError && <Alert type="error" showIcon message={openError} />}
        {a.description && <Typography.Paragraph style={{ whiteSpace: 'pre-line', marginBottom: 0 }}>{a.description}</Typography.Paragraph>}
        {a.activityType === 'VIDEO' && (opened || !view.enrollment.canRecord) &&
          <VideoActivity enrollmentId={enrollmentId} a={a} canRecord={view.enrollment.canRecord} onState={onState} />}
        {a.activityType === 'DOCUMENT' && <DocumentActivity enrollmentId={enrollmentId} a={a} canRecord={view.enrollment.canRecord}
          onState={(s) => { onState(s); message.success('Đã ghi nhận bạn đọc xong tài liệu') }} />}
        {a.activityType === 'QUIZ' && <QuizActivity enrollmentId={enrollmentId} a={a} />}
        {a.activityType === 'ASSIGNMENT' && <AssignmentActivity enrollmentId={enrollmentId} a={a} />}
        {a.activityType === 'SESSION' && <SessionActivity a={a} />}
      </Space>
    </Card>
  )
}

/**
 * Video (FR04-04, FR04-05): tiếp tục từ vị trí đã lưu; gửi đoạn đã phát liên tục mỗi 10 giây và khi tạm dừng/tua/kết thúc.
 * Đoạn tua tới không được máy chủ tính; tốc độ phát tối đa 2×.
 */
function VideoActivity({ enrollmentId, a, canRecord, onState }: {
  enrollmentId: number; a: LearnActivity; canRecord: boolean; onState: (s: ActivityState) => void
}) {
  const ref = useRef<HTMLVideoElement>(null)
  const seg = useRef<{ start: number; last: number } | null>(null)
  // Chỉ gửi nhịp sau khi video đã nạp và tua tới vị trí đã lưu — tránh ghi đè vị trí tiếp tục bằng 0
  const ready = useRef(false)
  // Nhịp gửi lần lượt: máy chủ tính thời gian thực từ nhịp trước, nhịp tới sai thứ tự làm mất đoạn vừa xem
  const queue = useRef<Promise<void>>(Promise.resolve())
  const sentPosition = useRef<number>()
  const [failed, setFailed] = useState(false)
  const [saveError, setSaveError] = useState<string>()
  const p = a.progress
  const min = a.minWatchPercent ?? 90
  // Callback đổi theo mỗi lần render; giữ trong ref để hàm gửi nhịp ổn định (không gửi lại khi render)
  const onStateRef = useRef(onState)
  useEffect(() => { onStateRef.current = onState })

  const flush = useCallback(() => {
    const v = ref.current
    const s = seg.current
    if (!v || !canRecord || !ready.current) return
    const position = v.currentTime
    const watched = s && s.last > s.start
    // Hết video phát cả "pause" lẫn "ended": lần thứ hai không có gì mới thì không gửi
    if (!watched && position === sentPosition.current) return
    const body = watched ? { from: s.start, to: s.last, position } : { from: position, to: position, position }
    if (s) seg.current = { start: s.last, last: s.last }
    sentPosition.current = position
    queue.current = queue.current
      .then(() => learnApi.heartbeat(enrollmentId, a.activityId, body))
      .then((r) => { setSaveError(undefined); onStateRef.current(r) })
      .catch((e: ApiError) => setSaveError(e.message))
  }, [enrollmentId, a.activityId, canRecord])

  useEffect(() => {
    const timer = window.setInterval(() => { if (ref.current && !ref.current.paused) flush() }, 10_000)
    return () => window.clearInterval(timer)
  }, [flush])
  // Rời hoạt động hoặc đổi tab khi đang phát: gửi nốt đoạn vừa xem. Phải là layout effect, effect thường chạy sau khi thẻ video đã gỡ
  useLayoutEffect(() => () => flush(), [flush])

  const begin = () => { const t = ref.current!.currentTime; seg.current = { start: t, last: t } }

  return (
    <Space direction="vertical" style={{ width: '100%' }}>
      {failed
        ? <Alert type="error" showIcon message="Không tải được video" description="Tệp video không còn trên máy chủ hoặc trình duyệt không phát được. Báo Quản lý đào tạo nếu lỗi lặp lại." />
        : (
          <video ref={ref} src={contentUrl(a.activityId)} controls preload="metadata" playsInline
            style={{ width: '100%', maxHeight: '65vh', background: 'var(--bravo-navy)', borderRadius: 'var(--bravo-radius)' }}
            onLoadedMetadata={(e) => {
              const v = e.currentTarget
              if (p.lastPositionSec && p.lastPositionSec < v.duration - 2) v.currentTime = p.lastPositionSec
              ready.current = true
            }}
            onPlay={begin}
            onTimeUpdate={(e) => {
              const v = e.currentTarget
              const s = seg.current
              if (!s || v.seeking) return
              const delta = v.currentTime - s.last
              if (delta >= 0 && delta < 3) s.last = v.currentTime
            }}
            onSeeking={() => { flush(); seg.current = null }}
            onSeeked={(e) => { if (!e.currentTarget.paused) begin() }}
            onPause={() => { flush(); seg.current = null }}
            onEnded={() => { flush(); seg.current = null }}
            onRateChange={(e) => { if (e.currentTarget.playbackRate > 2) e.currentTarget.playbackRate = 2 }}
            onError={() => setFailed(true)} />
        )}
      <Space wrap>
        <ProgressCell value={p.watchPercent} done={p.status === 'COMPLETED'} width={220} />
        <Typography.Text type="secondary">
          Đã xem liên tục {fmtRate(Number(p.watchPercent))} · cần từ {min}% để hoàn thành
          {p.lastPositionSec ? ` · dừng lần trước ở ${fmtSec(p.lastPositionSec)}` : ''}
        </Typography.Text>
      </Space>
      <Typography.Text type="secondary">
        Phần tua qua chưa được tính là đã xem; tiến độ được lưu tự động mỗi 10 giây và khi bạn tạm dừng.
      </Typography.Text>
      {saveError && <Alert type="warning" showIcon message={`Chưa lưu được tiến độ: ${saveError}`} />}
    </Space>
  )
}

const fmtSec = (s: number) => `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`

/** Tài liệu: xem PDF ngay trên trang, tệp khác tải về; xác nhận đọc nếu khóa đào tạo yêu cầu (FR04-04). */
function DocumentActivity({ enrollmentId, a, canRecord, onState }: {
  enrollmentId: number; a: LearnActivity; canRecord: boolean; onState: (s: ActivityState) => void
}) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string>()
  const url = contentUrl(a.activityId)
  const confirmed = !!a.progress.readConfirmedAt
  const confirm = () => {
    setBusy(true)
    learnApi.confirmRead(enrollmentId, a.activityId).then(onState).catch((e: ApiError) => setError(e.message)).finally(() => setBusy(false))
  }
  return (
    <Space direction="vertical" style={{ width: '100%' }}>
      <Space wrap>
        {isPdf(a.fileName) && <a href={url} target="_blank" rel="noreferrer">Mở trong tab mới</a>}
        <Button icon={<DownloadOutlined />} href={url} download={a.fileName ?? undefined}>Tải về {a.fileName}</Button>
      </Space>
      {isPdf(a.fileName)
        ? <iframe title={a.title} src={url} style={{ width: '100%', height: '65vh', border: '1px solid var(--bravo-border)', borderRadius: 'var(--bravo-radius)' }} />
        : <Alert type="info" showIcon message="Định dạng này không xem trực tiếp được; tải về để đọc." />}
      {error && <Alert type="error" showIcon message={error} />}
      {a.requireReadConfirm && (confirmed
        ? <Alert type="success" showIcon message={`Bạn đã xác nhận đọc lúc ${fmtDateTime(a.progress.readConfirmedAt)}`} />
        : <Space wrap>
            <Button type="primary" loading={busy} disabled={!canRecord} onClick={confirm}>Tôi đã đọc xong</Button>
            <Typography.Text type="secondary">Đọc xong tài liệu, bấm xác nhận để hoàn thành hoạt động.</Typography.Text>
          </Space>)}
    </Space>
  )
}

const PassTag = ({ passed }: { passed: boolean }) => <StatusTag tone={passed ? 'success' : 'warning'}>{passed ? 'Đạt' : 'Chưa đạt'}</StatusTag>

/** Vài thông số chính của bài, đọc lướt được trước khi bắt đầu. */
const Facts = ({ items }: { items: [label: string, value: ReactNode][] }) => (
  <dl className="bravo-facts">
    {items.map(([label, value]) => <div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}
  </dl>
)

/** Bài kiểm tra (FR04-10, FR04-11): thông tin, các lần làm, bắt đầu/tiếp tục lần làm. */
function QuizActivity({ enrollmentId, a }: { enrollmentId: number; a: LearnActivity }) {
  const { data, isLoading } = useQuiz(enrollmentId, a.activityId)
  const navigate = useNavigate()
  const { message } = App.useApp()
  const [busy, setBusy] = useState(false)
  if (isLoading || !data) return <Spin />
  const go = (attemptId: number) => navigate(`/learn/${enrollmentId}/quiz/${attemptId}`)
  const start = () => {
    setBusy(true)
    quizApi.start(enrollmentId, a.activityId).then((v) => go(v.attemptId))
      .catch((e: ApiError) => message.error(e.message)).finally(() => setBusy(false))
  }
  const left = data.maxAttempts != null ? Math.max(0, data.maxAttempts - data.attemptsUsed) : null
  return (
    <Space direction="vertical" style={{ width: '100%' }}>
      <Facts items={[
        ['Số câu', data.questionCount],
        ['Thời gian', data.timeLimitMinutes ? `${data.timeLimitMinutes} phút` : 'Không giới hạn'],
        ['Điểm đạt', `${data.passScore ?? 0}/100`],
        ['Đã làm', data.maxAttempts == null ? `${data.attemptsUsed} lần` : `${data.attemptsUsed}/${data.maxAttempts} lần`],
        ['Điểm cao nhất', data.bestScore == null ? 'Chưa có' : <>{fmtScore(data.bestScore)} <PassTag passed={data.passed} /></>],
      ]} />
      <Typography.Text type="secondary">Câu hỏi và phương án được xáo mỗi lần làm; điểm ghi nhận là điểm cao nhất.
        Câu nhiều đáp án phải chọn đủ và đúng.</Typography.Text>
      {data.openAttemptId
        ? <Button type="primary" size="large" onClick={() => go(data.openAttemptId!)}>Tiếp tục lần làm đang dở</Button>
        : data.startBlock
          ? <Alert type="info" showIcon message={data.startBlock} />
          : <Button type={data.passed ? 'default' : 'primary'} size="large" loading={busy} onClick={start}>
            {data.attemptsUsed === 0 ? 'Bắt đầu làm bài' : `Làm lại${left != null ? ` (còn ${left} lần)` : ''}`}</Button>}
      {data.attempts.length > 0 && (
        <List size="small" header={<strong>Các lần làm</strong>} dataSource={[...data.attempts].reverse()} renderItem={(t) => (
          <List.Item actions={t.status === 'IN_PROGRESS' ? [] : [<Button key="v" size="small" type="link" onClick={() => go(t.attemptId)}>Xem kết quả</Button>]}>
            <Space wrap>
              <span>Lần {t.attemptNo}</span>
              <LabelTag map={ATTEMPT_STATUS} code={t.status} />
              {t.score != null && <strong>{fmtScore(t.score)} điểm</strong>}
              {t.status !== 'IN_PROGRESS' && <PassTag passed={t.passed} />}
              <Typography.Text type="secondary">{fmtDateTime(t.submittedAt ?? t.startedAt)}</Typography.Text>
            </Space>
          </List.Item>
        )} />
      )}
    </Space>
  )
}

/** Bài tập (FR04-12): yêu cầu, hạn nộp, nộp tệp, các lần nộp cùng điểm và nhận xét. */
function AssignmentActivity({ enrollmentId, a }: { enrollmentId: number; a: LearnActivity }) {
  const { data, isLoading } = useAssignment(enrollmentId, a.activityId)
  const submit = useSubmitAssignment(enrollmentId, a.activityId)
  const { message } = App.useApp()
  if (isLoading || !data) return <Spin />
  const upload = (file: File) => {
    submit.mutate(file, {
      onSuccess: () => message.success('Đã nộp bài'),
      onError: (e) => message.error((e as ApiError).message),
    })
    return false
  }
  return (
    <Space direction="vertical" style={{ width: '100%' }}>
      {data.instructions && <Card size="small" title="Yêu cầu"><Typography.Paragraph style={{ whiteSpace: 'pre-line', margin: 0 }}>{data.instructions}</Typography.Paragraph></Card>}
      <Facts items={[
        ['Hạn nộp', data.dueDate ? fmtDate(data.dueDate) : 'Không có'],
        ['Điểm đạt', `${data.passScore ?? 0}/100`],
        ['Nộp lại', data.allowResubmit ? 'Được phép' : 'Không'],
        ['Điểm cao nhất', data.bestScore == null ? 'Chưa chấm' : <>{fmtScore(data.bestScore)} <PassTag passed={data.passed} /></>],
      ]} />
      {data.submitBlock
        ? <Alert type="info" showIcon message={data.submitBlock} />
        : <Upload.Dragger accept={data.allowedExtensions.join(',')} maxCount={1} showUploadList={false} beforeUpload={upload}
            disabled={submit.isPending}>
          <p className="ant-upload-drag-icon"><InboxOutlined /></p>
          <p>{submit.isPending ? 'Đang nộp' : data.submissions.length > 0 ? 'Kéo thả hoặc bấm để nộp lại' : 'Kéo thả hoặc bấm để chọn tệp bài làm'}</p>
          <p className="ant-upload-hint">Loại tệp: {data.allowedExtensions.join(', ')}</p>
        </Upload.Dragger>}
      {data.submissions.length > 0 && (
        <List size="small" header={<strong>Bài đã nộp</strong>} dataSource={data.submissions} renderItem={(s) => (
          <List.Item>
            <Space direction="vertical" size={2} style={{ width: '100%' }}>
              <Space wrap>
                <span>Lần {s.submissionNo}</span>
                <a href={submissionFileUrl(s.submissionId)} target="_blank" rel="noreferrer"><DownloadOutlined /> {s.fileName}</a>
                <LabelTag map={SUBMISSION_STATUS} code={s.status} />
                {s.isLate && <StatusTag tone="warning">Nộp muộn</StatusTag>}
                <Typography.Text type="secondary">{fmtDateTime(s.submittedAt)}</Typography.Text>
              </Space>
              {s.status === 'GRADED' && <Space wrap>
                <strong>{fmtScore(s.score)} điểm</strong>
                <PassTag passed={(s.score ?? 0) >= (data.passScore ?? 0)} />
                {s.gradedByName && <Typography.Text type="secondary">chấm bởi {s.gradedByName}</Typography.Text>}
              </Space>}
              {s.feedback && <Typography.Paragraph style={{ whiteSpace: 'pre-line', margin: 0 }}>Nhận xét: {s.feedback}</Typography.Paragraph>}
            </Space>
          </List.Item>
        )} />
      )}
    </Space>
  )
}

function SessionActivity({ a }: { a: LearnActivity }) {
  if (a.sessions.length === 0) return <Alert type="info" showIcon message="Lớp chưa xếp lịch cho buổi học này." />
  return (
    <Space direction="vertical" style={{ width: '100%' }}>
      <Typography.Text type="secondary">
        {a.requireAttendance
          ? 'Hoàn thành khi giảng viên ghi nhận bạn có mặt ở một buổi của hoạt động này.'
          : 'Buổi học không yêu cầu điểm danh; hoàn thành khi buổi đã diễn ra.'}
      </Typography.Text>
    <List size="small" dataSource={a.sessions} renderItem={(s) => (
      <List.Item>
        <Space direction="vertical" size={2}>
          <Space wrap>
            <strong>{fmtDateTime(s.startTime)} – {fmtDateTime(s.endTime).slice(11)}</strong>
            <LabelTag map={SESSION_STATUS} code={s.status} />
            {s.attendanceStatus && <LabelTag map={ATTENDANCE_STATUS} code={s.attendanceStatus} />}
          </Space>
          {s.location && <span><EnvironmentOutlined /> {s.location}</span>}
          {s.meetingUrl && <a href={s.meetingUrl} target="_blank" rel="noreferrer"><LinkOutlined /> Tham gia trực tuyến</a>}
          {s.preparation && <Typography.Text type="secondary">Chuẩn bị: {s.preparation}</Typography.Text>}
        </Space>
      </List.Item>
    )} />
    </Space>
  )
}
