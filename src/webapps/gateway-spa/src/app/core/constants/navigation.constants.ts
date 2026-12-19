import { GatewayPermission } from '../auth/permissions.constants';
import { NavItem } from '../model/navigation.model';

/** Single source of truth for the Gateway SPA menu. */
export const DASHBOARD_NAV_ITEM: NavItem = {
  id: 'dashboard',
  label: 'Dashboard',
  icon: 'dashboard',
  link: '/dashboard',
  requiredPermission: GatewayPermission.ConfigRead,
};

export const NAVIGATION: readonly NavItem[] = [
  DASHBOARD_NAV_ITEM,
  {
    id: 'apis-group',
    label: 'APIs',
    icon: 'apis',
    children: [
      { id: 'apis', label: 'Onboarded APIs', icon: 'apis', link: '/apis', requiredPermission: GatewayPermission.ConfigRead },
      { id: 'import', label: 'Import from OpenAPI', icon: 'import', link: '/import', requiredPermission: GatewayPermission.ApiManage },
      { id: 'live-config', label: 'Live config', icon: 'live', link: '/apis/live', requiredPermission: GatewayPermission.ConfigRead },
    ],
  },
  {
    id: 'clusters',
    label: 'Clusters',
    icon: 'clusters',
    link: '/clusters',
    requiredPermission: GatewayPermission.ConfigRead,
  },
  {
    id: 'subscriptions',
    label: 'Subscriptions',
    icon: 'key',
    link: '/subscriptions',
    requiredPermission: GatewayPermission.ConfigRead,
  },
];

/** Leaf items that open a screen, in menu order. */
export function flattenNavLinks(items: readonly NavItem[] = NAVIGATION): NavItem[] {
  return items.flatMap(item => (item.children ? flattenNavLinks(item.children) : [item]));
}
