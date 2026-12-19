import { NavItem } from '../model/navigation.model';

export type StoredPermissions = readonly string[] | null | undefined;

export function hasPermission(permissions: StoredPermissions, required: string | undefined): boolean {
  if (!required) {
    return true;
  }
  return !!permissions?.includes(required);
}

export function hasAnyPermission(permissions: StoredPermissions, required: readonly string[]): boolean {
  return required.some(permission => hasPermission(permissions, permission));
}

/** Keeps the items the user may open. Groups survive only when a child survives. */
export function filterNavItems(items: readonly NavItem[], permissions: StoredPermissions): NavItem[] {
  return items.reduce<NavItem[]>((visible, item) => {
    if (item.children) {
      const children = filterNavItems(item.children, permissions);
      if (children.length) {
        visible.push({ ...item, children });
      }
    } else if (hasPermission(permissions, item.requiredPermission)) {
      visible.push(item);
    }
    return visible;
  }, []);
}
