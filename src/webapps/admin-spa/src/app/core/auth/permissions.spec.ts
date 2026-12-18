import { NAVIGATION } from '../constants/navigation.constants';
import { AdminPermission } from './permissions.constants';
import { filterNavItems, hasPermission } from './permissions';

describe('permissions', () => {
  it('allows items without a required permission', () => {
    expect(hasPermission([], undefined)).toBe(true);
    expect(hasPermission([], AdminPermission.PostReview)).toBe(false);
    expect(hasPermission([AdminPermission.PostReview], AdminPermission.PostReview)).toBe(true);
  });

  it('shows only the dashboard when no permission is held', () => {
    const ids = filterNavItems(NAVIGATION, []).map(item => item.id);
    expect(ids).toEqual(['dashboard']);
  });

  it('keeps a group when one child is allowed and drops the rest', () => {
    const items = filterNavItems(NAVIGATION, [AdminPermission.AuditRead]);
    const group = items.find(item => item.id === 'administration');

    expect(group?.children?.map(child => child.id)).toEqual(['audit-log']);
    expect(items.some(item => item.id === 'content')).toBe(false);
  });
});
