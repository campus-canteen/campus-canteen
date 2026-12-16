import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { NotificationsStore } from './notifications.store';
import { notificationsPage, problem } from '../../../testing/api-fakes';

describe('NotificationsStore', () => {
  let http: HttpTestingController;
  let store: NotificationsStore;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    store = TestBed.inject(NotificationsStore);
  });

  afterEach(() => http.verify());

  it('given nothing read yet, when created, then the count is zero', () => {
    expect(store.unread()).toBe(0);
  });

  it('given a refresh, when the API answers, then the count is its unread count', () => {
    store.refresh();

    http.expectOne(r => r.url === '/api/v1/me/notifications').flush(notificationsPage({ unreadCount: 3 }));

    expect(store.unread()).toBe(3);
  });

  it('given two refreshes, when the first answers last, then the second one’s count stays', () => {
    store.refresh();
    store.refresh();
    const [first, second] = http.match(r => r.url === '/api/v1/me/notifications');

    second.flush(notificationsPage({ unreadCount: 1 }));
    first.flush(notificationsPage({ unreadCount: 5 }));

    expect(store.unread()).toBe(1);
  });

  it('given a refresh that fails, when it answers, then the last count stays', () => {
    store.set(2);
    store.refresh();

    const error = problem('Server.Unexpected', 500);
    http.expectOne(r => r.url === '/api/v1/me/notifications').flush(error.body, error.init);

    expect(store.unread()).toBe(2);
  });

  it('given a refresh on its way, when a page sets the count, then the older answer is ignored', () => {
    store.refresh();
    store.set(0);

    http.expectOne(r => r.url === '/api/v1/me/notifications').flush(notificationsPage({ unreadCount: 4 }));

    expect(store.unread()).toBe(0);
  });

  it('given a count, when reset on sign-out, then it is zero', () => {
    store.set(6);

    store.reset();

    expect(store.unread()).toBe(0);
  });
});
