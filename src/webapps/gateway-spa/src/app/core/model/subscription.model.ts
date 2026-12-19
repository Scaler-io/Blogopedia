import { AuditFields } from './common.model';

export type SubscriptionStatus = 'Active' | 'Suspended' | 'Revoked';
export type SubscriptionKeySlot = 'Primary' | 'Secondary';

export const SUBSCRIPTION_STATUSES: readonly SubscriptionStatus[] = ['Active', 'Suspended', 'Revoked'];

export interface SubscriptionRequest {
  name: string;
  owner?: string | null;
  contactEmail?: string | null;
  description?: string | null;
  expiresAt?: string | null;
  apiIds: string[];
}

export interface SubscriptionApi {
  apiId: string;
  name: string;
  slug: string;
}

export interface SubscriptionKey {
  slot: SubscriptionKeySlot;
  keyHint: string;
  createdAt: string;
}

export interface Subscription extends AuditFields {
  id: string;
  name: string;
  owner?: string | null;
  contactEmail?: string | null;
  description?: string | null;
  status: SubscriptionStatus;
  expiresAt?: string | null;
  apis: SubscriptionApi[];
  keys: SubscriptionKey[];
}

export interface SubscriptionSummary {
  id: string;
  name: string;
  owner?: string | null;
  status: SubscriptionStatus;
  expiresAt?: string | null;
  apiCount: number;
  updatedAt: string;
}

/** Returned once on create. The keys are never stored by the SPA. */
export interface SubscriptionCreated {
  subscription: Subscription;
  primaryKey: string;
  secondaryKey: string;
}

/** Returned once on regenerate. */
export interface SubscriptionKeySecret {
  subscriptionId: string;
  slot: SubscriptionKeySlot;
  key: string;
  keyHint: string;
}

export interface SubscriptionListQuery {
  page: number;
  pageSize: number;
  status?: SubscriptionStatus | null;
  apiId?: string | null;
  search?: string | null;
}
