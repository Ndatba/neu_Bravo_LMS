import { useMemo, useState } from 'react'
import {
  Alert, App, Button, Card, Checkbox, Form, Input, InputNumber, Progress, Radio, Select, Space, Typography, Upload,
} from 'antd'
import { InboxOutlined, LinkOutlined } from '@ant-design/icons'
import { useLibraryDocuments, useOutlineMutations } from '../../api/courses'
import { uploadFile } from '../../api/http'
import type { ActivityDto, SaveActivityRequest, StoredFile, VersionOutline } from '../../api/types'
import ActivityIcon from '../../components/ActivityIcon'
import QuizQuestions from './QuizQuestions'
import { ACTIVITY_TYPES } from '../../lib/labels'

interface Props {
  outline: VersionOutline
  moduleId: number
  type: string
  activity?: ActivityDto
  readOnly: boolean
  onSaved: (activityId: number) => void
  onCancel: () => void
}

type FormValues = Omit<SaveActivityRequest, 'activityType'>

const ACCEPT: Record<string, string> = { VIDEO: '.mp4', DOCUMENT: '.pdf,.docx,.xlsx,.pptx' }

/** Đọc thời lượng video ngay trên trình duyệt trước khi tải lên. */
function readVideoDuration(file: File): Promise<number | undefined> {
  return new Promise((resolve) => {
    const url = URL.createObjectURL(file)
    const v = document.createElement('video')
    v.preload = 'metadata'
    v.onloadedmetadata = () => {
      URL.revokeObjectURL(url)
      resolve(Number.isFinite(v.duration) ? Math.round(v.duration) : undefined)
    }
    v.onerror = () => {
      URL.revokeObjectURL(url)
      resolve(undefined)
    }
    v.src = url
  })
}

/** Form chi tiết một hoạt động; trường hiển thị theo loại (C-03). */
export default function ActivityForm({ outline, moduleId, type, activity, readOnly, onSaved, onCancel }: Props) {
  const [form] = Form.useForm<FormValues>()
  const ops = useOutlineMutations(outline.courseVersionId)
  const { message } = App.useApp()
  const hasMaterial = type === 'VIDEO' || type === 'DOCUMENT'

  const [source, setSource] = useState<'upload' | 'library'>(activity?.documentVersionId ? 'library' : 'upload')
  const [contentPath, setContentPath] = useState<string | null>(activity?.contentPath ?? null)
  const [uploadedName, setUploadedName] = useState<string>()
  const [progress, setProgress] = useState<number>()
  const library = useLibraryDocuments(hasMaterial && source === 'library')

  const prereqOptions = useMemo(() => outline.modules.flatMap((m, mi) =>
    m.activities.filter((a) => a.activityId !== activity?.activityId)
      .map((a) => ({ value: a.activityId, label: `Chương ${mi + 1} · ${a.title}` }))), [outline, activity])

  const saving = ops.createActivity.isPending || ops.updateActivity.isPending

  const submit = (v: FormValues) => {
    const body: SaveActivityRequest = {
      ...v,
      activityType: type,
      description: v.description || null,
      estimatedMinutes: v.estimatedMinutes ?? null,
      prerequisiteActivityId: v.prerequisiteActivityId ?? null,
      contentPath: hasMaterial && source === 'upload' ? contentPath : null,
      documentVersionId: hasMaterial && source === 'library' ? v.documentVersionId ?? null : null,
      videoDurationSec: v.videoDurationSec ?? null,
      minWatchPercent: v.minWatchPercent ?? null,
      timeLimitMinutes: v.timeLimitMinutes ?? null,
      maxAttempts: v.maxAttempts ?? null,
      dueOffsetDays: v.dueOffsetDays ?? null,
      passScore: v.passScore ?? null,
      instructions: v.instructions || null,
    }
    if (hasMaterial && source === 'upload' && !contentPath) {
      message.warning('Hãy tải tệp học liệu lên trước khi lưu.')
      return
    }
    if (activity) {
      ops.updateActivity.mutate({ id: activity.activityId, ...body }, { onSuccess: () => message.success('Đã lưu hoạt động') })
    } else {
      ops.createActivity.mutate({ moduleId, ...body }, {
        onSuccess: (a) => {
          message.success('Đã thêm hoạt động')
          onSaved(a.activityId)
        },
      })
    }
  }

  const initial: Partial<FormValues> = activity
    ? { ...activity, documentVersionId: activity.documentVersionId ?? undefined }
    : {
        isRequired: true,
        minWatchPercent: type === 'VIDEO' ? 90 : undefined,
        passScore: type === 'QUIZ' || type === 'ASSIGNMENT' ? 70 : undefined,
        requireAttendance: true,
      }

  return (
    <>
    <Card
      size="small"
      title={<Space><ActivityIcon type={type} />{activity ? activity.title : `Thêm ${ACTIVITY_TYPES[type]?.toLowerCase()}`}</Space>}
      extra={activity && hasMaterial && (activity.contentPath || activity.documentVersionId) && (
        <a href={`/api/activities/${activity.activityId}/content`} target="_blank" rel="noreferrer"><LinkOutlined aria-hidden /> Xem học liệu</a>
      )}
    >
      <Form form={form} layout="vertical" initialValues={initial} onFinish={submit} disabled={readOnly}>
        <Form.Item name="title" label="Tiêu đề" rules={[{ required: true, max: 250 }]}><Input /></Form.Item>
        <Form.Item name="description" label="Mô tả"><Input.TextArea rows={2} /></Form.Item>

        {hasMaterial && (
          <Form.Item label="Học liệu" required>
            {type === 'DOCUMENT' && (
              <Radio.Group value={source} onChange={(e) => setSource(e.target.value)} style={{ marginBottom: 8 }}>
                <Radio value="upload">Tải tệp lên</Radio>
                <Radio value="library">Chọn từ kho tài liệu</Radio>
              </Radio.Group>
            )}
            {source === 'upload' ? (
              <>
                {!readOnly && (
                  <Upload.Dragger
                    accept={ACCEPT[type]}
                    showUploadList={false}
                    customRequest={async ({ file, onSuccess, onError }) => {
                      const f = file as File
                      setProgress(0)
                      try {
                        if (type === 'VIDEO') {
                          const sec = await readVideoDuration(f)
                          if (sec) form.setFieldValue('videoDurationSec', sec)
                        }
                        const stored = await uploadFile<StoredFile>(
                          `/api/course-versions/${outline.courseVersionId}/files?kind=${type === 'VIDEO' ? 'video' : 'document'}`,
                          f, setProgress)
                        setContentPath(stored.relativePath)
                        setUploadedName(stored.fileName)
                        if (!form.getFieldValue('title')) form.setFieldValue('title', stored.fileName.replace(/\.[^.]+$/, ''))
                        onSuccess?.(stored)
                      } catch (e) {
                        message.error((e as Error).message)
                        onError?.(e as Error)
                      } finally {
                        setProgress(undefined)
                      }
                    }}
                  >
                    <p className="ant-upload-drag-icon"><InboxOutlined /></p>
                    <p>Kéo thả hoặc bấm để chọn tệp ({ACCEPT[type].split(',').join(', ')})</p>
                  </Upload.Dragger>
                )}
                {progress !== undefined && <Progress percent={progress} size="small" />}
                <Typography.Text type={contentPath ? undefined : 'secondary'} style={{ display: 'block', marginTop: 8 }}>
                  {uploadedName ? `Đã tải: ${uploadedName}` : contentPath ? `Tệp hiện tại: ${contentPath.split('/').pop()}` : 'Chưa có tệp'}
                </Typography.Text>
              </>
            ) : (
              <Form.Item name="documentVersionId" noStyle rules={[{ required: true, message: 'Chọn tài liệu' }]}>
                <Select
                  loading={library.isLoading}
                  showSearch
                  optionFilterProp="label"
                  placeholder="Chọn tài liệu đã công bố mà bạn được xem trong kho"
                  options={[
                    ...(library.data ?? []).map((d) => ({ value: d.documentVersionId, label: `${d.title} (bản ${d.versionNo})` })),
                    ...(activity?.documentVersionId && !library.data?.some((d) => d.documentVersionId === activity.documentVersionId)
                      ? [{ value: activity.documentVersionId, label: activity.documentTitle ?? `#${activity.documentVersionId}` }] : []),
                  ]}
                />
              </Form.Item>
            )}
          </Form.Item>
        )}

        {type === 'VIDEO' && (
          <Space wrap>
            <Form.Item name="videoDurationSec" label="Thời lượng video (giây)"><InputNumber min={1} max={86400} /></Form.Item>
            <Form.Item name="minWatchPercent" label="Tỷ lệ xem tối thiểu để hoàn thành (%)"><InputNumber min={1} max={100} /></Form.Item>
          </Space>
        )}
        {type === 'DOCUMENT' && (
          <Form.Item name="requireReadConfirm" valuePropName="checked"><Checkbox>Yêu cầu người học xác nhận đã đọc</Checkbox></Form.Item>
        )}
        {type === 'QUIZ' && (
          <>
            <Space wrap>
              <Form.Item name="passScore" label="Điểm đạt (0–100)" rules={[{ required: true }]}><InputNumber min={0} max={100} /></Form.Item>
              <Form.Item name="timeLimitMinutes" label="Thời gian làm bài (phút)" extra="Bỏ trống nếu không giới hạn"><InputNumber min={1} max={600} /></Form.Item>
              <Form.Item name="maxAttempts" label="Số lượt làm tối đa" extra="Bỏ trống nếu không giới hạn"><InputNumber min={1} max={100} /></Form.Item>
            </Space>
            {!activity && (
              <Alert type="info" showIcon style={{ marginBottom: 16 }} message="Lưu bài kiểm tra trước, sau đó soạn câu hỏi bên dưới." />
            )}
          </>
        )}
        {type === 'ASSIGNMENT' && (
          <>
            <Form.Item name="instructions" label="Hướng dẫn nộp bài" rules={[{ required: true }]}><Input.TextArea rows={4} /></Form.Item>
            <Space wrap>
              <Form.Item name="passScore" label="Điểm đạt (0–100)" rules={[{ required: true }]}><InputNumber min={0} max={100} /></Form.Item>
              <Form.Item name="dueOffsetDays" label="Hạn nộp (ngày kể từ khi bắt đầu)" extra="Khóa đào tạo kết hợp: tính từ ngày khai giảng lớp"><InputNumber min={1} max={365} /></Form.Item>
            </Space>
            <Form.Item name="allowResubmit" valuePropName="checked"><Checkbox>Cho phép nộp lại trước khi chấm</Checkbox></Form.Item>
          </>
        )}
        {type === 'SESSION' && (
          <>
            <Form.Item name="requireAttendance" valuePropName="checked"><Checkbox>Bắt buộc điểm danh có mặt để hoàn thành</Checkbox></Form.Item>
            <Typography.Paragraph type="secondary">Thời gian, địa điểm của buổi học được Quản lý đào tạo xếp khi mở lớp.</Typography.Paragraph>
          </>
        )}

        <Space wrap>
          <Form.Item name="estimatedMinutes" label="Thời lượng ước tính (phút)"><InputNumber min={1} max={10000} /></Form.Item>
          <Form.Item name="prerequisiteActivityId" label="Hoạt động tiên quyết" style={{ minWidth: 280 }}>
            <Select allowClear options={prereqOptions} placeholder="Không có" />
          </Form.Item>
        </Space>
        <Form.Item name="isRequired" valuePropName="checked"><Checkbox>Bắt buộc để hoàn thành khóa</Checkbox></Form.Item>

        {!readOnly && (
          <Space>
            <Button type="primary" htmlType="submit" loading={saving}>{activity ? 'Lưu' : 'Thêm hoạt động'}</Button>
            <Button onClick={onCancel}>Đóng</Button>
          </Space>
        )}
      </Form>
    </Card>
    {type === 'QUIZ' && activity && (
      <QuizQuestions activityId={activity.activityId} versionId={outline.courseVersionId} readOnly={readOnly} />
    )}
    </>
  )
}
