import { NAVIGATION } from '../constants/navigation.constants';
import { GatewayPermission } from './permissions.constants';
import { filterNavItems, hasPermission } from './permissions';

describe('permissions', () => {
  it('allows items without a required permission', () => {
    expect(hasPermission([], undefined)).toBe(true);
    expect(hasPermission([], GatewayPermission.ConfigRead)).toBe(false);
    expect(hasPermission([GatewayPermission.ConfigRead], GatewayPermission.ConfigRead)).toBe(true);
  });

  it('shows nothing without the config read permission', () => {
    expect(filterNavItems(NAVIGATION, [])).toEqual([]);
  });

  it('hides the import screen from read-only users', () => {
    const items = filterNavItems(NAVIGATION, [GatewayPermission.ConfigRead]);
    const group = items.find(item => item.id === 'apis-group');

    expect(group?.children?.map(child => child.id)).toEqual(['apis', 'live-config']);
    expect(items.map(item => item.id)).toEqual(['dashboard', 'apis-group', 'clusters', 'subscriptions']);
  });

  it('shows the import screen to API managers', () => {
    const items = filterNavItems(NAVIGATION, [GatewayPermission.ConfigRead, GatewayPermission.ApiManage]);
    const group = items.find(item => item.id === 'apis-group');

    expect(group?.children?.map(child => child.id)).toContain('import');
  });
});
