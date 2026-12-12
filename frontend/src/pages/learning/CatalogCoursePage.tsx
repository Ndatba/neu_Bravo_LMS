import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, Col, Descriptions, Radio, Result, Row, Space, Spin, Typography,
} from 'antd'
import { EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import { useCatalogCourse, useRegister } from '../../api/learning'
import type { ApiError } from '../../api/http'
import type { CatalogClass, CatalogDetail } from '../../api/types'
import PageHeader from '../../components/PageHeader'
import { LabelTag } from '../../components/StatusTag'
import ActivityIcon from '../../components/ActivityIcon'
import { ACTIVITY_TYPES, CLASS_STATUS, deliveryMode } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'
import { RegisterStateTag } from './ExplorePage'

/** FR03-06, FR03-07 (AD03): chi tiết khóa trước khi đăng ký; Blended chọn lớp đang mở; xác nhận đăng ký. */
export default function CatalogCoursePage() {
  const courseId = Number(useParams().id)
  const { data, isLoading, error } = useCatalogCourse(courseId)
  const [classId, setClassId] = useState<number>()

  if (isLoading) return <Spin />
  if (error || !data) return <Result status="warning" title="Không xem được khóa đào tạo" subTitle={(error as Error)?.message} />
  const c = data.course
  const blended = c.deliveryMode === 'BLENDED'

  return (
    <div className="bravo-stack">
      <PageHeader title={`${c.code} – ${c.name}`} parents={[['Khám phá khóa đào tạo', '/explore']]} status={<RegisterStateTag c={c} />} />
      <Card>
        <Row gutter={[24, 16]}>
          <Col xs={24} lg={14}>
            <Typography.Paragraph style={{ maxWidth: '72ch', whiteSpace: 'pre-line' }}>{c.description || 'Chưa có mô tả.'}</Typography.Paragraph>
            {data.objectives && <><Typography.Text strong>Mục tiêu</Typography.Text><Typography.Paragraph style={{ whiteSpace: 'pre-line' }}>{data.objectives}</Typography.Paragraph></>}
          </Col>
          <Col xs={24} lg={10}>
            <Descriptions column={1} size="small">
              <Descriptions.Item label="Hình thức">{deliveryMode(c.deliveryMode)}</Descriptions.Item>
              <Descriptions.Item label="Danh mục">{c.categoryName}</Descriptions.Item>
              <Descriptions.Item label="Thời lượng">{c.estimatedHours != null ? `${c.estimatedHours} giờ` : '—'}</Descriptions.Item>
              <Descriptions.Item label="Thời hạn học">
                {blended ? 'Theo lịch lớp' : c.defaultCompletionDays != null ? `${c.defaultCompletionDays} ngày kể từ khi đăng ký` : 'Không giới hạn'}
              </Descriptions.Item>
              <Descriptions.Item label="Phù hợp với">{data.targetAudience || '—'}</Descriptions.Item>
              <Descriptions.Item label="Phiên bản">{data.versionNo}</Descriptions.Item>
              {c.mine.passedAt && <Descriptions.Item label="Kết quả trước">Đã hoàn thành {fmtDateTime(c.mine.passedAt)}</Descriptions.Item>}
            </Descriptions>
          </Col>
        </Row>
      </Card>

      {blended && <ClassPicker classes={data.classes} value={classId} onChange={setClassId} />}

      <RegisterBar data={data} classId={classId} />

      <Card title="Nội dung khóa đào tạo">
        {data.outline.map((m, i) => (
          <div key={m.moduleId}>
            <div className="bravo-outline-head">Chương {i + 1}. {m.title}</div>
            <ul className="bravo-outline-list">
              {m.activities.map((a) => (
                <li key={a.activityId} className="bravo-outline-item" style={{ gap: 8 }}>
                  <ActivityIcon type={a.activityType} />
                  <span style={{ flex: 1 }}>{a.title}</span>
                  <span className="bravo-sub">
                    {[ACTIVITY_TYPES[a.activityType] ?? a.activityType, !a.isRequired && 'tự chọn', a.estimatedMinutes != null && `${a.estimatedMinutes} phút`].filter(Boolean).join(' · ')}
                  </span>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </Card>
    </div>
  )
}

function ClassPicker({ classes, value, onChange }: { classes: CatalogClass[]; value?: number; onChange: (v: number) => void }) {
  if (classes.length === 0)
    return <Alert type="info" showIcon message="Khóa chưa có lớp nào mở đăng ký cho bạn" description="Khi Quản lý đào tạo mở lớp, lớp sẽ hiện ở đây." />
  return (
    <Card title="Chọn lớp">
      <Radio.Group aria-label="Lớp" value={value} onChange={(e) => onChange(e.target.value)} style={{ width: '100%' }}>
        <Space direction="vertical" style={{ width: '100%' }}>
          {classes.map((k) => {
            const full = k.seatsLeft === 0
            return (
              <div key={k.classId} className={`bravo-choice${value === k.classId ? ' is-selected' : ''}`}>
                <div className="bravo-list-line">
                  <Radio value={k.classId} disabled={full}><strong>{k.code}</strong> – {k.name}</Radio>
                  <Space size={12}>
                    {k.capacity == null ? 'Không giới hạn chỗ' : full ? <span className="bravo-danger">Hết chỗ</span> : `Còn ${k.seatsLeft}/${k.capacity} chỗ`}
                    <LabelTag map={CLASS_STATUS} code={k.status} />
                  </Space>
                </div>
                <div style={{ paddingInlineStart: 24 }}>
                  <div>{fmtDate(k.startDate)} – {fmtDate(k.endDate)}{k.instructors.length > 0 && ` · Giảng viên: ${k.instructors.join(', ')}`}</div>
                  {k.openUntil && <div className="bravo-sub">Đăng ký đến {fmtDateTime(k.openUntil)}</div>}
                  <ul style={{ margin: '4px 0 0', paddingInlineStart: 18 }}>
                    {k.sessions.map((s) => (
                      <li key={s.sessionId}>
                        {fmtDateTime(s.startTime)} – {fmtDateTime(s.endTime).slice(11)} · {s.activityTitle} ·{' '}
                        {s.status === 'CANCELLED' ? 'Đã hủy' : s.online ? <><LinkOutlined aria-hidden /> Trực tuyến</> : <><EnvironmentOutlined aria-hidden /> {s.location}</>}
                      </li>
                    ))}
                  </ul>
                </div>
              </div>
            )
          })}
        </Space>
      </Radio.Group>
    </Card>
  )
}

/** Nút đăng ký: xác nhận một lần, khóa nút khi đang gửi (chống bấm hai lần), lỗi hiện tại chỗ (AD03-A3, A4). */
function RegisterBar({ data, classId }: { data: CatalogDetail; classId?: number }) {
  const c = data.course
  const navigate = useNavigate()
  const { message, modal } = App.useApp()
  const register = useRegister()
  const [error, setError] = useState<string>()
  const blended = c.deliveryMode === 'BLENDED'
  const chosen = data.classes.find((k) => k.classId === classId)

  if (c.mine.activeEnrollmentId)
    return (
      <Alert type="success" showIcon message="Bạn đang học khóa này"
        action={<Button type="primary" onClick={() => navigate(`/learn/${c.mine.activeEnrollmentId}`)}>Vào học</Button>} />
    )
  // Blended chưa có lớp mở: khung chọn lớp đã báo (AD03-A2)
  if (data.registerBlock) return blended && data.classes.length === 0 ? null : <Alert type="warning" showIcon message={data.registerBlock} />

  const submit = () => {
    setError(undefined)
    register.mutate({ courseId: c.courseId, classId: blended ? classId : undefined }, {
      onSuccess: (r) => {
        message.success(`Đã đăng ký ${r.courseCode}${r.classCode ? `, lớp ${r.classCode}` : ''}`)
        navigate(`/learn/${r.enrollmentId}`)
      },
      onError: (e) => setError((e as ApiError).message),
    })
  }
  const confirm = () => modal.confirm({
    title: 'Xác nhận đăng ký',
    content: (
      <Space direction="vertical">
        <span>{c.code} – {c.name}</span>
        {chosen && <span>Lớp {chosen.code}: {fmtDate(chosen.startDate)} – {fmtDate(chosen.endDate)}</span>}
        <Typography.Text type="secondary">
          {blended ? 'Hạn hoàn thành là ngày kết thúc lớp.' : c.defaultCompletionDays != null ? `Hạn hoàn thành: ${c.defaultCompletionDays} ngày kể từ hôm nay.` : 'Không giới hạn thời gian.'}
        </Typography.Text>
        {c.mine.passedAt && <Typography.Text>Bạn đã hoàn thành khóa này trước đây; đăng ký lại sẽ tạo lượt học mới.</Typography.Text>}
      </Space>
    ),
    okText: 'Đăng ký',
    onOk: submit,
  })

  return (
    <div>
        {error && <Alert type="error" showIcon message={error} closable onClose={() => setError(undefined)} style={{ marginBottom: 12 }} />}
        <Button type="primary" loading={register.isPending} disabled={register.isPending || (blended && !classId)} onClick={confirm}>
          {blended && !classId ? 'Chọn lớp để đăng ký' : 'Đăng ký'}
        </Button>
    </div>
  )
}
