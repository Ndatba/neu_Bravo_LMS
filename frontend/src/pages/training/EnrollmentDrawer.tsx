import { Alert, Button, Descriptions, Drawer, Skeleton, Typography } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { Link } from 'react-router-dom'
import { useEnrollment } from '../../api/training'
import { useActiveRole } from '../../auth/activeRole'
import type { EnrollmentDetail } from '../../api/types'
import DueDate from '../../components/DueDate'
import ProgressCell from '../../components/ProgressCell'
import { LabelTag } from '../../components/StatusTag'
import { fmtScore } from '../../lib/format'
import {
  ACTIVITY_TYPES, ATTEMPT_STATUS, ATTENDANCE_STATUS, AUDIT_ACTIONS, ENROLLMENT_STATUS, PROGRESS_STATUS, RESULT_STATUS, SUBMISSION_STATUS,
} from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'

type Activity = EnrollmentDetail['activities'][number]
const RECORD_STATUS: Record<string, typeof ATTEMPT_STATUS> = { QUIZ: ATTEMPT_STATUS, ASSIGNMENT: SUBMISSION_STATUS, SESSION: ATTENDANCE_STATUS }

/** Chi tiết một ghi danh (QL-08): nguồn, tiến độ từng hoạt động với các lần làm/nộp/điểm danh, kết quả và nhật ký. Chỉ xem. */
export default function EnrollmentDrawer({ id, onClose }: { id?: number; onClose: () => void }) {
  const { data, error, refetch } = useEnrollment(id)
  const isTm = useActiveRole() === 'TM'
  const e = data?.info
  const result = e?.result
    ? [RESULT_STATUS[e.result]?.[0] ?? e.result, e.finalScore != null && `${fmtScore(e.finalScore)} điểm`, e.completedAt && fmtDateTime(e.completedAt)].filter(Boolean).join(' · ')
    : 'Chưa có kết quả'
  const columns: ColumnsType<Activity> = [
    {
      title: 'Hoạt động',
      render: (_, a) => <>{a.title}<div className="bravo-sub">{ACTIVITY_TYPES[a.activityType]}{!a.isRequired && ' · tự chọn'}</div></>,
    },
    { title: 'Trạng thái', width: 150, render: (_, a) => <LabelTag map={PROGRESS_STATUS} code={a.status} /> },
    {
      title: 'Lần làm, nộp, điểm danh', width: 300,
      render: (_, a) => a.records.length === 0 ? '—' : a.records.map((r, i) => (
        <div key={i}>
          {r.no && `Lần ${r.no}: `}{RECORD_STATUS[a.activityType]?.[r.status]?.[0] ?? r.status}{r.score != null && `, ${fmtScore(r.score)} điểm`}
          <span className="bravo-sub"> · {fmtDateTime(r.at)}</span>
        </div>
      )),
    },
  ]
  return (
    <Drawer open={!!id} onClose={onClose} width="min(860px, 100vw)" destroyOnHidden
      title={e ? `${e.fullName} – ${e.courseCode}` : 'Chi tiết ghi danh'}>
      {error ? <Alert type="error" showIcon message={error.message} action={<Button size="small" onClick={() => refetch()}>Thử lại</Button>} />
        : !data || !e ? <Skeleton active /> : (
          <div className="bravo-stack">
            <Descriptions size="small" column={{ xs: 1, md: 2, xl: 2, xxl: 2 }} items={[
              { key: 'user', label: 'Nhân viên', children: isTm ? <Link to={`/manage/profiles/${e.userId}`}>{e.employeeCode} – {e.fullName}</Link> : `${e.employeeCode} – ${e.fullName}` },
              { key: 'org', label: 'Đơn vị', children: [e.departmentName, e.positionName].filter(Boolean).join(' · ') || '—' },
              { key: 'course', label: 'Khóa đào tạo', children: `${e.courseCode} – ${e.courseName} (phiên bản ${e.versionNo})` },
              { key: 'class', label: 'Lớp', children: e.classId ? <Link to={`/classes/${e.classId}`}>{e.classCode}</Link> : 'Không có (tự học)' },
              { key: 'source', label: 'Nguồn', children: e.sourceLabel },
              { key: 'at', label: 'Ghi danh lúc', children: fmtDateTime(e.enrolledAt) },
              { key: 'due', label: 'Hạn', children: <DueDate date={e.dueDate} overdue={e.isOverdue} none="Không hạn" /> },
              { key: 'status', label: 'Trạng thái', children: <LabelTag map={ENROLLMENT_STATUS} code={e.status} /> },
              { key: 'progress', label: 'Tiến độ', children: <ProgressCell value={e.progressPercent} done={e.status === 'COMPLETED'} width={160} /> },
              { key: 'result', label: 'Kết quả', children: result },
              ...(data.paths.length ? [{ key: 'paths', label: 'Dùng cho chương trình', children: data.paths.map((p) => `${p.code} – ${p.name}`).join('; ') }] : []),
            ]} />
            <Typography.Title level={2} className="bravo-card-title">Hoạt động</Typography.Title>
            <DataTable size="small" rowKey="activityId" columns={columns} dataSource={data.activities} pagination={false} scroll={{ x: 680 }} />
            <Typography.Title level={2} className="bravo-card-title">Nhật ký</Typography.Title>
            {data.history.length === 0 ? <div className="bravo-sub">Chưa có thao tác đổi hạn, rút hoặc hủy.</div> : (
              <ul className="bravo-plain-list">
                {data.history.map((h, i) => (
                  <li key={i}>{AUDIT_ACTIONS[h.action] ?? h.action}{h.note && `: ${h.note}`}<div className="bravo-sub">{h.userName ?? 'Hệ thống'} · {fmtDateTime(h.createdAt)}</div></li>
                ))}
              </ul>
            )}
          </div>
        )}
    </Drawer>
  )
}
