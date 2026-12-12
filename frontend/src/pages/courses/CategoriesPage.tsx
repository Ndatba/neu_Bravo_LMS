import { useMemo, useState } from 'react'
import { App, Button, Card, Form, Input, Modal, Space, Switch, Table, TreeSelect } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EditOutlined, PlusOutlined } from '@ant-design/icons'
import { useCategories, useSaveCategory } from '../../api/courses'
import type { CategoryDto } from '../../api/types'
import FilterBar from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import RouteTabs from '../../components/RouteTabs'
import { COURSE_TABS, documentTabs } from '../../lib/sections'
import { LabelTag } from '../../components/StatusTag'
import { USAGE_STATUS } from '../../lib/labels'

interface Node {
  key: number
  value: number
  title: string
  cat: CategoryDto
  children?: Node[]
}

export function buildCategoryTree(list: CategoryDto[], exclude?: number): Node[] {
  const map = new Map<number, Node>()
  for (const c of list) if (c.categoryId !== exclude) map.set(c.categoryId, { key: c.categoryId, value: c.categoryId, title: c.name, cat: c })
  const roots: Node[] = []
  for (const n of map.values()) {
    const parent = n.cat.parentId != null ? map.get(n.cat.parentId) : undefined
    if (parent) (parent.children ??= []).push(n)
    else roots.push(n)
  }
  return roots
}

type CategoryType = 'COURSE' | 'DOCUMENT'

/** Ô chọn danh mục (khóa đào tạo hoặc tài liệu) dạng cây. `id` do Form.Item truyền vào để nhãn gắn đúng với ô. */
export function CategorySelect(props: { id?: string; value?: number; onChange?: (v?: number) => void; exclude?: number; style?: React.CSSProperties; placeholder?: string; type?: CategoryType }) {
  const { data = [] } = useCategories(props.type ?? 'COURSE')
  const tree = useMemo(() => buildCategoryTree(data, props.exclude), [data, props.exclude])
  return (
    <TreeSelect id={props.id} treeData={tree} allowClear showSearch aria-label={props.id ? undefined : props.placeholder} treeNodeFilterProp="title" treeDefaultExpandAll
      placeholder={props.placeholder ?? 'Chọn danh mục'} value={props.value} onChange={props.onChange} style={props.style} />
  )
}

/** FR02-01: danh mục khóa đào tạo hoặc tài liệu kho (QLĐT) — hai cây riêng (S-02). Không xóa — chỉ ngừng sử dụng. */
export default function CategoriesPage({ type = 'COURSE' }: { type?: CategoryType }) {
  const [showInactive, setShowInactive] = useState(false)
  const [editing, setEditing] = useState<CategoryDto | 'new' | null>(null)
  const { data = [], isLoading } = useCategories(type, showInactive)
  const isCourse = type === 'COURSE'
  const tree = useMemo(() => buildCategoryTree(data), [data])

  const columns: ColumnsType<Node> = [
    { title: 'Tên danh mục', render: (_, n) => n.cat.name },
    { title: isCourse ? 'Số khóa đào tạo' : 'Số tài liệu', width: 130, align: 'right', render: (_, n) => n.cat.usageCount },
    { title: 'Trạng thái', width: 150, render: (_, n) => <LabelTag map={USAGE_STATUS} code={String(n.cat.isActive)} /> },
    { title: 'Thao tác', width: 88, align: 'right', render: (_, n) => <Button type="text" size="small" icon={<EditOutlined />} aria-label={`Sửa ${n.cat.name}`} onClick={() => setEditing(n.cat)} /> },
  ]

  return (
    <>
      <PageHeader title={isCourse ? 'Danh mục khóa đào tạo' : 'Danh mục tài liệu'}
        actions={<Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing('new')}>Thêm danh mục</Button>} />
      <RouteTabs label={isCourse ? 'Khóa đào tạo' : 'Kho tài liệu'} tabs={isCourse ? COURSE_TABS : documentTabs('TM')!} />
      <Card>
      <FilterBar>
        <Space size={8}>
        <Switch checked={showInactive} onChange={setShowInactive} id="cat-inactive" />
        <label htmlFor="cat-inactive">Hiện cả danh mục đã ngừng sử dụng</label>
        </Space>
      </FilterBar>
      <Table rowKey="key" size="middle" loading={isLoading} columns={columns} dataSource={tree} scroll={{ x: 600 }} pagination={false}
        expandable={{ defaultExpandAllRows: true }} />
      </Card>
      {editing && <CategoryModal type={type} cat={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
    </>
  )
}

function CategoryModal({ type, cat, onClose }: { type: CategoryType; cat?: CategoryDto; onClose: () => void }) {
  const [form] = Form.useForm<{ name: string; parentId?: number; isActive: boolean }>()
  const save = useSaveCategory()
  const { message } = App.useApp()
  return (
    <Modal open title={cat ? `Sửa danh mục ${cat.name}` : 'Thêm danh mục'} okText="Lưu" onOk={form.submit}
      confirmLoading={save.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical" initialValues={cat ? { ...cat, parentId: cat.parentId ?? undefined } : { isActive: true }}
        onFinish={(v) => save.mutate({ id: cat?.categoryId, categoryType: type, name: v.name, parentId: v.parentId ?? null, isActive: v.isActive ?? true }, {
          onSuccess: () => {
            message.success('Đã lưu danh mục')
            onClose()
          },
        })}>
        <Form.Item name="name" label="Tên danh mục" rules={[{ required: true, max: 200 }]}><Input /></Form.Item>
        <Form.Item name="parentId" label="Thuộc danh mục" extra="Để trống nếu là danh mục gốc">
          <CategorySelect type={type} exclude={cat?.categoryId} />
        </Form.Item>
        {cat && (
          <Form.Item name="isActive" label="Đang sử dụng" valuePropName="checked"
            extra={`Ngừng sử dụng chỉ ẩn khỏi danh sách chọn; ${isCourseLabel(type)} đã gắn vẫn giữ danh mục`}>
            <Switch />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}

const isCourseLabel = (t: CategoryType) => (t === 'COURSE' ? 'khóa đào tạo' : 'tài liệu')
