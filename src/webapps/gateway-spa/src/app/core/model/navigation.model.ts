export interface NavItem {
  /** Stable key used for tracking and expanded-group state. */
  id: string;
  label: string;
  /** Material icon ligature name. */
  icon: string;
  /** Absolute router link. Groups have no link of their own. */
  link?: string;
  /** Permission claim required to see and open this item. */
  requiredPermission?: string;
  /** Sub-items of an expandable group. */
  children?: NavItem[];
}
