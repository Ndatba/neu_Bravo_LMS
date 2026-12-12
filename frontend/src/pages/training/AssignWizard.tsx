import { useEffect, useMemo, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import {
  Alert, App, Button, Card, DatePicker, Form, Radio, Select, Space, Steps, Table, Tooltip, Typography,
} from 'antd'
import type { ColumnsType } from 'antd/es/table'
import type { Dayjs } from 'dayjs'
import { useDepartments, usePositions } from '../../api/admin'
import { useAssign, useAssignOptions, useLearners, usePreviewAssign } from '../../api/training'
import type { AssignPreview, AssignRequest, PlanUserDto } from '../../api/types'
import PageHeader from '../../components/PageHeader'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { ASSIGN_SITUATION } from '../../lib/labels'
import dayjs, { fmtDate } from '../../lib/time'

interface Values {
  kind: 'COURSE' | 'CLASS' | 'PATH'
  courseId?: number
  classId?: number
  pathId?: number
  targetType: 'ALL' | 'DEPARTMENT' | 'POSITION' | 'USER'
  targetIds?: number[]
  users?: { value: number; label: string }[]
  dueDate?: Dayjs | null
  classes?: Record<string, number | undefined>
}

const STEP_FIELDS: (keyof Values)[][] = [
  ['kind', 'courseId', 'classId', 'pathId'],
  ['targetType', 'targetIds', 'users'],
  ['dueDate', 'classes'],
]

/** Nội dung chọn sẵn khi mở từ danh sách chương trình, khóa, lớp: `?kind=PATH&pathId=3`. */
function fromUrl(p: URLSearchParams): Partial<Values> {
  const id = (k: string) => Number(p.get(k)) || undefined
  const kind = p.get('kind')
  return kind === 'COURSE' ? { kind, courseId: id('courseId') }
    : kind === 'CLASS' ? { kind, classId: id('classId') }
      : { kind: 'PATH', pathId: id('pathId') }
}

/**
 * AD02 — trình giao học 4 bước: nội dung → đối tượng → hạn (và lớp cho khóa học kết hợp) → xem trước T1–T4 rồi xác nhận.
 * Danh sách nhân viên được chốt ngay khi xác nhận (FR03-02); máy chủ tính lại đúng kế hoạch đã xem trước.
 */
export default function AssignWizard() {
  const [form] = Form.useForm<Values>()
  const [params] = useSearchParams()
  const [initial] = useState(() => fromUrl(params))
  const [step, setStep] = useState(0)
  const [preview, setPreview] = useState<AssignPreview>()
  const [previewError, setPreviewError] = useState<string>()
  const [learnerSearch, setLearnerSearch] = useState('')
  const navigate = useNavigate()
  const { message } = App.useApp()

  const kind = Form.useWatch('kind', form)
  const pathId = Form.useWatch('pathId', form)
  const classId = Form.useWatch('classId', form)
  const targetType = Form.useWatch('targetType', form)
  const { data: options } = useAssignOptions()
  const { data: departments } = useDepartments()
  const { data: positions } = usePositions()
  const { data: learners, isFetching: searching } = useLearners(learnerSearch, targetType === 'USER')
  const previewM = usePreviewAssign()
  const assign = useAssign()

  const path = options?.paths.find((p) => p.learningPathId === pathId)
  const cls = options?.classes.find((c) => c.classId === classId)
  const blended = useMemo(() => path?.courses.filter((c) => c.deliveryMode === 'BLENDED') ?? [], [path])

  const choosePath = (id?: number) => {
    const days = options?.paths.find((p) => p.learningPathId === id)?.defaultDurationDays
    form.setFieldValue('dueDate', days ? dayjs().add(days, 'day') : null)
    form.setFieldValue('classes', {})
  }
  // Nội dung chọn sẵn phải còn giao được; nếu không thì bỏ chọn và nói rõ
  useEffect(() => {
    if (!options) return
    const ok = initial.pathId ? options.paths.some((p) => p.learningPathId === initial.pathId)
      : initial.courseId ? options.courses.some((c) => c.courseId === initial.courseId)
        : initial.classId ? options.classes.some((c) => c.classId === initial.classId) : true
    if (!ok) {
      form.setFieldsValue({ pathId: undefined, courseId: undefined, classId: undefined })
      message.warning('Nội dung vừa chọn hiện chưa giao được (chưa xuất bản, chưa áp dụng hoặc lớp chưa lập lịch). Hãy chọn nội dung khác.')
    } else if (initial.pathId) choosePath(initial.pathId)
  }, [options]) // eslint-disable-line react-hooks/exhaustive-deps

  const toRequest = (v: Values): AssignRequest => ({
    courseId: v.kind === 'COURSE' ? v.courseId : null,
    classId: v.kind === 'CLASS' ? v.classId : null,
    learningPathId: v.kind === 'PATH' ? v.pathId : null,
    targetType: v.targetType,
    targetIds: v.targetType === 'ALL' ? null : v.targetType === 'USER' ? (v.users ?? []).map((u) => u.value) : v.targetIds,
    dueDate: v.dueDate ? v.dueDate.format('YYYY-MM-DD') : null,
    classes: v.kind === 'PATH'
      ? Object.entries(v.classes ?? {}).filter(([, id]) => id).map(([courseId, id]) => ({ courseId: Number(courseId), classId: id! }))
      : null,
  })

  const next = async () => {
    await form.validateFields(STEP_FIELDS[step])
    if (step < 2) return setStep(step + 1)
    setPreviewError(undefined)
    previewM.mutate(toRequest(form.getFieldsValue(true)), {
      onSuccess: (p) => { setPreview(p); setStep(3) },
      onError: (e) => setPreviewError(e.message),
    })
  }

  const confirm = () => assign.mutate(toRequest(form.getFieldsValue(true)), {
    onSuccess: (r) => {
      message.success(`Đã giao cho ${r.assignmentCount} nhân viên: ${r.enrollmentCount} ghi danh mới, ${r.sharedCount} dùng chung, ${r.recognizedCount} công nhận`)
      navigate('/manage/assign')
    },
  })

  const show = (i: number) => ({ display: step === i ? undefined : 'none' })

  return (
    <>
    <PageHeader title="Giao học" parents={[['Triển khai đào tạo', '/manage/assign']]} />
    <Card>
      <Steps current={step} style={{ marginBottom: 24 }} items={[
        { title: 'Nội dung' }, { title: 'Đối tượng' }, { title: 'Hạn và lớp' }, { title: 'Xem trước và xác nhận' },
      ]} />
      <Form form={form} layout="vertical" style={{ maxWidth: 760 }} initialValues={{ ...initial, targetType: 'DEPARTMENT' }}
        onValuesChange={() => setPreview(undefined)}>
        {/* Bước 1 — nội dung */}
        <div style={show(0)}>
          <Form.Item name="kind" label="Giao">
            <Radio.Group optionType="button" options={[
              { value: 'PATH', label: 'Chương trình' }, { value: 'COURSE', label: 'Khóa tự học' }, { value: 'CLASS', label: 'Lớp học' },
            ]} />
          </Form.Item>
          {kind === 'PATH' && (
            <>
              <Form.Item name="pathId" label="Chương trình đang áp dụng" rules={[{ required: true, message: 'Chọn chương trình' }]}>
                <Select showSearch optionFilterProp="label" placeholder="Chọn chương trình"
                  onChange={choosePath}
                  options={options?.paths.map((p) => ({ value: p.learningPathId, label: `${p.code} – ${p.name}` }))} />
              </Form.Item>
              {path && (
                <Typography.Paragraph type="secondary">
                  {path.courses.length} khóa: {path.courses.map((c) => {
                    const note = [c.deliveryMode === 'BLENDED' && 'học theo lớp', !c.isRequired && 'tự chọn'].filter(Boolean).join(', ')
                    return c.code + (note && ` (${note})`)
                  }).join(' · ')}
                </Typography.Paragraph>
              )}
            </>
          )}
          {kind === 'COURSE' && (
            <Form.Item name="courseId" label="Khóa tự học đã xuất bản" rules={[{ required: true, message: 'Chọn khóa' }]}
              extra="Khóa học kết hợp được giao qua một lớp cụ thể.">
              <Select showSearch optionFilterProp="label" placeholder="Chọn khóa"
                options={options?.courses.map((c) => ({ value: c.courseId, label: `${c.code} – ${c.name} (bản ${c.versionNo})` }))} />
            </Form.Item>
          )}
          {kind === 'CLASS' && (
            <Form.Item name="classId" label="Lớp đang nhận học viên" rules={[{ required: true, message: 'Chọn lớp' }]}
              extra="Chỉ lớp đã lập lịch hoặc đang diễn ra.">
              <Select showSearch optionFilterProp="label" placeholder="Chọn lớp"
                options={options?.classes.map((c) => ({ value: c.classId, label: classLabel(c) }))} />
            </Form.Item>
          )}
        </div>

        {/* Bước 2 — đối tượng */}
        <div style={show(1)}>
          <Form.Item name="targetType" label="Đối tượng"
            extra="Danh sách nhân viên được chốt lúc xác nhận; người vào phòng ban/chức danh sau đó không tự được giao.">
            <Radio.Group optionType="button" options={[
              { value: 'DEPARTMENT', label: 'Phòng ban' }, { value: 'POSITION', label: 'Chức danh' },
              { value: 'USER', label: 'Cá nhân' }, { value: 'ALL', label: 'Toàn công ty' },
            ]} />
          </Form.Item>
          {(targetType === 'DEPARTMENT' || targetType === 'POSITION') && (
            <Form.Item name="targetIds" label={targetType === 'DEPARTMENT' ? 'Phòng ban (gồm cả phòng ban trực thuộc)' : 'Chức danh'}
              rules={[{ required: true, message: 'Chọn ít nhất một mục' }]}>
              <Select mode="multiple" optionFilterProp="label"
                options={targetType === 'DEPARTMENT'
                  ? departments?.filter((d) => d.isActive).map((d) => ({ value: d.departmentId, label: d.name }))
                  : positions?.filter((p) => p.isActive).map((p) => ({ value: p.positionId, label: p.name }))} />
            </Form.Item>
          )}
          {targetType === 'USER' && (
            <Form.Item name="users" label="Nhân viên" rules={[{ required: true, message: 'Chọn ít nhất một nhân viên' }]}>
              <Select mode="multiple" labelInValue showSearch filterOption={false} onSearch={setLearnerSearch} loading={searching}
                placeholder="Gõ tên, tài khoản hoặc mã nhân viên"
                options={learners?.map((u) => ({ value: u.userId, label: `${u.fullName} (${u.username})${u.departmentName ? ` – ${u.departmentName}` : ''}` }))} />
            </Form.Item>
          )}
        </div>

        {/* Bước 3 — hạn và lớp */}
        <div style={show(2)}>
          <Form.Item name="dueDate" label="Hạn hoàn thành"
            extra={kind === 'CLASS' && cls ? `Bỏ trống thì lấy ngày kết thúc lớp (${fmtDate(cls.endDate)}).`
              : kind === 'PATH' ? 'Mặc định theo thời lượng chương trình. Ghi danh dùng chung giữ nguyên hạn cũ.' : 'Bỏ trống nếu không đặt hạn.'}>
            <DatePicker format="DD/MM/YYYY" disabledDate={(d) => d.isBefore(dayjs(), 'day')} style={{ width: 200 }} />
          </Form.Item>
          {kind === 'PATH' && blended.map((c) => (
            <Form.Item key={c.courseId} name={['classes', String(c.courseId)]}
              label={`Lớp cho khóa ${c.code} – ${c.name}${c.isRequired ? '' : ' (tự chọn, có thể bỏ trống)'}`}
              rules={c.isRequired ? [{ required: true, message: 'Chọn lớp cho khóa bắt buộc' }] : []}>
              <Select allowClear placeholder="Chọn lớp" notFoundContent="Khóa chưa có lớp nào đang nhận học viên, hãy tạo lớp trước"
                options={options?.classes.filter((k) => k.courseId === c.courseId).map((k) => ({ value: k.classId, label: classLabel(k) }))} />
            </Form.Item>
          ))}
          {previewError && <Alert type="error" showIcon message={previewError} style={{ marginBottom: 16 }} />}
        </div>
      </Form>

      {/* Bước 4 — xem trước */}
      {step === 3 && preview && <PreviewView preview={preview} />}

      <Space style={{ marginTop: 16 }}>
        {step > 0 ? <Button onClick={() => setStep(step - 1)}>Quay lại</Button> : <Button onClick={() => navigate('/manage/assign')}>Hủy</Button>}
        {step < 3 && <Button type="primary" onClick={next} loading={previewM.isPending}>{step === 2 ? 'Xem trước' : 'Tiếp'}</Button>}
        {step === 3 && preview && (
          <Button type="primary" onClick={confirm} loading={assign.isPending}
            disabled={preview.issues.length > 0 || preview.summary.USERS === 0}>
            Xác nhận giao cho {preview.summary.USERS} nhân viên
          </Button>
        )}
      </Space>
    </Card>
    </>
  )
}

function classLabel(c: { code: string; courseCode: string; startDate: string; endDate: string; capacity?: number | null; enrolledCount: number }) {
  const seats = c.capacity ? `còn ${Math.max(0, c.capacity - c.enrolledCount)}/${c.capacity} chỗ` : `${c.enrolledCount} học viên, không giới hạn`
  return `${c.code} – ${c.courseCode} (${fmtDate(c.startDate)} – ${fmtDate(c.endDate)}, ${seats})`
}

function PreviewView({ preview }: { preview: AssignPreview }) {
  const s = preview.summary
  const columns: ColumnsType<PlanUserDto> = [
    {
      title: 'Nhân viên', fixed: 'left', width: 220,
      render: (_, u) => (
        <>
          <Typography.Text delete={!!u.skipReason}>{u.fullName}</Typography.Text>
          <div className="bravo-sub">{u.username}{u.departmentName && ` · ${u.departmentName}`}</div>
          {u.skipReason && <div className="bravo-sub">Bỏ qua: {u.skipReason}</div>}
        </>
      ),
    },
    ...preview.courses.map((c) => ({
      title: (
        <Tooltip title={`${c.name}${c.classCode ? ` · lớp ${c.classCode}` : ''}${c.isRequired ? '' : ' · tự chọn'}`}>
          <span tabIndex={0}>{c.code}{!c.isRequired && <Typography.Text type="secondary"> (tự chọn)</Typography.Text>}</span>
        </Tooltip>
      ),
      key: c.courseId,
      render: (_: unknown, u: PlanUserDto) => {
        const item = u.items.find((i) => i.courseId === c.courseId)
        if (!item) return <Typography.Text type="secondary">—</Typography.Text>
        return (
          <Tooltip title={item.note}>
            <span tabIndex={0}><LabelTag map={ASSIGN_SITUATION} code={item.situation} /></span>
          </Tooltip>
        )
      },
    })),
  ]
  return (
    <>
      <Typography.Paragraph>
        Giao <b>{preview.contentLabel}</b> cho <b>{preview.targetLabel}</b>
        {preview.dueDate ? <> · hạn <b>{fmtDate(preview.dueDate)}</b></> : ' · không đặt hạn'}
      </Typography.Paragraph>
      {preview.issues.length > 0 && (
        <Alert type="error" showIcon style={{ marginBottom: 16 }} message="Chưa giao được"
          description={<ul style={{ margin: 0, paddingLeft: 18 }}>{preview.issues.map((i) => <li key={i}>{i}</li>)}</ul>} />
      )}
      {preview.warnings.map((w) => <Alert key={w} type="warning" showIcon style={{ marginBottom: 16 }} message={w} />)}
      <Space wrap size={8} style={{ marginBottom: 12 }}>
        <span>{s.USERS} nhân viên</span>
        {(['NEW', 'SHARED', 'RECOGNIZED', 'RETAKE', 'SKIPPED'] as const).filter((k) => s[k] > 0).map((k) => (
          <StatusTag key={k} tone={ASSIGN_SITUATION[k][1]}>{ASSIGN_SITUATION[k][0]}: {s[k]}</StatusTag>
        ))}
      </Space>
      <Typography.Paragraph type="secondary">
        <b>Tạo mới</b>: chưa từng học · <b>Dùng chung</b>: đang học khóa này từ nguồn khác, không tạo ghi danh thứ hai ·
        <b> Công nhận</b>: đã Đạt trước đó · <b>Học lại</b>: lần trước không đạt hoặc đã hủy/rút. Di chuột lên nhãn để xem chi tiết.
      </Typography.Paragraph>
      {preview.courses.some((c) => c.classId) && (
        <div style={{ marginBottom: 12 }}>
          {preview.courses.filter((c) => c.classId).map((c) => (
            <div key={c.courseId} className={c.seatsLeft != null && c.newCount > c.seatsLeft ? 'bravo-danger' : undefined}>
              Lớp {c.classCode}: cần {c.newCount} chỗ{c.seatsLeft != null ? `, còn ${c.seatsLeft}` : ''}
            </div>
          ))}
        </div>
      )}
      <Table rowKey="userId" size="small" columns={columns} dataSource={preview.users} scroll={{ x: 'max-content' }}
        pagination={{ pageSize: 50, hideOnSinglePage: true }} />
    </>
  )
}
