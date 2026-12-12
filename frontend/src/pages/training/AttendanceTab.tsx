import { useEffect, useMemo, useState } from 'react'
import { Alert, App, Button, Descriptions, Input, Radio, Select, Spin, Table, Typography } from 'antd'
import EmptyState from '../../components/EmptyState'
import type { ColumnsType } from 'antd/es/table'
import { useAttendance, useSaveAttendance } from '../../api/blended'
import type { AttendanceLearner, ClassDetail } from '../../api/types'
import { LabelTag } from '../../components/StatusTag'
import { ATTENDANCE_STATUS, ENROLLMENT_STATUS, SESSION_STATUS } from '../../lib/labels'
import dayjs, { APP_TZ, fmtDateTime } from '../../lib/time'

const local = (v: string) => dayjs.utc(v).tz(APP_TZ)

/**
 * Điểm danh nhanh theo buổi (FR04-14, FR04-15): GV lớp hoặc QLĐT chọn buổi, ghi Có mặt/Vắng/Vắng có phép (kèm lý do) cho học viên
 * của lớp (BR-08). Mở từ 30 phút trước giờ học; lưu xong buổi chuyển "Đã diễn ra" và tiến độ học viên được xét lại.
 */
export default function AttendanceTab({ cls }: { cls: ClassDetail }) {
  const sessions = useMemo(() => cls.sessions.filter((s) => s.status !== 'CANCELLED'), [cls.sessions])
  // Mặc định: buổi gần nhất đã tới giờ, nếu chưa có thì buổi đầu tiên
  const defaultId = useMemo(() => {
    const now = dayjs()
    const started = sessions.filter((s) => dayjs.utc(s.startTime).subtract(30, 'minute').isBefore(now))
    return (started[started.length - 1] ?? sessions[0])?.sessionId
  }, [sessions])
  const [sessionId, setSessionId] = useState<number | undefined>(defaultId)
  useEffect(() => { if (!sessionId && defaultId) setSessionId(defaultId) }, [defaultId, sessionId])

  if (sessions.length === 0) return <EmptyState kind="calendar" description="Lớp chưa có buổi học." />
  return (
    <div className="bravo-stack">
      <Select aria-label="Buổi học" style={{ width: '100%', maxWidth: 560 }} value={sessionId} onChange={setSessionId}
        options={sessions.map((s) => ({
          value: s.sessionId,
          label: `${local(s.startTime).format('dd DD/MM/YYYY HH:mm')} – ${s.activityTitle}${s.attendanceCount ? ` · đã điểm danh ${s.attendanceCount}` : ''}`,
        }))} />
      {sessionId && <Sheet key={sessionId} classId={cls.classId} sessionId={sessionId} />}
    </div>
  )
}

type Mark = { status?: string; note?: string }

function Sheet({ classId, sessionId }: { classId: number; sessionId: number }) {
  const { data, isLoading, error } = useAttendance(classId, sessionId)
  const save = useSaveAttendance(classId, sessionId)
  const { message } = App.useApp()
  const [marks, setMarks] = useState<Record<number, Mark>>({})

  useEffect(() => {
    if (data) setMarks(Object.fromEntries(data.learners.map((l) => [l.enrollmentId, { status: l.status ?? undefined, note: l.note ?? undefined }])))
  }, [data])

  const dirty = !!data?.learners.some((l) => marks[l.enrollmentId]?.status && marks[l.enrollmentId].status !== l.status)
  useEffect(() => {
    if (!dirty) return
    const warn = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [dirty])

  if (isLoading) return <Spin />
  if (error || !data) return <Alert type="error" showIcon message={error?.message ?? 'Không tải được danh sách điểm danh'} />

  const set = (id: number, patch: Mark) => setMarks((m) => ({ ...m, [id]: { ...m[id], ...patch } }))
  const changed = data.learners.filter((l) => {
    const m = marks[l.enrollmentId]
    return m?.status && (m.status !== l.status || (m.note ?? '') !== (l.note ?? ''))
  })
  const unmarked = data.learners.filter((l) => !marks[l.enrollmentId]?.status).length
  const allPresent = () => setMarks((m) => Object.fromEntries(data.learners.map((l) => [l.enrollmentId, { ...m[l.enrollmentId], status: m[l.enrollmentId]?.status ?? 'PRESENT' }])))
  const noReason = (id: number) => marks[id]?.status === 'EXCUSED' && !marks[id]?.note?.trim()
  const missing = changed.filter((l) => noReason(l.enrollmentId)).length
  const submit = () => save.mutate(
    changed.map((l) => ({ enrollmentId: l.enrollmentId, status: marks[l.enrollmentId].status!, note: marks[l.enrollmentId].note?.trim() || null })),
    { onSuccess: () => message.success('Đã lưu điểm danh; tiến độ học viên đã được cập nhật') },
  )
  const present = data.learners.filter((l) => l.status === 'PRESENT').length

  const columns: ColumnsType<AttendanceLearner> = [
    { title: 'STT', width: 56, align: 'right', render: (_, __, i) => i + 1 },
    {
      title: 'Học viên',
      render: (_, l) => (
        <>
          <div>{l.fullName} {l.enrollmentStatus !== 'IN_PROGRESS' && l.enrollmentStatus !== 'NOT_STARTED' && <LabelTag map={ENROLLMENT_STATUS} code={l.enrollmentStatus} />}</div>
          <div className="bravo-sub">{l.employeeCode}{l.departmentName ? ` · ${l.departmentName}` : ''}</div>
        </>
      ),
    },
    {
      title: 'Tham dự', width: 290,
      render: (_, l) => (
        <Radio.Group size="small" optionType="button" buttonStyle="solid" disabled={!data.canRecord} aria-label={`Tham dự của ${l.fullName}`}
          value={marks[l.enrollmentId]?.status} onChange={(e) => set(l.enrollmentId, { status: e.target.value })}
          options={Object.entries(ATTENDANCE_STATUS).map(([value, [label]]) => ({ value, label }))} />
      ),
    },
    {
      title: 'Lý do, ghi chú', width: 260,
      render: (_, l) => (
        <Input size="small" maxLength={500} disabled={!data.canRecord} placeholder={marks[l.enrollmentId]?.status === 'EXCUSED' ? 'Nhập lý do vắng có phép' : 'Không bắt buộc'}
          status={noReason(l.enrollmentId) ? 'error' : undefined} aria-label={`Lý do, ghi chú cho ${l.fullName}`} value={marks[l.enrollmentId]?.note}
          onChange={(e) => set(l.enrollmentId, { note: e.target.value })} />
      ),
    },
    {
      title: 'Đã ghi', width: 160,
      render: (_, l) => l.recordedAt ? <div className="bravo-sub">{l.recordedByName}<br />{fmtDateTime(l.recordedAt)}</div> : '—',
    },
  ]

  return (
    <>
      <Descriptions size="small" column={{ xs: 1, md: 3 }}>
        <Descriptions.Item label="Buổi">{local(data.startTime).format('dd DD/MM/YYYY HH:mm')} – {local(data.endTime).format('HH:mm')}</Descriptions.Item>
        <Descriptions.Item label="Hoạt động">
          {data.activityTitle} ({data.requireAttendance ? 'bắt buộc điểm danh' : 'không bắt buộc điểm danh'})
        </Descriptions.Item>
        <Descriptions.Item label="Giảng viên"><span style={{ marginInlineEnd: 8 }}>{data.instructorName}</span><LabelTag map={SESSION_STATUS} code={data.sessionStatus} /></Descriptions.Item>
      </Descriptions>
      {!data.canRecord && data.block && <Alert type="info" showIcon message={data.block} />}
      {data.learners.length === 0 ? <EmptyState kind="people" description="Lớp chưa có học viên." /> : (
        <div>
          <Table rowKey="enrollmentId" size="small" pagination={false} columns={columns} dataSource={data.learners} scroll={{ x: 900 }} />
          <div className="bravo-save-bar">
            <Button disabled={!data.canRecord || unmarked === 0} onClick={allPresent}>
              Đánh dấu có mặt cho {unmarked} người chưa điểm danh
            </Button>
            <Button type="primary" disabled={!data.canRecord || changed.length === 0 || missing > 0} loading={save.isPending} onClick={submit}>
              Lưu điểm danh{changed.length ? ` (${changed.length})` : ''}
            </Button>
            {missing > 0
              ? <Typography.Text type="danger" role="status">Nhập lý do cho {missing} người vắng có phép để lưu.</Typography.Text>
              : <Typography.Text type="secondary">Tham dự: {present}/{data.learners.length}</Typography.Text>}
          </div>
        </div>
      )}
    </>
  )
}
