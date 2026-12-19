/** Signed-in admin-tenant account as seen by the SPA. Built from OIDC claims. */
export interface AuthUser {
  sub: string;
  name: string;
  email: string;
  tenant: string;
  roles: string[];
  permissions: string[];
}
