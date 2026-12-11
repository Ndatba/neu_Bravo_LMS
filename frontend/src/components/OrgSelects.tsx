import { useMemo } from 'react'
import { Select, Tag, TreeSelect } from 'antd'
import type { SelectProps, TreeSelectProps } from 'antd'
import { useDepartments, usePositions } from '../api/admin'
import type { DepartmentDto } from '../api/types'
import { ROLES, type RoleCode } from '../auth/roles'

export interface DeptNode {
  key: number
  value: number
  title: string
  dept: DepartmentDto
  children?: DeptNode[]
}

/** Dựng cây phòng ban từ danh sách phẳng (ParentId). Phòng có cấp trên không nằm trong danh sách được đưa lên gốc. */
export function buildDeptTree(list: DepartmentDto[], exclude?: number): DeptNode[] {
  const nodes = new Map<number, DeptNode>()
  for (const d of list) {
    if (d.departmentId === exclude) continue
    nodes.set(d.departmentId, { key: d.departmentId, value: d.departmentId, title: d.name, dept: d })
  }
  const roots: DeptNode[] = []
  for (const n of nodes.values()) {
    const parent = n.dept.parentId != null ? nodes.get(n.dept.parentId) : undefined
    if (parent) (parent.children ??= []).push(n)
    else roots.push(n)
  }
  return roots
}

/** Ô chọn phòng ban dạng cây. `exclude` bỏ một phòng và toàn bộ cấp dưới của nó (dùng khi chọn cấp trên). */
export function DepartmentSelect(props: TreeSelectProps & { exclude?: number; includeInactive?: boolean }) {
  const { exclude, includeInactive, ...rest } = props
  const { data = [], isLoading } = useDepartments(includeInactive)
  const tree = useMemo(() => buildDeptTree(data, exclude), [data, exclude])
  return (
    <TreeSelect
      treeData={tree}
      loading={isLoading}
      allowClear
      showSearch
      treeNodeFilterProp="title"
      treeDefaultExpandAll
      placeholder="Chọn phòng ban"
      {...rest}
    />
  )
}

export function PositionSelect(props: SelectProps) {
  const { data = [], isLoading } = usePositions()
  return (
    <Select
      loading={isLoading}
      allowClear
      showSearch
      optionFilterProp="label"
      placeholder="Chọn chức danh"
      options={data.map((p) => ({ value: p.positionId, label: p.name }))}
      {...props}
    />
  )
}

export const ROLE_OPTIONS = (Object.keys(ROLES) as RoleCode[]).map((r) => ({ value: r, label: ROLES[r] }))

const ROLE_COLORS: Record<string, string> = { EMP: 'default', INS: 'blue', TM: 'purple', ADM: 'red' }

export function RoleTags({ roles }: { roles: readonly string[] }) {
  return (
    <>
      {roles.map((r) => (
        <Tag key={r} color={ROLE_COLORS[r]}>{ROLES[r as RoleCode] ?? r}</Tag>
      ))}
    </>
  )
}
