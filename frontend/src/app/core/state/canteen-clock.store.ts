import { DestroyRef, Injectable, InjectionToken, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { CanteenApiService } from '../api/canteen-api.service';
import { CanteenSettings } from '../models/api.models';
import { CanteenDay, canteenDay, formatCountdown, secondsOfDay } from '../time/canteen-time';

/**
 * Milliseconds on a clock that only moves forward (`performance.now()`), to measure how long ago the API answered. It
 * never says what time it is: the time comes from the API (D31). Specs replace it to move time by hand.
 */
export const ELAPSED_MS = new InjectionToken<() => number>('ELAPSED_MS', { providedIn: 'root', factory: () => () => performance.now() });

/**
 * The canteen's clock as the API gives it (D31): the settings of `GET /api/v1/canteen/settings`, the canteen's day, and
 * the countdown to today's cutoff. The countdown starts from the API's `nowLocal` and adds only the time elapsed since
 * that answer, once a second; at zero it asks the API again, which then says today is closed (R1). Pages call `load()`
 * when they open, so the clock is fresh whenever one is shown.
 */
@Injectable({ providedIn: 'root' })
export class CanteenClockStore {
  private readonly api = inject(CanteenApiService);
  private readonly elapsedMs = inject(ELAPSED_MS);
  private readonly settingsState = signal<CanteenSettings | null>(null);
  /** The elapsed clock at the API's last answer, and at the last tick. */
  private readonly answeredAt = signal(0);
  private readonly tickAt = signal(0);
  private timer: ReturnType<typeof setInterval> | undefined;
  private asking = false;

  readonly settings = this.settingsState.asReadonly();
  readonly day = computed<CanteenDay | null>(() => {
    const settings = this.settingsState();
    return settings ? canteenDay(settings) : null;
  });
  /** The canteen's time now in seconds since midnight: the API's `nowLocal` plus the time elapsed since; null before it loads. */
  readonly nowSeconds = computed<number | null>(() => {
    const settings = this.settingsState();
    if (!settings) return null;
    return secondsOfDay(settings.nowLocal) + Math.floor((this.tickAt() - this.answeredAt()) / 1000);
  });
  /** Seconds until today's cutoff; null before the settings load and once today is closed. */
  readonly secondsToCutoff = computed<number | null>(() => {
    const settings = this.settingsState();
    const now = this.nowSeconds();
    if (!settings || now === null || settings.todayOrdersClosed) return null;
    return Math.max(0, secondsOfDay(settings.orderCutoffLocal) - now);
  });
  /** "1 h 5 min" until today's cutoff, or empty when today is closed or not known yet. */
  readonly countdown = computed(() => {
    const seconds = this.secondsToCutoff();
    return seconds === null ? '' : formatCountdown(seconds);
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => clearInterval(this.timer));
  }

  /** Asks the API for its settings and clock; the returned stream also delivers them to the caller. */
  load(): Observable<CanteenSettings> {
    return this.api.getSettings().pipe(tap(settings => {
      const now = this.elapsedMs();
      this.answeredAt.set(now);
      this.tickAt.set(now);
      this.settingsState.set(settings);
      this.timer ??= setInterval(() => this.tick(), 1000);
    }));
  }

  private tick(): void {
    this.tickAt.set(this.elapsedMs());
    if (this.secondsToCutoff() !== 0 || this.asking) return;
    this.asking = true;
    this.load().subscribe({ next: () => (this.asking = false), error: () => (this.asking = false) });
  }
}
