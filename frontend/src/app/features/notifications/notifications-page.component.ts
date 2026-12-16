import { Component, DestroyRef, LOCALE_ID, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { NotificationsApiService } from '../../core/api/notifications-api.service';
import { problemMessage } from '../../core/api/api-error';
import { NotificationsPage, StudentNotification } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { NotificationsStore } from '../../core/state/notifications.store';
import { formatInstant } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { NotificationLink, notificationLink, notificationText } from './notification-text';

/**
 * The student's notifications at `/notifications` (UC-41, D70, R39): newest first as a table, one page of the API's
 * (route 56) at a time with *Newer* and *Older*, each with what it is about in words, when, whether it is new, and a link
 * to act on it. *Mark all as read* (route 57) clears the bell's count; opening the page reads, it never marks. Which kinds
 * also come by email is chosen in *Profile* (R40).
 */
@Component({
  selector: 'cc-notifications-page',
  imports: [RouterLink, ButtonComponent, TableFrameComponent, TableComponent],
  template: `
    <main class="mx-auto max-w-[900px] px-4 py-6 md:px-8 md:py-10">
      <h1 id="notifications-title" tabindex="-1" class="font-display text-4xl font-bold text-fg outline-none md:text-5xl" i18n="@@nav.notifications">Notifications</h1>
      <div aria-live="polite">
        @if (error()) { <div role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }
        @if (done()) { <div role="status" class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" data-done>{{ done() }}</div> }
      </div>
      @if (page(); as current) {
        <div class="mt-6 flex flex-wrap items-center justify-between gap-3">
          <p class="text-sm text-fg-muted" i18n="@@notifications.emailHint">Choose in <a routerLink="/me" class="font-semibold text-fg underline underline-offset-2">Profile</a> which ones also come by email.</p>
          @if (current.unreadCount) {
            <button ccButton variant="secondary" type="button" (click)="markAll()" [disabled]="marking()" data-mark-all i18n="@@notifications.markAll">Mark all as read</button>
          }
        </div>
        @if (current.items.length) {
          <cc-table-frame class="mt-4" label="Notifications" i18n-label="@@nav.notifications">
            <table ccTable data-notifications>
              <thead>
                <tr>
                  <th scope="col" i18n="@@notifications.what">What</th>
                  <th scope="col" class="w-px" i18n="@@notifications.state">State</th>
                </tr>
              </thead>
              <tbody>
                @for (item of current.items; track item.id) {
                  <tr [attr.data-notification]="item.kind" [attr.data-unread]="item.isRead ? null : ''">
                    <td>
                      <span class="block text-fg" [class.font-semibold]="!item.isRead">{{ text(item) }}</span>
                      <span class="block font-display text-fg-muted">{{ when(item) }}</span>
                      @if (link(item); as to) {
                        <a [routerLink]="to.path" [queryParams]="to.queryParams" class="inline-flex min-h-tap items-center whitespace-nowrap text-fg underline underline-offset-2">{{ to.label }}</a>
                      }
                    </td>
                    <td class="whitespace-nowrap">
                      @if (item.isRead) {
                        <span class="text-sm text-fg-muted" i18n="@@notifications.read">Read</span>
                      } @else {
                        <span class="rounded-sm bg-action px-2 py-0.5 text-sm font-semibold text-on-action" i18n="@@notifications.new">New</span>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </cc-table-frame>
          @if (pages() > 1) {
            <nav class="mt-4 flex flex-wrap items-center justify-between gap-3" aria-label="Notification pages" i18n-aria-label="@@notifications.pages">
              <button ccButton variant="secondary" (click)="open(current.page - 1)" [disabled]="loading() || current.page <= 1" data-newer i18n="@@wallet.newer">Newer</button>
              <p class="text-sm text-fg-muted" i18n="@@wallet.pageOf">Page {{ current.page }} of {{ pages() }}</p>
              <button ccButton variant="secondary" (click)="open(current.page + 1)" [disabled]="loading() || current.page >= pages()" data-older i18n="@@wallet.older">Older</button>
            </nav>
          }
        } @else {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center" data-none>
            <p class="font-display text-xl font-bold text-fg" i18n="@@notifications.none">Nothing yet.</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@notifications.noneHint">A sold-out dish you wait for, a card top-up and an order not picked up show up here.</p>
          </div>
        }
      } @else if (loading()) {
        <div class="mt-8 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status" i18n="@@notifications.loading">Loading your notifications…</div>
      }
    </main>
  `
})
export class NotificationsPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(NotificationsApiService);
  private readonly store = inject(NotificationsStore);
  private readonly clock = inject(CanteenClockStore);
  private readonly locale = inject(LOCALE_ID);
  private readonly focus = focusWhenRendered();
  readonly page = signal<NotificationsPage | null>(null);
  readonly loading = signal(true);
  readonly marking = signal(false);
  readonly error = signal('');
  readonly done = signal('');
  readonly pages = computed(() => {
    const page = this.page();
    return page ? Math.max(1, Math.ceil(page.totalCount / page.pageSize)) : 1;
  });

  constructor() {
    this.read(1);
  }

  open(page: number): void {
    this.read(page, true);
  }

  text(notification: StudentNotification): string {
    return notificationText(notification, this.locale);
  }

  link(notification: StudentNotification): NotificationLink {
    return notificationLink(notification);
  }

  when(notification: StudentNotification): string {
    return formatInstant(notification.createdAtUtc, this.clock.settings()?.timeZone ?? 'UTC');
  }

  /** Every unread one read (route 57); the button goes, so the focus goes to the heading if it was on the button. */
  markAll(): void {
    this.marking.set(true);
    this.notify('');
    this.api.markRead({ all: true }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.marking.set(false);
        this.page.update(page => page ? { ...page, unreadCount: 0, items: page.items.map(item => ({ ...item, isRead: true })) } : page);
        this.store.set(0);
        this.notify($localize`:@@notifications.allRead:All marked as read.`);
        this.focus('#notifications-title', { ifLost: true });
      },
      error: (error: unknown) => {
        this.marking.set(false);
        this.notify('', problemMessage(error, $localize`:@@notifications.markFailed:They could not be marked as read. Please try again.`));
      }
    });
  }

  private read(page: number, moveFocus = false): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({ settings: this.clock.load(), page: this.api.getMine(page) }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ page: answer }) => {
        this.page.set(answer);
        this.store.set(answer.unreadCount);
        this.loading.set(false);
        if (moveFocus) this.focus('#notifications-title');
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.notify('', problemMessage(error, $localize`:@@notifications.loadFailed:Your notifications could not be loaded. Please try again.`));
      }
    });
  }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.done.set(message);
    this.error.set(error);
  }
}
