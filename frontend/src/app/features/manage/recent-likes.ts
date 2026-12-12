import { Signal, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { switchMap } from 'rxjs';
import { ReportsApiService } from '../../core/api/reports-api.service';
import { Guid } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { addDays } from '../../core/time/canteen-time';

/** How many days, the canteen's today included, the liked share beside Dishes and Forecast covers (Sprint 8 item 4). */
export const RECENT_LIKES_DAYS = 30;

/** A dish's ratings over those days: the API's share of thumbs up (null with no rating, never 0) and their number. */
export interface RecentLike {
  likedShare: number | null;
  ratings: number;
}

/** A dish with no rating in those days, or on no menu in them: the dash. */
export const NOT_RATED: RecentLike = { likedShare: null, ratings: 0 };

/**
 * The last {@link RECENT_LIKES_DAYS} days' ratings per dish, from route 30 (`GET /reports/period`, manager only), for
 * `[today − 29, today]` with the canteen's today from the API (D31), never the browser's. No route of its own: the
 * period report already has each dish's `thumbsUp`, `ratings` and `likedShare` (R31, D65). A side read: until it
 * answers, and if it fails, every dish shows the dash and the page works as before (no banner). Call it in a field
 * initialiser; the request ends with the page.
 */
export function recentLikes(): Signal<ReadonlyMap<Guid, RecentLike>> {
  const likes = signal<ReadonlyMap<Guid, RecentLike>>(new Map());
  const reports = inject(ReportsApiService);
  inject(CanteenClockStore).load()
    .pipe(
      switchMap(settings => reports.getPeriod(addDays(settings.today, 1 - RECENT_LIKES_DAYS), settings.today)),
      takeUntilDestroyed()
    )
    .subscribe({
      next: report => likes.set(new Map(report.dishes.map(dish => [dish.menuItemId, { likedShare: dish.likedShare, ratings: dish.ratings }]))),
      // The dashes stay: the page's own data is what matters, and it has its own message when it fails.
      error: () => undefined
    });
  return likes.asReadonly();
}
