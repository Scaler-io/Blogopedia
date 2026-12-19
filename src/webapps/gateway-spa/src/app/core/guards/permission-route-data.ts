/** Route `data` shape read by page headers and the permission guard. */
export interface AdminRouteData {
  title?: string;
  /** Subtitle under the page title. */
  description?: string;
  /** `bp:*` icon name from `core/icons/admin-icons.ts`. */
  icon?: string;
  requiredPermission?: string;
}
