import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { NotificationsPageComponent } from './notifications-page.component';
import { NotificationsStore } from '../../core/state/notifications.store';
import { NotificationsPage } from '../../core/models/api.models';
import { notification, notificationsPage, settings } from '../../../testing/api-fakes';
import { words } from '../../../testing/dom';

describe('NotificationsPageComponent', () => {
  let fixture: ComponentFixture<NotificationsPageComponent>;
  let http: HttpTestingController;
  const page = () => fixture.nativeElement as HTMLElement;
  const markAll = () => page().querySelector('[data-mark-all]') as HTMLButtonElement | null;

  function answer(answerPage: NotificationsPage, pageNumber = 1): void {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    const request = http.expectOne(r => r.url === '/api/v1/me/notifications');
    expect(request.request.params.get('page')).toBe(String(pageNumber));
    request.flush(answerPage);
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(NotificationsPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given a page, when it loads, then each notification shows its words, its time, a link and whether it is new', () => {
    answer(notificationsPage({
      items: [notification({ dishName: 'Tomato soup' }), notification({ kind: 'TopUpCredited', isRead: true, menuDate: null, dishName: null, amount: 50 })],
      totalCount: 2, unreadCount: 1
    }));

    const rows = Array.from(page().querySelectorAll('tbody tr')) as HTMLElement[];
    expect(words(rows[0])).toContain('Tomato soup is back for Tue 3 Nov');
    expect(words(rows[0])).toContain('Mon 2 Nov, 09:40');
    expect(rows[0].querySelector('a')?.getAttribute('href')).toBe('/?day=2026-11-03');
    expect(rows[0].hasAttribute('data-unread')).toBe(true);
    expect(words(rows[0])).toContain('New');
    expect(words(rows[1])).toContain('Read');
    expect(rows[1].querySelector('a')?.getAttribute('href')).toBe('/wallet');
  });

  it('given a page, when it loads, then the bell’s count takes its unread count', () => {
    answer(notificationsPage({ unreadCount: 4 }));

    expect(TestBed.inject(NotificationsStore).unread()).toBe(4);
  });

  it('given nothing yet, when it loads, then it says so and offers no Mark all as read', () => {
    answer(notificationsPage({ items: [], totalCount: 0, unreadCount: 0 }));

    expect(page().querySelector('[data-none]')?.textContent).toContain('Nothing yet.');
    expect(markAll()).toBeNull();
  });

  it('given unread ones, when Mark all as read is pressed, then it POSTs all, shows them read, clears the count and says so', () => {
    answer(notificationsPage());

    markAll()!.click();
    const request = http.expectOne('/api/v1/me/notifications/read');
    expect(request.request.body).toEqual({ all: true });
    request.flush(null);
    fixture.detectChanges();

    expect(words(page().querySelector('tbody tr')!)).toContain('Read');
    expect(markAll()).toBeNull();
    expect(TestBed.inject(NotificationsStore).unread()).toBe(0);
    expect(page().querySelector('[data-done]')?.textContent).toContain('All marked as read.');
  });

  it('given Mark all as read pressed, when the button goes, then the focus goes to the heading', async () => {
    answer(notificationsPage());
    markAll()!.focus();

    markAll()!.click();
    http.expectOne('/api/v1/me/notifications/read').flush(null);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(document.activeElement?.id).toBe('notifications-title');
  });

  const markOnes = () => Array.from(page().querySelectorAll<HTMLButtonElement>('[data-mark-read]'));

  it('given two unread, when one is marked as read, then it POSTs its id, only it is read, the count drops and the focus goes on', async () => {
    const items = [notification({ dishName: 'Tomato soup' }), notification({ dishName: 'Apple pie' })];
    answer(notificationsPage({ items, totalCount: 2, unreadCount: 2 }));
    const name = markOnes()[0].getAttribute('aria-label');

    markOnes()[0].focus();
    markOnes()[0].click();
    const request = http.expectOne('/api/v1/me/notifications/read');
    request.flush(null);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(name).toContain('Mark as read: Tomato soup is back');
    expect(request.request.body).toEqual({ ids: [items[0].id] });
    expect(Array.from(page().querySelectorAll('tbody tr')).map(row => row.hasAttribute('data-unread'))).toEqual([false, true]);
    expect(TestBed.inject(NotificationsStore).unread()).toBe(1);
    expect(page().querySelector('[data-one-done]')?.textContent).toBe('Marked as read.');
    expect(document.activeElement).toBe(markOnes()[0]);
    expect(markAll()).not.toBeNull();
  });

  it('given the last unread, when it is marked as read, then Mark all as read goes and the focus goes to the heading', async () => {
    answer(notificationsPage());

    markOnes()[0].focus();
    markOnes()[0].click();
    http.expectOne('/api/v1/me/notifications/read').flush(null);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(markAll()).toBeNull();
    expect(document.activeElement?.id).toBe('notifications-title');
  });

  it('given one on its way, when all are marked first, then its late answer lowers nothing again', () => {
    answer(notificationsPage({ items: [notification(), notification()], totalCount: 25, unreadCount: 2 }));

    markOnes()[0].click();
    markAll()!.click();
    const [one, all] = http.match('/api/v1/me/notifications/read');
    all.flush(null);
    TestBed.inject(NotificationsStore).set(3);
    one.flush(null);

    expect(TestBed.inject(NotificationsStore).unread()).toBe(3);
  });

  it('given marking one refused, when it answers, then the banner says so and its button works again', () => {
    answer(notificationsPage());

    markOnes()[0].click();
    fixture.detectChanges();
    const waiting = markOnes()[0].disabled;
    http.expectOne('/api/v1/me/notifications/read').flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(waiting).toBe(true);
    expect(page().querySelector('[role="alert"]')?.textContent).toContain('It could not be marked as read.');
    expect(markOnes()[0].disabled).toBe(false);
  });

  it('given marking refused, when it answers, then the banner says so and the button stays', () => {
    answer(notificationsPage());

    markAll()!.click();
    http.expectOne('/api/v1/me/notifications/read').flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(page().querySelector('[role="alert"]')?.textContent).toContain('could not be marked as read');
    expect(markAll()?.disabled).toBe(false);
  });

  it('given more than one page, when Older is pressed, then it reads the next page', () => {
    answer(notificationsPage({ totalCount: 25 }));

    (page().querySelector('[data-older]') as HTMLButtonElement).click();

    answer(notificationsPage({ page: 2, totalCount: 25 }), 2);
    expect(page().textContent).toContain('Page 2 of 2');
  });

  it('given the read fails, when it answers, then the banner says so', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(r => r.url === '/api/v1/me/notifications').flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(page().querySelector('[role="alert"]')?.textContent).toContain('Your notifications could not be loaded.');
  });
});
