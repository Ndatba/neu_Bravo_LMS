// Vai trò cố định (FR01-08). Mã khớp UserRoles.RoleCode.
export const ROLES = {
  EMP: 'Nhân viên',
  INS: 'Giảng viên',
  TM: 'Quản lý đào tạo',
  ADM: 'Quản trị hệ thống',
} as const
export type RoleCode = keyof typeof ROLES

export const hasAnyRole = (userRoles: readonly string[] | undefined, allowed?: readonly RoleCode[]) =>
  !allowed || allowed.length === 0 || allowed.some((r) => userRoles?.includes(r))
