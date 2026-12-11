import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, Col, Collapse, Descriptions, List, Radio, Result, Row, Space, Spin, Tag, Typography,
} from 'antd'
import { ArrowLeftOutlined, EnvironmentOutlined, LinkOutlined } from '@ant-design/icons'
import { useCatalogCourse, useRegister } from '../../api/learning'
import type { ApiError } from '../../api/http'
import type { CatalogClass, CatalogDetail } from '../../api/types'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import ActivityIcon from '../../components/ActivityIcon'
import { ACTIVITY_TYPES, CLASS_STATUS } from '../../lib/labels'
import { fmtDate, fmtDateTime } from '../../lib/time'
import { RegisterStateTag } from './ExplorePage'

/** FR03-06, FR03-07 (AD03): chi tiết khóa trước khi đăng ký; Blended chọn lớp đang mở; xác nhận đăng ký. */
export default function CatalogCoursePage() {
  const courseId = Number(useParams().id)
  const { data, isLoading, error } = useCatalogCourse(courseId)
  const navigate = useNavigate()
  const [classId, setClassId] = useState<number>()

  if (isLoading) return <Spin />
  if (error || !data) return <Result status="404" title="Không xem được khóa học" subTitle={(error as Error)?.message} />
  const c = data.course
  const blended = c.deliveryMode === 'BLENDED'

  return (
    <Space direction="vertical" size="middle" style={{ width: '100%' }}>
      <Button type="link" icon={<ArrowLeftOutlined />} onClick={() => navigate('/explore')} style={{ padding: 0 }}>Khám phá khóa học</Button>
      <Card
        title={<Space wrap><span>{c.code} – {c.name}</span><StatusTag code={c.deliveryMode} /></Space>}
        extra={<RegisterStateTag c={c} />}
      >
        <Row gutter={[24, 16]}>
          <Col xs={24} lg={14}>
            <Typography.Paragraph>{c.description || 'Chưa có mô tả.'}</Typography.Paragraph>
            {data.objectives && <><Typography.Text strong>Mục tiêu</Typography.Text><Typography.Paragraph style={{ whiteSpace: 'pre-line' }}>{data.objectives}</Typography.Paragraph></>}
          </Col>
          <Col xs={24} lg={10}>
            <Descriptions column={1} size="small" bordered>
              <Descriptions.Item label="Danh mục">{c.categoryName}</Descriptions.Item>
              <Descriptions.Item label="Thời lượng">{c.estimatedHours != null ? `${c.estimatedHours} giờ` : '—'}</Descriptions.Item>
              <Descriptions.Item label="Thời hạn học">
                {blended ? 'Theo lịch lớp' : c.defaultCompletionDays != null ? `${c.defaultCompletionDays} ngày kể từ khi đăng ký` : 'Không giới hạn'}
              </Descriptions.Item>
              <Descriptions.Item label="Đối tượng">{data.targetAudience || '—'}</Descriptions.Item>
              <Descriptions.Item label="Phiên bản">{data.versionNo}</Descriptions.Item>
              {c.mine.passedAt && <Descriptions.Item label="Kết quả trước">Đã hoàn thành {fmtDateTime(c.mine.passedAt)}</Descriptions.Item>}
            </Descriptions>
          </Col>
        </Row>
      </Card>

      {blended && <ClassPicker classes={data.classes} value={classId} onChange={setClassId} />}

      <RegisterBar data={data} classId={classId} />

      <Card size="small" title="Nội dung khóa học">
        <Collapse defaultActiveKey={data.outline.map((m) => m.moduleId)} ghost
          items={data.outline.map((m, i) => ({
            key: m.moduleId,
            label: <Typography.Text strong>Chương {i + 1}. {m.title}</Typography.Text>,
            children: (
              <List size="small" dataSource={m.activities} renderItem={(a) => (
                <List.Item>
                  <Space wrap>
                    <ActivityIcon type={a.activityType} />
                    <span>{a.title}</span>
                    <Tag>{ACTIVITY_TYPES[a.activityType] ?? a.activityType}</Tag>
                    {!a.isRequired && <Tag>Tự chọn</Tag>}
                    {a.estimatedMinutes != null && <Typography.Text type="secondary">{a.estimatedMinutes} phút</Typography.Text>}
                  </Space>
                </List.Item>
              )} />
            ),
          }))} />
      </Card>
    </Space>
  )
}

function ClassPicker({ classes, value, onChange }: { classes: CatalogClass[]; value?: number; onChange: (v: number) => void }) {
  if (classes.length === 0)
    return <Alert type="info" showIcon message="Khóa chưa có lớp nào mở đăng ký cho bạn" description="Khi Quản lý đào tạo mở lớp, lớp sẽ hiện ở đây." />
  return (
    <Card size="small" title="Chọn lớp">
      <Radio.Group value={value} onChange={(e) => onChange(e.target.value)} style={{ width: '100%' }}>
        <Space direction="vertical" style={{ width: '100%' }}>
          {classes.map((k) => {
            const full = k.seatsLeft === 0
            return (
              <Card key={k.classId} size="small" type="inner" style={{ borderColor: value === k.classId ? '#1677ff' : undefined }}
                title={<Radio value={k.classId} disabled={full}><Typography.Text strong>{k.code}</Typography.Text> – {k.name}</Radio>}
                extra={<Space><LabelTag map={CLASS_STATUS} code={k.status} />
                  {k.capacity != null ? <Tag color={full ? 'error' : 'default'}>{full ? 'Hết chỗ' : `Còn ${k.seatsLeft}/${k.capacity} chỗ`}</Tag> : <Tag>Không giới hạn chỗ</Tag>}</Space>}>
                <Space direction="vertical" size={4} style={{ width: '100%' }}>
                  <span>{fmtDate(k.startDate)} – {fmtDate(k.endDate)}{k.instructors.length > 0 && ` · Giảng viên: ${k.instructors.join(', ')}`}</span>
                  {k.openUntil && <Typography.Text type="secondary">Hạn đăng ký: {fmtDateTime(k.openUntil)}</Typography.Text>}
                  {k.sessions.map((s) => (
                    <Typography.Text key={s.sessionId} type={s.status === 'CANCELLED' ? 'secondary' : undefined}>
                      • {fmtDateTime(s.startTime)}–{fmtDateTime(s.endTime).slice(11)} · {s.activityTitle} ·{' '}
                      {s.online ? <><LinkOutlined /> Trực tuyến</> : <><EnvironmentOutlined /> {s.location}</>}
                    </Typography.Text>
                  ))}
                </Space>
              </Card>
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
        {c.mine.passedAt && <Typography.Text type="warning">Bạn đã hoàn thành khóa này trước đây; đăng ký lại sẽ tạo lượt học mới.</Typography.Text>}
      </Space>
    ),
    okText: 'Đăng ký',
    onOk: submit,
  })

  return (
    <Card size="small">
      <Space direction="vertical" style={{ width: '100%' }}>
        {error && <Alert type="error" showIcon message={error} closable onClose={() => setError(undefined)} />}
        <Button type="primary" size="large" loading={register.isPending} disabled={register.isPending || (blended && !classId)} onClick={confirm}>
          {blended && !classId ? 'Chọn lớp để đăng ký' : 'Đăng ký'}
        </Button>
      </Space>
    </Card>
  )
}
