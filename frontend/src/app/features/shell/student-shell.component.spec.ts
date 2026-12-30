import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { StudentShellComponent } from './student-shell.component';
import { CartStore } from '../../core/state/cart.store';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { dish, notificationsPage, problem, profile, settings } from '../../../testing/api-fakes';
import { loadCart } from '../../../testing/cart';

describe('StudentShellComponent', () => {
  let fixture: ComponentFixture<StudentShellComponent>;
  let http: HttpTestingController;
  const text = () => fixture.nativeElement.textContent as string;
  const links = (label: string) =>
    (Array.from(fixture.nativeElement.querySelectorAll('a')) as HTMLAnchorElement[]).filter(a => a.textContent!.includes(label));

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(StudentShellComponent);
    fixture.detectChanges();
  });

  // Every shell reads the student's hidden allergens once (D68); the test below checks what it does with them.
  afterEach(() => {
    http.match('/api/v1/me/profile').forEach(request => request.flush(profile()));
    http.match(r => r.url === '/api/v1/me/notifications').filter(request => !request.cancelled).forEach(request => request.flush(notificationsPage()));
    http.verify();
  });

  /** The bell's first read (D70) comes from a timer: one macrotask later it is on its way. */
  async function answerBell(unreadCount: number): Promise<void> {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    await new Promise(resolve => setTimeout(resolve));
    http.expectOne(r => r.url === '/api/v1/me/notifications').flush(notificationsPage({ unreadCount }));
    fixture.detectChanges();
  }

  it('given unread notifications, when the shell opens, then the bell shows the count and says it in its name', async () => {
    await answerBell(2);

    const bell = fixture.nativeElement.querySelector('[data-bell]') as HTMLAnchorElement;
    expect(bell.getAttribute('href')).toBe('/notifications');
    expect(bell.querySelector('[data-unread]')?.textContent?.trim()).toBe('2');
    expect(bell.querySelector('[data-unread]')?.getAttribute('aria-hidden')).toBe('true');
    expect(bell.querySelector('.sr-only')?.textContent?.trim()).toBe('Notifications, 2 unread');
  });

  it('given more unread than two digits hold, when the shell opens, then the badge says 99+ and the name the exact count', async () => {
    await answerBell(120);

    const bell = fixture.nativeElement.querySelector('[data-bell]') as HTMLAnchorElement;
    expect(bell.querySelector('[data-unread]')?.textContent?.trim()).toBe('99+');
    expect(bell.querySelector('.sr-only')?.textContent?.trim()).toBe('Notifications, 120 unread');
  });

  it('given the shell open, when the student moves to another page, then the bell reads the count again', async () => {
    await answerBell(0);

    await TestBed.inject(Router).navigateByUrl('/');
    http.expectOne(r => r.url === '/api/v1/me/notifications').flush(notificationsPage({ unreadCount: 3 }));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-unread]')?.textContent?.trim()).toBe('3');
  });

  it('given nothing unread, when the shell opens, then the bell has no count and is named Notifications', async () => {
    await answerBell(0);

    const bell = fixture.nativeElement.querySelector('[data-bell]') as HTMLAnchorElement;
    expect(bell.querySelector('[data-unread]')).toBeNull();
    expect(bell.querySelector('.sr-only')?.textContent?.trim()).toBe('Notifications');
  });

  it('given the student has allergens saved on the account, when the shell opens, then the menu\'s filter takes them', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne('/api/v1/me/profile').flush(profile({ hiddenAllergens: ['Milk', 'Gluten'] }));

    expect(TestBed.inject(AllergenFilterStore).avoided()).toEqual(['Gluten', 'Milk']);
  });

  it('given today open, when the settings load, then the bar names the day, the API\'s cutoff and the time left as a timer', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02', orderCutoffLocal: '11:30:00', nowLocal: '10:25:00' }));
    fixture.detectChanges();

    expect(text()).toContain('Today, Mon 2 Nov');
    const timer: HTMLElement = fixture.nativeElement.querySelector('[role="timer"]');
    expect(timer.textContent!.replace(/\s+/g, ' ').trim()).toBe('Order today by 11:30, 1 h 5 min left');
  });

  it('given today closed, when the settings load, then the bar says today closed', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ todayOrdersClosed: true }));
    fixture.detectChanges();

    expect(text()).toContain('Today closed at 10:00');
  });

  it('given the settings fail, when loaded, then the bar shows no day', () => {
    const error = problem('Server.Unexpected', 500);
    http.expectOne('/api/v1/canteen/settings').flush(error.body, error.init);
    fixture.detectChanges();

    expect(text()).not.toContain('Today');
  });

  it('given a phone and a desktop, when shown, then the bottom bar has four places and the top bar adds My orders, Wallet and Spending', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    const navs = fixture.nativeElement.querySelectorAll('nav[aria-label="Student"]') as NodeListOf<HTMLElement>;

    expect(navs.length).toBe(2);
    expect(Array.from(navs[0].querySelectorAll('a')).map(a => a.textContent!.trim())).toEqual(['Menu', 'Week', 'Ticket', 'My orders', 'Wallet', 'Spending', 'Me']);
    expect(Array.from(navs[1].querySelectorAll('a')).map(a => a.textContent!.trim())).toEqual(['Menu', 'Week', 'Ticket', 'Me']);
  });

  it('given the shell, when shown, then Skip to content is its first link', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());

    expect(fixture.nativeElement.querySelector('a').textContent).toBe('Skip to content');
  });

  it('given a dish added, when shown, then a polite region that was already in the page says what the cart did', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    const said = fixture.nativeElement.querySelector('[data-cart-said]') as HTMLElement;
    const before = { live: said.getAttribute('aria-live'), atomic: said.getAttribute('aria-atomic'), text: said.textContent };

    TestBed.inject(CartStore).add(dish({ name: 'Tomato soup' }));
    fixture.detectChanges();

    expect(before).toEqual({ live: 'polite', atomic: 'true', text: '' });
    expect(said.textContent).toBe('Tomato soup: 1 on your ticket.');
    expect(said.classList).toContain('sr-only');
  });

  it('given dishes in the cart, when shown, then Ticket carries the count', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    loadCart(TestBed.inject(CartStore), http, '2026-11-03', [[dish(), 1], [dish(), 1]]);

    fixture.detectChanges();

    expect(links('Ticket').length).toBe(2);
    for (const link of links('Ticket')) {
      expect(link.querySelector('[aria-hidden="true"]:not(cc-icon)')!.textContent).toBe('2');
      expect(link.querySelector('.sr-only')!.textContent).toBe(', 2 dishes');
    }
  });
});
