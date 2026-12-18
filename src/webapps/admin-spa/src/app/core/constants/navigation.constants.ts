import { AdminPermission } from '../auth/permissions.constants';
import { NavItem } from '../model/navigation.model';

/**
 * Single source of truth for the Admin SPA menu and its placeholder routes.
 * Every screen except the dashboard is a placeholder until its feature ships.
 */
export const DASHBOARD_NAV_ITEM: NavItem = {
  id: 'dashboard',
  label: 'Dashboard',
  icon: 'dashboard',
  link: '/dashboard',
};

export const NAVIGATION: readonly NavItem[] = [
  DASHBOARD_NAV_ITEM,
  {
    id: 'content',
    label: 'Content',
    icon: 'content',
    children: [
      { id: 'review-queue', label: 'Review queue', icon: 'review-queue', link: '/review-queue', requiredPermission: AdminPermission.PostReview },
      { id: 'posts', label: 'Posts', icon: 'posts', link: '/posts', requiredPermission: AdminPermission.PostReadAny },
      { id: 'categories', label: 'Categories and tags', icon: 'tag', link: '/categories', requiredPermission: AdminPermission.CategoryManage },
    ],
  },
  {
    id: 'community',
    label: 'Community',
    icon: 'community',
    children: [
      { id: 'comments', label: 'Comment moderation', icon: 'comment', link: '/comments', requiredPermission: AdminPermission.CommentModerate },
      { id: 'users', label: 'Users', icon: 'users', link: '/users', requiredPermission: AdminPermission.UserList },
    ],
  },
  {
    id: 'administration',
    label: 'Administration',
    icon: 'administration',
    children: [
      { id: 'staff', label: 'Staff directory', icon: 'staff', link: '/staff', requiredPermission: AdminPermission.StaffList },
      { id: 'settings', label: 'Settings', icon: 'settings', link: '/settings', requiredPermission: AdminPermission.SettingsRead },
      { id: 'audit-log', label: 'Audit log', icon: 'audit-log', link: '/audit-log', requiredPermission: AdminPermission.AuditRead },
    ],
  },
  {
    id: 'notifications',
    label: 'Notifications',
    icon: 'notifications',
    link: '/notifications',
    requiredPermission: AdminPermission.NotificationReadOwn,
  },
];

/** Leaf items that open a screen, in menu order. */
export function flattenNavLinks(items: readonly NavItem[] = NAVIGATION): NavItem[] {
  return items.flatMap(item => (item.children ? flattenNavLinks(item.children) : [item]));
}
