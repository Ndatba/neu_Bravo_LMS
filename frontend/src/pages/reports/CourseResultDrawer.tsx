import { Col, Drawer, Row, Skeleton, Space, Statistic, Typography } from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { useCourseResult, type ReportFilter } from '../../api/reports'
import type { ActivityResultRow, CourseResultLearner } from '../../api/types'
import { LabelTag } from '../../components/StatusTag'
import { fmtRate, fmtScore } from '../../lib/format'
import { ENROLLMENT_STATUS } from '../../lib/labels'
import { fmtDateTime } from '../../lib/time'
import ExportButtons from './ExportButtons'

/** Kết quả một khóa: số liệu chung, từng quiz/bài tập, từng học viên. GV mở được khóa tự học phụ trách nhưng không có nút xuất. */
export default function CourseResultDrawer({ courseId, filter, onClose, canExport = true }: {
  courseId?: number; filter: ReportFilter; onClose: () => void; canExport?: boolean
}) {
  const { data, isLoading } = useCourseResult(courseId, filter)
  const actCols: ColumnsType<ActivityResultRow> = [
    { title: 'Hoạt động', render: (_, a) => <>{a.title}<div className="bravo-sub">Phiên bản {a.versionNo}{a.isRequired ? ' · bắt buộc' : ' · tự chọn'}</div></> },
    { title: 'Loại', dataIndex: 'activityType', render: (t: string) => (t === 'QUIZ' ? 'Bài kiểm tra' : 'Bài tập') },
    { title: 'Đã làm', align: 'right', render: (_, a) => `${a.attempted}/${a.learners}` },
    { title: 'Có điểm', dataIndex: 'scored', align: 'right' },
    { title: 'Điểm TB', dataIndex: 'averageScore', align: 'right', render: fmtScore },
    { title: 'Tỷ lệ đạt', align: 'right', render: (_, a) => fmtRate(a.passRate) },
    { title: 'Nộp muộn', dataIndex: 'late', align: 'right' },
  ]
  const learnerCols: ColumnsType<CourseResultLearner> = [
    { title: 'Học viên', render: (_, l) => <>{l.fullName}<div className="bravo-sub">{l.employeeCode}</div></> },
    { title: 'Phòng ban', dataIndex: 'departmentName' },
    { title: 'Phiên bản, lớp', render: (_, l) => `${l.versionNo}${l.classCode ? ` · ${l.classCode}` : ''}` },
    { title: 'Trạng thái', render: (_, l) => <><LabelTag map={ENROLLMENT_STATUS} code={l.status} />{l.isOverdue && <div className="bravo-sub bravo-danger">Quá hạn</div>}</> },
    { title: 'Tiến độ', dataIndex: 'progressPercent', align: 'right', render: fmtRate },
    { title: 'Điểm', dataIndex: 'finalScore', align: 'right', render: fmtScore },
    { title: 'Hoàn thành lúc', dataIndex: 'completedAt', render: (v?: string) => fmtDateTime(v) || '—' },
  ]
  return (
    <Drawer open={!!courseId} onClose={onClose} width="min(960px, 100vw)" destroyOnHidden
      title={data ? `Kết quả khóa ${data.courseCode} – ${data.courseName}` : 'Kết quả khóa đào tạo'}
      extra={canExport && courseId && <Space><ExportButtons path={`/api/reports/results/courses/${courseId}/export`} params={filter} /></Space>}>
      {isLoading || !data ? <Skeleton active /> : (
        <div className="bravo-stack">
          <Row gutter={[16, 16]}>
            <Col xs={12} md={6}><Statistic title="Ghi danh" value={data.summary.total} /></Col>
            <Col xs={12} md={6}><Statistic title="Tỷ lệ hoàn thành" value={fmtRate(data.summary.completionRate)} /></Col>
            <Col xs={12} md={6}><Statistic title="Tỷ lệ đạt" value={fmtRate(data.summary.passRate)} /></Col>
            <Col xs={12} md={6}><Statistic title="Điểm TB" value={fmtScore(data.summary.averageScore)} /></Col>
          </Row>
          <Typography.Title level={2} className="bravo-card-title">Bài kiểm tra và bài tập</Typography.Title>
          <DataTable size="small" rowKey="activityId" dataSource={data.activities} columns={actCols} pagination={false} scroll={{ x: 700 }}
            locale={{ emptyText: 'Khóa không có bài kiểm tra hay bài tập.' }} />
          <Typography.Title level={2} className="bravo-card-title">Học viên</Typography.Title>
          <DataTable size="small" rowKey="enrollmentId" dataSource={data.learners} columns={learnerCols} pagination={{ pageSize: 20, hideOnSinglePage: true }} scroll={{ x: 800 }} />
        </div>
      )}
    </Drawer>
  )
}
