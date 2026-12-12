import { useState } from 'react'
import {
  App, Button, Card, Checkbox, DatePicker, Dropdown, Form, Input, Modal, Select, Space, Tooltip, Typography,
} from 'antd'
import DataTable from '../../components/DataTable'
import type { ColumnsType } from 'antd/es/table'
import { MoreOutlined, PlusOutlined } from '@ant-design/icons'
import {
  useCreateUser, useLockUser, useResetPassword, useSetRoles, useUnlockUser, useUpdateUser, useUsers, type UserFilter,
} from '../../api/admin'
import type { CreateUserRequest, UserListItem } from '../../api/types'
import { useMe } from '../../api/auth'
import { DepartmentSelect, PositionSelect, ROLE_OPTIONS } from '../../components/OrgSelects'
import FilterBar, { SearchBox } from '../../components/FilterBar'
import PageHeader from '../../components/PageHeader'
import StatusTag, { LabelTag } from '../../components/StatusTag'
import { roleNames } from '../../auth/roles'
import type { Dayjs } from 'dayjs'
import dayjs, { fmtDate, fmtDateTime } from '../../lib/time'
import { ACCOUNT_STATUS, PASSWORD_HINT } from '../../lib/labels'
import { pager, useListFilter } from '../../lib/listFilter'

type Dialog =
  | { kind: 'create' }
  | { kind: 'edit' | 'roles' | 'reset' | 'lock'; user: UserListItem }
  | null

/** FR01-06, FR01-08: quản lý tài khoản và vai trò (QTH). */
export default function UsersPage() {
  const { filter, patch, clear, active, setPage } = useListFilter<UserFilter>({ page: 1, pageSize: 20 })
  const [q, setQ] = useState<string>() // tên, email là dữ liệu cá nhân nên không đưa lên URL
  const [dialog, setDialog] = useState<Dialog>(null)
  const { data, isFetching } = useUsers({ ...filter, q })
  const { data: me } = useMe()
  const unlock = useUnlockUser()
  const { message } = App.useApp()

  const columns: ColumnsType<UserListItem> = [
    { title: 'Mã NV', dataIndex: 'employeeCode', width: 100 },
    {
      title: 'Họ tên',
      render: (_, u) => (
        <>
          <div>{u.fullName}</div>
          <div className="bravo-sub">{u.username} · {u.email}</div>
        </>
      ),
    },
    { title: 'Phòng ban', dataIndex: 'departmentName', responsive: ['md'] },
    { title: 'Chức danh', dataIndex: 'positionName', responsive: ['lg'] },
    { title: 'Ngày vào làm', dataIndex: 'hireDate', width: 120, render: (v) => (v ? fmtDate(v) : '—'), responsive: ['xl'] },
    { title: 'Vai trò', render: (_, u) => roleNames(u.roles) },
    {
      title: 'Trạng thái',
      width: 150,
      render: (_, u) => (
        u.isTemporarilyLocked && u.status === 'ACTIVE'
          ? <Tooltip title="Đăng nhập sai nhiều lần"><span tabIndex={0}><StatusTag tone="warning">Tạm khóa</StatusTag></span></Tooltip>
          : <LabelTag map={ACCOUNT_STATUS} code={u.status} />
      ),
    },
    { title: 'Đăng nhập gần nhất', dataIndex: 'lastLoginAt', render: (v) => fmtDateTime(v) || '—', responsive: ['xl'], width: 170 },
    {
      title: 'Thao tác',
      width: 88,
      align: 'right',
      render: (_, u) => {
        const self = u.userId === me?.userId
        const locked = u.status === 'LOCKED' || u.isTemporarilyLocked
        return (
          <Dropdown
            trigger={['click']}
            menu={{
              items: [
                { key: 'edit', label: 'Sửa thông tin', onClick: () => setDialog({ kind: 'edit', user: u }) },
                { key: 'roles', label: 'Vai trò', onClick: () => setDialog({ kind: 'roles', user: u }) },
                { key: 'reset', label: 'Đặt lại mật khẩu', disabled: self, onClick: () => setDialog({ kind: 'reset', user: u }) },
                { type: 'divider' },
                locked
                  ? {
                      key: 'unlock', label: 'Mở khóa',
                      onClick: () => unlock.mutate(u.userId, { onSuccess: () => message.success(`Đã mở khóa ${u.username}`) }),
                    }
                  : { key: 'lock', label: 'Khóa tài khoản', danger: true, disabled: self, onClick: () => setDialog({ kind: 'lock', user: u }) },
              ],
            }}
          >
            <Button type="text" size="small" icon={<MoreOutlined />} aria-label={`Thao tác với ${u.username}`} />
          </Dropdown>
        )
      },
    },
  ]

  return (
    <>
      <PageHeader title="Tài khoản và vai trò"
        actions={<Button type="primary" icon={<PlusOutlined />} onClick={() => setDialog({ kind: 'create' })}>Thêm tài khoản</Button>} />
      <Card>
      <FilterBar active={active || !!q} onClear={() => { setQ(undefined); clear() }}>
        <SearchBox label="Tìm tài khoản" placeholder="Mã nhân viên, tên, email" value={q} onSearch={(v) => { setQ(v); patch({}) }} />
        <DepartmentSelect style={{ width: 220 }} includeInactive placeholder="Phòng ban" aria-label="Phòng ban" value={filter.departmentId} onChange={(v) => patch({ departmentId: v as number | undefined })} />
        <Select
          placeholder="Vai trò"
          aria-label="Vai trò"
          allowClear
          value={filter.role}
          style={{ width: 180 }}
          options={ROLE_OPTIONS}
          onChange={(v) => patch({ role: v })}
        />
        <Select
          placeholder="Trạng thái"
          aria-label="Trạng thái"
          allowClear
          value={filter.status}
          style={{ width: 160 }}
          options={Object.entries(ACCOUNT_STATUS).map(([value, [label]]) => ({ value, label }))}
          onChange={(v) => patch({ status: v })}
        />
      </FilterBar>
      <DataTable
        rowKey="userId"
        size="middle"
        loading={isFetching}
        columns={columns}
        dataSource={data?.items}
        scroll={{ x: 900 }}
        locale={{ emptyText: 'Không có tài khoản phù hợp bộ lọc.' }}
        pagination={pager(filter, data?.total, 'tài khoản', setPage)}
      />

      </Card>
      {(dialog?.kind === 'create' || dialog?.kind === 'edit') && (
        <UserFormModal user={dialog.kind === 'edit' ? dialog.user : undefined} onClose={() => setDialog(null)} />
      )}
      {dialog?.kind === 'roles' && <RolesModal user={dialog.user} isSelf={dialog.user.userId === me?.userId} onClose={() => setDialog(null)} />}
      {dialog?.kind === 'reset' && <ResetPasswordModal user={dialog.user} onClose={() => setDialog(null)} />}
      {dialog?.kind === 'lock' && <LockModal user={dialog.user} onClose={() => setDialog(null)} />}
    </>
  )
}

type UserForm = Omit<CreateUserRequest, 'hireDate'> & { hireDate?: Dayjs | null }

function UserFormModal({ user, onClose }: { user?: UserListItem; onClose: () => void }) {
  const [form] = Form.useForm<UserForm>()
  const create = useCreateUser()
  const update = useUpdateUser()
  const { message } = App.useApp()
  const saving = create.isPending || update.isPending

  const submit = (form: UserForm) => {
    const v = { ...form, positionId: form.positionId ?? null, hireDate: form.hireDate?.format('YYYY-MM-DD') ?? null }
    const done = () => {
      message.success(user ? 'Đã cập nhật tài khoản' : 'Đã tạo tài khoản')
      onClose()
    }
    if (user) update.mutate({ id: user.userId, ...v }, { onSuccess: done })
    else create.mutate(v, { onSuccess: done })
  }

  return (
    <Modal
      open
      title={user ? `Sửa tài khoản ${user.username}` : 'Thêm tài khoản'}
      okText={user ? 'Lưu' : 'Tạo tài khoản'}
      onOk={form.submit}
      confirmLoading={saving}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        form={form}
        layout="vertical"
        onFinish={submit}
        initialValues={user ? { ...user, positionId: user.positionId ?? undefined, hireDate: user.hireDate ? dayjs(user.hireDate) : undefined } : { roles: ['EMP'] }}
      >
        <Space.Compact block>
          <Form.Item name="employeeCode" label="Mã nhân viên" rules={[{ required: true, max: 20 }]} style={{ flex: 1, marginRight: 8 }}>
            <Input />
          </Form.Item>
          <Form.Item name="username" label="Tên đăng nhập" style={{ flex: 1 }}
            rules={user ? [] : [{ required: true }, { pattern: /^[a-z0-9._-]{3,50}$/, message: 'Chữ thường không dấu, số, . _ -' }]}>
            <Input disabled={!!user} />
          </Form.Item>
        </Space.Compact>
        <Form.Item name="fullName" label="Họ tên" rules={[{ required: true, max: 150 }]}>
          <Input />
        </Form.Item>
        <Form.Item name="email" label="Email" rules={[{ required: true, type: 'email', max: 150 }]}>
          <Input />
        </Form.Item>
        <Form.Item name="departmentId" label="Phòng ban" rules={[{ required: true, message: 'Chọn phòng ban' }]}>
          <DepartmentSelect />
        </Form.Item>
        <Form.Item name="positionId" label="Chức danh">
          <PositionSelect />
        </Form.Item>
        <Form.Item name="hireDate" label="Ngày vào làm" extra="Dùng để lọc nhân viên mới khi giao học; có thể để trống.">
          <DatePicker format="DD/MM/YYYY" placeholder="Chọn ngày" style={{ width: '100%' }} />
        </Form.Item>
        {!user && (
          <>
            <Form.Item name="roles" label="Vai trò" rules={[{ required: true, message: 'Chọn ít nhất một vai trò' }]}>
              <Checkbox.Group options={ROLE_OPTIONS} />
            </Form.Item>
            <Form.Item name="initialPassword" label="Mật khẩu ban đầu" extra={PASSWORD_HINT}
              rules={[{ required: true }, { min: 8 }]}>
              <Input.Password autoComplete="new-password" />
            </Form.Item>
          </>
        )}
      </Form>
    </Modal>
  )
}

function RolesModal({ user, isSelf, onClose }: { user: UserListItem; isSelf: boolean; onClose: () => void }) {
  const [roles, setRoles] = useState<string[]>(user.roles)
  const setRolesMutation = useSetRoles()
  const { message } = App.useApp()
  return (
    <Modal
      open
      title={`Vai trò của ${user.fullName}`}
      okText="Lưu"
      okButtonProps={{ disabled: roles.length === 0 }}
      confirmLoading={setRolesMutation.isPending}
      onCancel={onClose}
      onOk={() =>
        setRolesMutation.mutate({ id: user.userId, roles }, {
          onSuccess: () => {
            message.success('Đã cập nhật vai trò')
            onClose()
          },
        })
      }
    >
      <Checkbox.Group
        value={roles}
        onChange={(v) => setRoles(v as string[])}
        options={ROLE_OPTIONS.map((o) => ({ ...o, disabled: isSelf && o.value === 'ADM' }))}
        style={{ display: 'flex', flexDirection: 'column', gap: 8 }}
      />
      <Typography.Paragraph type="secondary" style={{ marginTop: 16, marginBottom: 0 }}>
        Người dùng sẽ phải đăng nhập lại để nhận quyền mới. Một tài khoản có thể vừa học vừa giảng dạy;
        quyền với từng khóa/lớp còn tùy phân công.
      </Typography.Paragraph>
    </Modal>
  )
}

function ResetPasswordModal({ user, onClose }: { user: UserListItem; onClose: () => void }) {
  const [form] = Form.useForm<{ newPassword: string }>()
  const reset = useResetPassword()
  const { message } = App.useApp()
  return (
    <Modal open title={`Đặt lại mật khẩu cho ${user.username}`} okText="Đặt lại mật khẩu" onOk={form.submit}
      confirmLoading={reset.isPending} onCancel={onClose} destroyOnHidden>
      <Form form={form} layout="vertical"
        onFinish={(v) => reset.mutate({ id: user.userId, newPassword: v.newPassword }, {
          onSuccess: () => {
            message.success('Đã đặt lại mật khẩu; các phiên đăng nhập của người dùng đã bị đăng xuất')
            onClose()
          },
        })}>
        <Form.Item name="newPassword" label="Mật khẩu mới" extra={PASSWORD_HINT} rules={[{ required: true }, { min: 8 }]}>
          <Input.Password autoComplete="new-password" />
        </Form.Item>
      </Form>
    </Modal>
  )
}

function LockModal({ user, onClose }: { user: UserListItem; onClose: () => void }) {
  const [form] = Form.useForm<{ reason?: string }>()
  const lock = useLockUser()
  const { message } = App.useApp()
  return (
    <Modal open title={`Khóa tài khoản ${user.username}?`} okText="Khóa tài khoản" okButtonProps={{ danger: true }}
      onOk={form.submit} confirmLoading={lock.isPending} onCancel={onClose} destroyOnHidden>
      <Typography.Paragraph>
        {user.fullName} sẽ bị đăng xuất ngay và không đăng nhập được. Lịch sử học tập vẫn được giữ nguyên.
      </Typography.Paragraph>
      <Form form={form} layout="vertical"
        onFinish={(v) => lock.mutate({ id: user.userId, reason: v.reason }, {
          onSuccess: () => {
            message.success('Đã khóa tài khoản')
            onClose()
          },
        })}>
        <Form.Item name="reason" label="Lý do (ghi vào nhật ký)" rules={[{ max: 500 }]}>
          <Input.TextArea rows={2} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
