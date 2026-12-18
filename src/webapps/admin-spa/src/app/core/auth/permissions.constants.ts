/**
 * Admin-tenant permission claim names. Mirrors `Permissions.Admin` in
 * `Blogopedia.Contracts`. Only the permissions the SPA menu needs today.
 */
export const AdminPermission = {
  PostReadAny: 'post:read-any',
  PostReview: 'post:review',
  CategoryManage: 'category:manage',
  CommentModerate: 'comment:moderate',
  UserList: 'user:list',
  StaffList: 'staff:list',
  SettingsRead: 'settings:read',
  AuditRead: 'audit:read',
  NotificationReadOwn: 'notification:read-own',
} as const;

export type AdminPermissionName = (typeof AdminPermission)[keyof typeof AdminPermission];
