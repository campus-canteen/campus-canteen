import { Injectable, inject, signal } from '@angular/core';
import { NotificationsApiService } from '../api/notifications-api.service';

/**
 * How many of the signed-in student's notifications are unread (D70, R39), for the bell in the student's bar. The
 * shell calls `refresh()` when it opens, on every navigation and every `NOTIFICATIONS_REFRESH_MS`; the notifications
 * page sets it from its own answer and after marking read. A failed read keeps the last count (the bell is a hint).
 * Forgotten on sign-out (`reset`).
 */
@Injectable({ providedIn: 'root' })
export class NotificationsStore {
  private readonly api = inject(NotificationsApiService);
  private readonly unreadState = signal(0);
  /** Counts the reads, so only the last one sent may change the count. */
  private reads = 0;

  readonly unread = this.unreadState.asReadonly();

  refresh(): void {
    const read = ++this.reads;
    this.api.getMine().subscribe({
      next: page => { if (read === this.reads) this.unreadState.set(page.unreadCount); },
      error: () => undefined
    });
  }

  /** The count a page just read, which also outdates any read still on its way. */
  set(unread: number): void {
    this.reads++;
    this.unreadState.set(unread);
  }

  reset(): void {
    this.set(0);
  }
}

/** How often the student's bar reads the unread count again while it is open (ms). */
export const NOTIFICATIONS_REFRESH_MS = 60_000;
