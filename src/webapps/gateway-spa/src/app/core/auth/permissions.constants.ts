/**
 * Gateway permission claim names. Mirrors the `Gateway*` entries of `Permissions.Admin`
 * in `Blogopedia.Contracts`.
 */
export const GatewayPermission = {
  ConfigRead: 'gateway-config:read',
  ApiManage: 'gateway-api:manage',
  SubscriptionManage: 'gateway-subscription:manage',
} as const;

export type GatewayPermissionName = (typeof GatewayPermission)[keyof typeof GatewayPermission];
