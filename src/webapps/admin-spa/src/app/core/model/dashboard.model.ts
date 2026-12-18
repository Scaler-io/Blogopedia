import { ChartBar } from './chart.model';

/** Tints the KPI icon tile and change pill: accent (growth), warn (needs action), info (audience). */
export type MetricTone = 'accent' | 'warn' | 'info';

export interface DashboardMetric {
  id: string;
  label: string;
  value: string;
  icon: string;
  /** Short change text such as "+12%". */
  delta: string;
  tone: MetricTone;
  hint: string;
}

export interface ReviewQueueItem {
  id: string;
  title: string;
  author: string;
  submittedAt: string;
  category: string;
}

export interface FlaggedComment {
  id: string;
  handle: string;
  reason: string;
  excerpt: string;
}

export interface DashboardSummary {
  metrics: DashboardMetric[];
  reviewQueue: ReviewQueueItem[];
  /** Total submissions waiting, including those not listed in `reviewQueue`. */
  reviewQueueTotal: number;
  /** Posts published per weekday. Peak days are highlighted. */
  weeklyPublishing: ChartBar[];
  moderationQueue: FlaggedComment[];
  moderationQueueTotal: number;
}
