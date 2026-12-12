import { Form, Radio, Select } from 'antd'
import type { FormInstance } from 'antd'
import {
  FileExcelOutlined, FileOutlined, FilePdfOutlined, FilePptOutlined, FileWordOutlined,
} from '@ant-design/icons'
import { DepartmentSelect, ROLE_OPTIONS } from '../../components/OrgSelects'
import { VISIBILITY_LABELS } from '../../lib/labels'
import type { AccessEntry, DocumentVersionDto } from '../../api/types'
import { roleNames } from '../../auth/roles'

export const DOCUMENT_ACCEPT = '.pdf,.docx,.xlsx,.pptx'

/** Biểu tượng theo loại tệp (kèm nhãn cho trình đọc màn hình). */
export function FileIcon({ mime, name }: { mime?: string | null; name?: string | null }) {
  const ext = (name ?? '').split('.').pop()?.toLowerCase()
  const style = { fontSize: 16, color: 'var(--bravo-text-secondary)' }
  if (mime === 'application/pdf' || ext === 'pdf') return <FilePdfOutlined style={style} aria-label="PDF" />
  if (ext === 'docx') return <FileWordOutlined style={style} aria-label="Word" />
  if (ext === 'xlsx') return <FileExcelOutlined style={style} aria-label="Excel" />
  if (ext === 'pptx') return <FilePptOutlined style={style} aria-label="PowerPoint" />
  return <FileOutlined style={style} aria-label="Tệp" />
}

/** Loại tệp viết tắt theo đuôi tệp: PDF, DOCX, XLSX, PPTX. */
export const fileType = (name?: string | null) => (name?.includes('.') ? name.split('.').pop()!.toUpperCase() : '')
export const FILE_TYPE_OPTIONS = DOCUMENT_ACCEPT.split(',').map((x) => ({ value: x.slice(1), label: x.slice(1).toUpperCase() }))

export const isPdf = (name?: string | null) => !!name && name.toLowerCase().endsWith('.pdf')

/** Phiên bản đang mở (chưa kết thúc duyệt) — tối đa một. */
export const openVersionOf = (versions: DocumentVersionDto[]) =>
  versions.find((v) => v.status === 'DRAFT' || v.status === 'PENDING' || v.status === 'REJECTED')

/** Phạm vi truy cập viết bằng chữ: "Phòng Triển khai, Phòng Kinh doanh; vai trò Giảng viên". */
export function AccessSummary({ visibility, access }: { visibility: string; access: AccessEntry[] }) {
  if (visibility === 'ALL') return <>{VISIBILITY_LABELS.ALL}</>
  const departments = access.filter((a) => a.departmentId).map((a) => a.departmentName).join(', ')
  const roles = roleNames(access.flatMap((a) => (a.roleCode ? [a.roleCode] : [])))
  return <>{[departments, roles && `vai trò ${roles}`].filter(Boolean).join('; ')}</>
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
