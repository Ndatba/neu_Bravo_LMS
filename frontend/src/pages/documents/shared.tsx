import { Form, Radio, Select, Tag } from 'antd'
import type { FormInstance } from 'antd'
import {
  FileExcelOutlined, FileOutlined, FilePdfOutlined, FilePptOutlined, FileWordOutlined,
} from '@ant-design/icons'
import { DepartmentSelect, ROLE_OPTIONS } from '../../components/OrgSelects'
import { DOCUMENT_STATUS, DOCUMENT_VERSION_STATUS, VISIBILITY_LABELS } from '../../lib/labels'
import type { AccessEntry, DocumentVersionDto } from '../../api/types'
import { ROLES, type RoleCode } from '../../auth/roles'

export const DOCUMENT_ACCEPT = '.pdf,.docx,.xlsx,.pptx'

/** Biểu tượng theo loại tệp (kèm nhãn cho trình đọc màn hình). */
export function FileIcon({ mime, name }: { mime?: string | null; name?: string | null }) {
  const ext = (name ?? '').split('.').pop()?.toLowerCase()
  const style = { fontSize: 18 }
  if (mime === 'application/pdf' || ext === 'pdf') return <FilePdfOutlined style={{ ...style, color: '#d4380d' }} aria-label="PDF" />
  if (ext === 'docx') return <FileWordOutlined style={{ ...style, color: '#1d39c4' }} aria-label="Word" />
  if (ext === 'xlsx') return <FileExcelOutlined style={{ ...style, color: '#389e0d' }} aria-label="Excel" />
  if (ext === 'pptx') return <FilePptOutlined style={{ ...style, color: '#d46b08' }} aria-label="PowerPoint" />
  return <FileOutlined style={style} aria-label="Tệp" />
}

export const isPdf = (name?: string | null) => !!name && name.toLowerCase().endsWith('.pdf')

export function DocStatusTag({ code }: { code?: string | null }) {
  if (!code) return null
  const [label, color] = DOCUMENT_STATUS[code] ?? [code, 'default']
  return <Tag color={color}>{label}</Tag>
}

export function VersionStatusTag({ code }: { code?: string | null }) {
  if (!code) return null
  const [label, color] = DOCUMENT_VERSION_STATUS[code] ?? [code, 'default']
  return <Tag color={color}>{label}</Tag>
}

/** Phiên bản đang mở (chưa kết thúc duyệt) — tối đa một. */
export const openVersionOf = (versions: DocumentVersionDto[]) =>
  versions.find((v) => v.status === 'DRAFT' || v.status === 'PENDING' || v.status === 'REJECTED')

/** Hiển thị phạm vi truy cập dạng nhãn. */
export function AccessSummary({ visibility, access }: { visibility: string; access: AccessEntry[] }) {
  if (visibility === 'ALL') return <Tag color="green">{VISIBILITY_LABELS.ALL}</Tag>
  return (
    <>
      {access.filter((a) => a.departmentId).map((a) => <Tag key={`d${a.departmentId}`} color="blue">{a.departmentName}</Tag>)}
      {access.filter((a) => a.roleCode).map((a) => <Tag key={`r${a.roleCode}`} color="purple">Vai trò: {ROLES[a.roleCode as RoleCode] ?? a.roleCode}</Tag>)}
    </>
  )
}

export interface AccessValues {
  visibility: 'ALL' | 'RESTRICTED'
  departmentIds?: number[]
  roleCodes?: string[]
}

/** Các trường chọn phạm vi truy cập (FR02-13) dùng trong form đăng tài liệu và form đổi phạm vi. */
export function AccessFields({ form }: { form: FormInstance }) {
  const visibility = Form.useWatch('visibility', form)
  return (
    <>
      <Form.Item name="visibility" label="Phạm vi truy cập" rules={[{ required: true }]}>
        <Radio.Group>
          <Radio value="ALL">{VISIBILITY_LABELS.ALL}</Radio>
          <Radio value="RESTRICTED">{VISIBILITY_LABELS.RESTRICTED}</Radio>
        </Radio.Group>
      </Form.Item>
      {visibility === 'RESTRICTED' && (
        <>
          <Form.Item name="departmentIds" label="Phòng ban được xem"
            extra="Chỉ đúng phòng ban được chọn, không tự gồm phòng ban con. Người dùng thuộc phòng ban HOẶC có vai trò trong danh sách đều xem được.">
            <DepartmentSelect multiple placeholder="Chọn phòng ban" />
          </Form.Item>
          <Form.Item name="roleCodes" label="Vai trò được xem"
            rules={[({ getFieldValue }) => ({
              validator: (_, roles?: string[]) =>
                (roles?.length || getFieldValue('departmentIds')?.length)
                  ? Promise.resolve()
                  : Promise.reject(new Error('Chọn ít nhất một phòng ban hoặc vai trò')),
            })]}
            dependencies={['departmentIds']}>
            <Select mode="multiple" allowClear placeholder="Chọn vai trò" options={ROLE_OPTIONS} />
          </Form.Item>
        </>
      )}
    </>
  )
}
