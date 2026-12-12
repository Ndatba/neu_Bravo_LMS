import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, Col, Descriptions, Form, Input, Modal, Radio, Row, Select, Space, Spin, Switch, Table, Tabs, Typography,
} from 'antd'
import { BranchesOutlined, EditOutlined, TeamOutlined } from '@ant-design/icons'
import {
  useCourse, useCourseHistory, useInstructorCandidates, useSetInstructors, useUpdateCourse, useWorkflow,
} from '../../api/courses'
import type { CourseDetail, UpdateCourseRequest, VersionSummary } from '../../api/types'
import { useActiveRole } from '../../auth/activeRole'
import HeaderActions from '../../components/HeaderActions'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import { AUDIT_ACTIONS, COURSE_STATUS, DELIVERY_HINT, DELIVERY_OPTIONS, VERSION_STATUS, deliveryMode } from '../../lib/labels'
import { menuParent } from '../../menu'
import { fmtDateTime } from '../../lib/time'
import EnrollmentTable from '../training/EnrollmentTable'
import { CategorySelect } from './CategoriesPage'

type Dialog = 'info' | 'instructors' | 'version' | 'archive'

/**
 * Chi tiết khóa đào tạo: thông tin chung, giảng viên phụ trách (FR02-03), các phiên bản. Khóa tự học có thêm tab Học viên (GV-02);
 * học viên khóa kết hợp xem ở từng lớp vì lớp được phân công riêng.
 */
export default function CourseDetailPage() {
  const id = Number(useParams().id)
  const { data: c, isLoading, error } = useCourse(id)
  // Menu "⋯" của danh sách khóa đào tạo mở sẵn hộp thoại tương ứng
  const { state } = useLocation() as { state?: { dialog?: Dialog } | null }
  const [dialog, setDialog] = useState<Dialog | null>(state?.dialog ?? null)
  const flow = useWorkflow(id)
  const navigate = useNavigate()
  const role = useActiveRole()
  const { modal, message } = App.useApp()
  const [params, setParams] = useSearchParams()

  if (isLoading) return <Spin />
  if (error || !c) return <Alert type="error" showIcon message={error?.message ?? 'Không tải được khóa đào tạo'} />

  const draft = c.versions.find((v) => v.status === 'DRAFT')
  const working = c.versions.find((v) => v.status === 'DRAFT' || v.status === 'PENDING')
  const archived = c.status === 'ARCHIVED'
  const selfPaced = c.deliveryMode === 'SELF_PACED'
  const tab = selfPaced && params.get('tab') === 'learners' ? 'learners' : 'info'

  return (
    <div className="bravo-stack">
      <PageHeader
        title={`${c.code} – ${c.name}`}
        parents={[menuParent(role, '/manage/courses', '/teach/courses')]}
        status={<LabelTag map={COURSE_STATUS} code={c.status} />}
        actions={<HeaderActions actions={[
          draft && { label: `Soạn nội dung v${draft.versionNo}`, primary: true, onClick: () => navigate(`/courses/${c.courseId}/versions/${draft.courseVersionId}`) },
          !working && !archived && { label: 'Tạo phiên bản mới', icon: <BranchesOutlined />, primary: true, onClick: () => setDialog('version') },
          c.canEditInfo && { label: 'Sửa thông tin', icon: <EditOutlined />, onClick: () => setDialog('info') },
          c.canAssignInstructors && !archived && { label: 'Ngừng hoạt động', danger: true, onClick: () => setDialog('archive') },
          c.canAssignInstructors && archived && {
            label: 'Khôi phục hoạt động', loading: flow.restore.isPending,
            onClick: () => modal.confirm({
              title: 'Khôi phục hoạt động của khóa đào tạo?', okText: 'Khôi phục',
              onOk: () => flow.restore.mutateAsync().then(() => message.success('Đã khôi phục khóa đào tạo')),
            }),
          },
        ]} />}
      />
      {archived && (
        <Alert type="warning" showIcon message="Khóa đào tạo đã ngừng hoạt động"
          description="Không đưa vào giao học hoặc mở đăng ký mới; kết quả học tập đã có vẫn được giữ và tra cứu được." />
      )}
      {selfPaced && (
        <Tabs className="bravo-route-tabs" aria-label="Các phần của khóa đào tạo" activeKey={tab}
          onChange={(k) => setParams(k === 'info' ? {} : { tab: k }, { replace: true })}
          items={[{ key: 'info', label: 'Thông tin và phiên bản' }, { key: 'learners', label: 'Học viên' }]} />
      )}
      {tab === 'learners' && <Card><EnrollmentTable courseId={c.courseId} canManage={role === 'TM'} showCourse={false} /></Card>}
      {tab === 'info' && <>
      <Card>
        <Descriptions column={{ xs: 1, md: 2 }} size="small">
          <Descriptions.Item label="Danh mục">{c.categoryName}</Descriptions.Item>
          <Descriptions.Item label="Hình thức">{deliveryMode(c.deliveryMode)}</Descriptions.Item>
          <Descriptions.Item label="Diễn đàn">
            {c.forumEnabled ? 'Bật' : 'Tắt'}{' · '}<Link to={`/forum/courses/${c.courseId}`}>Mở diễn đàn</Link>
          </Descriptions.Item>
          <Descriptions.Item label="Phù hợp với">{c.targetAudience ?? '—'}</Descriptions.Item>
          <Descriptions.Item label="Mô tả" span={2}><Typography.Paragraph style={{ whiteSpace: 'pre-wrap', margin: 0 }}>{c.description ?? '—'}</Typography.Paragraph></Descriptions.Item>
          <Descriptions.Item label="Mục tiêu" span={2}><Typography.Paragraph style={{ whiteSpace: 'pre-wrap', margin: 0 }}>{c.objectives ?? '—'}</Typography.Paragraph></Descriptions.Item>
        </Descriptions>
      </Card>
      {role === 'TM' && <DeploymentLinks course={c} />}

      <Row gutter={[16, 16]}>
        <Col xs={24} xl={7}>
          <Card title="Giảng viên"
            extra={c.canAssignInstructors && <Button icon={<TeamOutlined />} onClick={() => setDialog('instructors')}>Phân công</Button>}>
            {c.instructors.length === 0
              ? <Typography.Text type="secondary">Chưa phân công giảng viên.</Typography.Text>
              : c.instructors.map((i) => (
                <div key={i.userId} style={{ padding: '4px 0' }}>
                  {i.fullName}{i.isPrimary && ' (chính)'}
                  <div className="bravo-sub">{i.username}</div>
                </div>
              ))}
          </Card>
        </Col>
        <Col xs={24} xl={17}>
          <Card title="Phiên bản">
            <Table<VersionSummary>
              rowKey="courseVersionId"
              size="small"
              pagination={false}
              dataSource={c.versions}
              scroll={{ x: 640 }}
              columns={[
                { title: 'Bản', dataIndex: 'versionNo', width: 60, render: (v) => `v${v}` },
                {
                  title: 'Trạng thái', dataIndex: 'status', width: 130,
                  render: (s: string) => <LabelTag map={VERSION_STATUS} code={s} />,
                },
                { title: 'Thời lượng', dataIndex: 'estimatedHours', width: 100, align: 'right', render: (h) => (h ? `${h} giờ` : '—') },
                { title: 'Xuất bản lúc', dataIndex: 'publishedAt', width: 150, render: (v) => fmtDateTime(v) || '—' },
                {
                  title: 'Ghi chú', key: 'note', ellipsis: true,
                  render: (_, v) => v.changeNote ?? (v.status === 'DRAFT' && v.reviewNote ? `Cần sửa: ${v.reviewNote}` : '—'),
                },
                {
                  title: 'Thao tác', width: 120, align: 'right',
                  render: (_, v) => <Link to={`/courses/${c.courseId}/versions/${v.courseVersionId}`}>{v.status === 'DRAFT' ? 'Soạn' : 'Xem nội dung'}</Link>,
                },
              ]}
            />
          </Card>
        </Col>
      </Row>
      <HistoryCard courseId={c.courseId} />
      </>}

      {dialog === 'version' && !working && !archived && <NewVersionModal courseId={c.courseId} onClose={() => setDialog(null)} />}
      {dialog === 'archive' && c.canAssignInstructors && !archived && <ArchiveModal courseId={c.courseId} onClose={() => setDialog(null)} />}
      {dialog === 'info' && c.canEditInfo && <EditCourseModal course={c} onClose={() => setDialog(null)} />}
      {dialog === 'instructors' && c.canAssignInstructors && <InstructorsModal course={c} onClose={() => setDialog(null)} />}
    </div>
  )
}

/** Triển khai của khóa (QLĐT): đường dẫn tới đợt giao, lớp, ghi danh đã lọc sẵn theo khóa. */
function DeploymentLinks({ course: c }: { course: CourseDetail }) {
  const published = c.versions.some((v) => v.status === 'PUBLISHED') && c.status === 'ACTIVE'
  const selfPaced = c.deliveryMode === 'SELF_PACED'
  const code = encodeURIComponent(c.code)
  return (
    <Card title="Triển khai" extra={published && (selfPaced
      ? <Link to={`/manage/assign/new?kind=COURSE&courseId=${c.courseId}`}>Giao khóa này</Link>
      : <Link to="/manage/classes" state={{ create: c.versions.find((v) => v.status === 'PUBLISHED')?.courseVersionId }}>Tạo lớp</Link>)}>
      {!published && <div className="bravo-sub" style={{ marginBottom: 8 }}>Khóa chưa có phiên bản xuất bản nên chưa giao học, mở đăng ký hoặc tạo lớp được.</div>}
      <Space size={24} wrap>
        <Link to={`/manage/assign?q=${code}`}>Đợt giao học</Link>
        <Link to={`/manage/assign?tab=open&q=${code}`}>Đợt mở đăng ký</Link>
        {!selfPaced && <Link to={`/manage/classes?courseId=${c.courseId}`}>Lớp của khóa</Link>}
        <Link to={`/manage/enrollments?courseId=${c.courseId}`}>Ghi danh</Link>
      </Space>
    </Card>
  )
}

function EditCourseModal({ course, onClose }: { course: CourseDetail; onClose: () => void }) {
  const [form] = Form.useForm<UpdateCourseRequest>()
  const update = useUpdateCourse(course.courseId)
  const { message } = App.useApp()
  return (
    <Modal open title="Sửa thông tin khóa đào tạo" okText="Lưu" onOk={form.submit} confirmLoading={update.isPending}
      onCancel={onClose} destroyOnHidden width={640}>
      <Form form={form} layout="vertical" initialValues={course}
        onFinish={(v) => update.mutate(v, {
          onSuccess: () => {
            message.success('Đã lưu')
            onClose()
          },
        })}>
        <Form.Item name="name" label="Tên khóa đào tạo" rules={[{ required: true, max: 250 }]}><Input /></Form.Item>
        <Space.Compact block>
          <Form.Item name="categoryId" label="Danh mục" rules={[{ required: true }]} style={{ flex: 1, marginRight: 8 }}>
            <CategorySelect />
          </Form.Item>
          <Form.Item name="deliveryMode" label="Hình thức" style={{ flex: 1 }}
            extra={course.deliveryModeLocked ? 'Khóa đã xuất bản không đổi được hình thức.' : DELIVERY_HINT}>
            <Select options={DELIVERY_OPTIONS} disabled={course.deliveryModeLocked} />
          </Form.Item>
        </Space.Compact>
        <Form.Item name="description" label="Mô tả"><Input.TextArea rows={3} /></Form.Item>
        <Form.Item name="objectives" label="Mục tiêu"><Input.TextArea rows={3} /></Form.Item>
        <Form.Item name="targetAudience" label="Phù hợp với" extra="Chỉ để giới thiệu, không tự giao học. Học viên được chọn khi giao học hoặc mở đăng ký." rules={[{ max: 500 }]}><Input placeholder="Ví dụ: nhân viên triển khai mới" /></Form.Item>
        <Form.Item name="forumEnabled" label="Diễn đàn khóa đào tạo" valuePropName="checked"><Switch /></Form.Item>
      </Form>
    </Modal>
  )
}

function InstructorsModal({ course, onClose }: { course: CourseDetail; onClose: () => void }) {
  const { data: candidates = [], isLoading } = useInstructorCandidates()
  const setInstructors = useSetInstructors(course.courseId)
  const [ids, setIds] = useState<number[]>(course.instructors.map((i) => i.userId))
  const [primary, setPrimary] = useState<number | undefined>(course.instructors.find((i) => i.isPrimary)?.userId)
  const { message } = App.useApp()
  const nameOf = (id: number) => candidates.find((c) => c.userId === id)?.fullName
    ?? course.instructors.find((i) => i.userId === id)?.fullName ?? `#${id}`

  return (
    <Modal open title="Phân công giảng viên nội dung" okText="Lưu" confirmLoading={setInstructors.isPending} onCancel={onClose}
      onOk={() => setInstructors.mutate(ids.map((userId) => ({ userId, isPrimary: userId === primary })), {
        onSuccess: () => {
          message.success('Đã cập nhật phân công; giảng viên mới nhận được thông báo')
          onClose()
        },
      })}>
      <Typography.Paragraph type="secondary">
        Chỉ chọn được tài khoản có vai trò Giảng viên. Giảng viên được phân công thấy khóa và soạn được nội dung bản Nháp.
      </Typography.Paragraph>
      <Select
        mode="multiple"
        style={{ width: '100%' }}
        loading={isLoading}
        value={ids}
        optionFilterProp="label"
        placeholder="Chọn giảng viên"
        aria-label="Giảng viên"
        options={candidates.map((c) => ({ value: c.userId, label: `${c.fullName} (${c.username})` }))}
        onChange={(v: number[]) => {
          setIds(v)
          if (primary && !v.includes(primary)) setPrimary(undefined)
        }}
      />
      {ids.length > 0 && (
        <div style={{ marginTop: 16 }}>
          <Typography.Text strong id="primary-label">Phụ trách chính</Typography.Text>
          <Radio.Group aria-labelledby="primary-label" value={primary} onChange={(e) => setPrimary(e.target.value)} style={{ display: 'flex', flexDirection: 'column', gap: 4, marginTop: 8 }}>
            {ids.map((id) => <Radio key={id} value={id}>{nameOf(id)}</Radio>)}
          </Radio.Group>
        </div>
      )}
    </Modal>
  )
}

/** Lịch sử tạo phiên bản, gửi duyệt, trả về, xuất bản (đọc từ AuditLogs). */
function HistoryCard({ courseId }: { courseId: number }) {
  const { data, isLoading } = useCourseHistory(courseId)
  return (
    <Card title="Lịch sử kiểm duyệt">
      <Table
        rowKey={(_, i) => String(i)}
        size="small"
        loading={isLoading}
        dataSource={data}
        pagination={data && data.length > 10 ? { pageSize: 10, size: 'small' } : false}
        scroll={{ x: 640 }}
        locale={{ emptyText: 'Chưa có thao tác nào.' }}
        columns={[
          { title: 'Thời điểm', dataIndex: 'at', width: 140, render: fmtDateTime },
          { title: 'Bản', dataIndex: 'versionNo', width: 60, render: (v) => (v ? `v${v}` : '—') },
          { title: 'Thao tác', dataIndex: 'action', width: 150, render: (a: string) => AUDIT_ACTIONS[a] ?? a },
          { title: 'Người thực hiện', dataIndex: 'userName', width: 170, render: (v) => v || '—' },
          { title: 'Ghi chú', dataIndex: 'note', render: (n) => <span style={{ whiteSpace: 'pre-wrap' }}>{n || '—'}</span> },
        ]}
      />
    </Card>
  )
}

function NewVersionModal({ courseId, onClose }: { courseId: number; onClose: () => void }) {
  const [form] = Form.useForm<{ changeNote?: string }>()
  const flow = useWorkflow(courseId)
  const navigate = useNavigate()
  return (
    <Modal open title="Tạo phiên bản mới" okText="Tạo phiên bản" onOk={form.submit}
      confirmLoading={flow.newVersion.isPending} onCancel={onClose} destroyOnHidden>
      <Typography.Paragraph type="secondary">
        Phiên bản mới sao chép toàn bộ chương, hoạt động, câu hỏi từ bản đang xuất bản và ở trạng thái Nháp.
        Người đang học bản cũ không bị ảnh hưởng.
      </Typography.Paragraph>
      <Form form={form} layout="vertical"
        onFinish={(v) => flow.newVersion.mutate(v.changeNote?.trim() || undefined, {
          onSuccess: (nv) => navigate(`/courses/${courseId}/versions/${nv.courseVersionId}`),
        })}>
        <Form.Item name="changeNote" label="Ghi chú thay đổi"><Input.TextArea rows={3} maxLength={1000} autoFocus /></Form.Item>
      </Form>
    </Modal>
  )
}

function ArchiveModal({ courseId, onClose }: { courseId: number; onClose: () => void }) {
  const [form] = Form.useForm<{ reason: string }>()
  const flow = useWorkflow(courseId)
  const { message } = App.useApp()
  return (
    <Modal open title="Ngừng hoạt động khóa đào tạo" okText="Ngừng hoạt động" okButtonProps={{ danger: true }}
      onOk={form.submit} confirmLoading={flow.archive.isPending} onCancel={onClose} destroyOnHidden>
      <Typography.Paragraph type="secondary">
        Khóa sẽ không được giao học hoặc mở đăng ký mới. Ghi danh và kết quả đã có vẫn giữ nguyên. Có thể khôi phục sau.
      </Typography.Paragraph>
      <Form form={form} layout="vertical"
        onFinish={(v) => flow.archive.mutate(v.reason.trim(), { onSuccess: () => { message.success('Đã ngừng hoạt động khóa đào tạo'); onClose() } })}>
        <Form.Item name="reason" label="Lý do" rules={[{ required: true, whitespace: true }]}><Input.TextArea rows={3} maxLength={1000} autoFocus /></Form.Item>
      </Form>
    </Modal>
  )
}
