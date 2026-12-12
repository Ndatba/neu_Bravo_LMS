import { useLayoutEffect, useRef, useState, type CSSProperties } from 'react'
import { useNavigate, Link } from 'react-router-dom'
import { Button, Card, Progress } from 'antd'
import { CheckOutlined, FlagOutlined, LockOutlined, TrophyOutlined } from '@ant-design/icons'
import type { TaskPath, TaskPathCourse } from '../../api/types'
import DueDate from '../../components/DueDate'
import ProgressCell from '../../components/ProgressCell'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { fmtRate } from '../../lib/format'
import { ENROLLMENT_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'

/** Chưa hoàn thành trước, trong đó hạn gần nhất (kể cả đã qua) trước; không hạn sau cùng. */
export const byUrgency = (a: TaskPath, b: TaskPath) =>
  Number(a.isCompleted) - Number(b.isCompleted) || (a.dueDate ?? '9999').localeCompare(b.dueDate ?? '9999')

/** Khóa phải chờ: máy chủ đang khóa, hoặc khóa học trước chưa đạt. */
const isWaiting = (p: TaskPath, c: TaskPathCourse) =>
  !c.isPassed && (c.isLocked || (!!c.prerequisiteCode && p.courses.some((o) => o.code === c.prerequisiteCode && !o.isPassed)))

/** Chặng hiện tại: khóa đang học dở trước, rồi khóa bắt buộc đầu tiên học được, sau cùng mới đến khóa tự chọn. */
const currentOf = (p: TaskPath) => {
  const open = p.isCompleted ? [] : p.courses.filter((c) => !c.isPassed && !isWaiting(p, c))
  return open.find((c) => c.currentStatus === 'IN_PROGRESS') ?? open.find((c) => c.isRequired) ?? open[0]
}

/** Số chặng mỗi hàng theo bề rộng thẻ; chọn 3 hoặc 4 sao cho hàng cuối ít bị lẻ. */
const columnsFor = (width: number, stops: number) =>
  width < 520 ? 1 : width < 760 ? 2 : width >= 980 && (stops === 4 || (stops > 6 && stops !== 9)) ? 4 : 3

/**
 * Một chương trình được giao, vẽ thành chặng đường: mỗi khóa một chặng theo thứ tự học, đường uốn lượn và vòng qua lại giữa các hàng, đích ở cuối.
 * Đoạn đường đã qua liền nét, chưa tới nét đứt; trạng thái luôn có biểu tượng và chữ. Tiến độ theo khóa bắt buộc được công nhận (BR-16).
 */
export default function PathCard({ p }: { p: TaskPath }) {
  const ref = useRef<HTMLOListElement>(null)
  const [width, setWidth] = useState(0)
  useLayoutEffect(() => {
    const el = ref.current!
    const measure = () => setWidth(el.clientWidth)
    measure()
    const watch = new ResizeObserver(measure)
    watch.observe(el)
    return () => watch.disconnect()
  }, [])
  const cols = columnsFor(width, p.courses.length + 1)
  const current = currentOf(p)
  const left = p.requiredCount - p.passedRequiredCount

  // Hàng lẻ đi từ trái sang, hàng chẵn vòng ngược lại, cột chẵn thấp hơn một bậc; thứ tự trong mã vẫn là thứ tự học
  const columnOf = (i: number) => (Math.floor(i / cols) % 2 ? cols - (i % cols) : (i % cols) + 1)
  const place = (i: number): CSSProperties => ({ gridRow: Math.floor(i / cols) + 1, gridColumn: columnOf(i) })
  const dip = (i: number) => (columnOf(i) % 2 ? '' : 'is-low')
  const road = (i: number) => {
    if (cols === 1) return <span className="bravo-road is-down" aria-hidden />
    const back = Math.floor(i / cols) % 2 === 1
    if (i % cols === cols - 1) return <span className={`bravo-road ${back ? 'is-turn-left' : 'is-turn-right'}`} aria-hidden />
    const down = Math.min(columnOf(i), columnOf(i + 1)) % 2 === 1
    return (
      <svg className={`bravo-road-curve ${back ? 'is-left' : 'is-right'}`} viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden>
        <path d={down ? 'M0 0C50 0 50 100 100 100' : 'M0 100C50 100 50 0 100 0'} />
      </svg>
    )
  }

  return (
    <Card title={`${p.code} – ${p.name}`}
      extra={p.isCompleted ? <StatusTag tone="success">Hoàn thành</StatusTag> : <span>{p.dueDate && 'Hạn '}<DueDate date={p.dueDate} overdue={p.isOverdue} none="Không hạn" /></span>}>
      <div className="bravo-trail-summary">
        <Progress type="circle" size={64} strokeWidth={9} percent={Number(p.percent)} status={p.isCompleted ? 'success' : 'normal'} format={() => fmtRate(p.percent)} />
        <div>
          <strong>{p.isCompleted ? 'Bạn đã hoàn thành chương trình' : current ? `Chặng tiếp theo: ${current.name}` : 'Chưa có khóa nào học được ngay'}</strong>
          <div className="bravo-sub">Đã đạt {p.passedRequiredCount}/{p.requiredCount} khóa bắt buộc · giao ngày {fmtDateTime(p.assignedAt).slice(0, 10)}</div>
        </div>
      </div>
      <ol ref={ref} className={`bravo-trail ${cols === 1 ? 'is-single' : ''}`} style={{ '--trail-cols': cols } as CSSProperties}>
        {p.courses.map((c, i) => {
          const waiting = isWaiting(p, c)
          const state = c.isPassed ? 'is-done' : c === current ? 'is-current' : waiting ? 'is-waiting' : ''
          return (
            <li key={c.courseId} className={`${state} ${dip(i)}`} style={place(i)} aria-current={c === current ? 'step' : undefined}>
              {road(i)}
              <span className="bravo-trail-stop" aria-hidden>{c.isPassed ? <CheckOutlined /> : c.isLocked ? <LockOutlined /> : i + 1}</span>
              <Stop c={c} current={c === current} waiting={waiting} />
            </li>
          )
        })}
        <li className={`bravo-trail-end ${p.isCompleted ? 'is-done' : ''} ${dip(p.courses.length)}`} style={place(p.courses.length)}>
          <span className="bravo-trail-stop" aria-hidden>{p.isCompleted ? <TrophyOutlined /> : <FlagOutlined />}</span>
          <div>
            <strong>Đích</strong>
            <div className="bravo-sub">{p.isCompleted ? 'Đã về đích' : left > 0 ? `Còn ${left} khóa bắt buộc` : 'Đang chờ ghi nhận hoàn thành'}</div>
          </div>
        </li>
      </ol>
    </Card>
  )
}

function Stop({ c, current, waiting }: { c: TaskPathCourse; current: boolean; waiting: boolean }) {
  const navigate = useNavigate()
  const started = c.currentStatus !== 'NOT_STARTED'
  const verb = started ? 'Học tiếp' : 'Bắt đầu'
  return (
    <div className="bravo-trail-card">
      {current && <span className="bravo-trail-here">Bạn đang ở đây</span>}
      <div className="bravo-trail-name">
        {c.currentEnrollmentId ? <Link to={`/learn/${c.currentEnrollmentId}`}>{c.name}</Link> : c.name}
      </div>
      <div className="bravo-sub">
        {[c.code, deliveryMode(c.deliveryMode), c.classCode && `Lớp ${c.classCode}`, !c.isRequired && 'tự chọn'].filter(Boolean).join(' · ')}
      </div>
      {c.isPassed ? (
        <div>
          <StatusTag tone="success">Đạt{c.passedAt ? ` ${fmtDate(c.passedAt)}` : ''}</StatusTag>
          {c.isRecognizedFromOther && <div className="bravo-sub">Công nhận kết quả đã có</div>}
        </div>
      ) : (
        <>
          {c.currentEnrollmentId && <div><LabelTag map={ENROLLMENT_STATUS} code={c.currentStatus} /></div>}
          {c.currentEnrollmentId && started && <ProgressCell value={c.currentProgress} />}
          {(c.waiting || waiting) && <div className="bravo-sub">{c.waiting ?? `Học sau ${c.prerequisiteCode}`}</div>}
        </>
      )}
      {c.currentEnrollmentId ? (
        <Button className="bravo-trail-action" type={current ? 'primary' : 'default'} disabled={c.isLocked} aria-label={`${verb} ${c.code}`}
          onClick={() => navigate(`/learn/${c.currentEnrollmentId}`)}>{verb}</Button>
      ) : !c.isPassed && c.deliveryMode === 'BLENDED' && (
        <Button className="bravo-trail-action" type={current ? 'primary' : 'default'} aria-label={`Xem lớp của ${c.code}`} onClick={() => navigate(`/explore/${c.courseId}`)}>Xem lớp</Button>
      )}
    </div>
  )
}
