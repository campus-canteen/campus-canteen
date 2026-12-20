// The side read of Dishes and Forecast (Sprint 8 item 4, `recentLikes`): the canteen's settings, then route 30 for
// the last 30 days. A page spec answers it with `answerRecentLikes` where the ratings matter, and `drainRecentLikes` in
// its `afterEach` answers whatever is left, so `http.verify()` still proves nothing else was sent.
import { HttpTestingController } from '@angular/common/http/testing';
import { CanteenSettings, PeriodReportDish } from '../app/core/models/api.models';
import { periodReport, settings } from './api-fakes';

export const SETTINGS_URL = '/api/v1/canteen/settings';
export const PERIOD_URL = '/api/v1/reports/period';

/** A dish of route 30 with only what the liked share needs set; the counts are any. */
export function ratedDish(menuItemId: string, likedShare: number | null, ratings: number): PeriodReportDish {
  return {
    menuItemId, name: 'Rated dish', category: 'Main', daysOnMenu: 1, cooked: 10, ordered: 5, pickedUp: 5, noShow: 0, turnedAway: 0,
    thumbsUp: likedShare === null ? 0 : Math.round(likedShare * ratings), ratings, likedShare,
    leftover: 5, wasted: 5, noShowValue: 0
  };
}

/** Answers the settings, then route 30 with `dishes`; returns the period request, for its parameters. */
export function answerRecentLikes(http: HttpTestingController, dishes: PeriodReportDish[], clock: Partial<CanteenSettings> = {}) {
  http.expectOne(SETTINGS_URL).flush(settings(clock));
  const period = http.expectOne(request => request.url === PERIOD_URL);
  period.flush(periodReport({ days: [], dishes }));
  return period.request;
}

/**
 * Answers any side read still waiting, with no ratings: for `afterEach`, before `http.verify()`. A request the page
 * cancelled when it was destroyed (MIN-04, `takeUntilDestroyed`) is left alone: it cannot be answered.
 */
export function drainRecentLikes(http: HttpTestingController): void {
  http.match(SETTINGS_URL).filter(request => !request.cancelled).forEach(request => request.flush(settings()));
  http.match(request => request.url === PERIOD_URL).filter(request => !request.cancelled)
    .forEach(request => request.flush(periodReport({ days: [], dishes: [] })));
}
