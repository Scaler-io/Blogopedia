import { Injectable } from '@angular/core';
import { Observable, delay, of } from 'rxjs';
import { DashboardSummary } from '../../model/dashboard.model';
import { IDashboardService } from '../interface/dashboard-service.interface';

/** Dummy dashboard data. Replaced by a Gateway-backed service when the APIs exist. */
@Injectable()
export class DashboardMockService implements IDashboardService {
  getDashboardSummary(): Observable<DashboardSummary> {
    return of<DashboardSummary>({
      metrics: [
        { id: 'pending-review', label: 'Pending review', value: '18', icon: 'pending', delta: '+4', tone: 'accent', hint: 'since yesterday' },
        { id: 'published', label: 'Published this week', value: '42', icon: 'published', delta: '+12%', tone: 'accent', hint: 'vs last week' },
        { id: 'flagged-comments', label: 'Flagged comments', value: '7', icon: 'flag', delta: '+2', tone: 'warn', hint: 'need moderation' },
        { id: 'new-readers', label: 'New readers', value: '1,284', icon: 'readers', delta: '+8%', tone: 'info', hint: 'last 7 days' },
      ],
      reviewQueue: [
        { id: 'p-1001', title: 'Designing a calm reading experience', author: 'Maya Chen', submittedAt: '2 hours ago', category: 'Design' },
        { id: 'p-1002', title: 'A practical guide to event-driven services', author: 'Liam Ortiz', submittedAt: '5 hours ago', category: 'Engineering' },
        { id: 'p-1003', title: 'Writing headlines that earn the click', author: 'Priya Nair', submittedAt: 'Yesterday', category: 'Writing' },
        { id: 'p-1004', title: 'What we learned from a year of blogging', author: 'Noah Smith', submittedAt: 'Yesterday', category: 'Community' },
      ],
      reviewQueueTotal: 18,
      weeklyPublishing: [
        { label: 'Mon', value: 4 },
        { label: 'Tue', value: 6 },
        { label: 'Wed', value: 5 },
        { label: 'Thu', value: 9, highlight: true },
        { label: 'Fri', value: 8, highlight: true },
        { label: 'Sat', value: 4 },
        { label: 'Sun', value: 6 },
      ],
      moderationQueue: [
        { id: 'c-501', handle: '@quickreader', reason: 'Spam link', excerpt: 'Check out this amazing offer for cheap...' },
        { id: 'c-502', handle: '@nightowl', reason: 'Harassment', excerpt: 'This author clearly has no idea what...' },
        { id: 'c-503', handle: '@anon_42', reason: 'Off-topic', excerpt: 'Does anyone know a good recipe for...' },
      ],
      moderationQueueTotal: 7,
    }).pipe(delay(400));
  }
}
