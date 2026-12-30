import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AccountsApiService } from './accounts-api.service';
import { AuthApiService } from './auth-api.service';
import { CanteenApiService } from './canteen-api.service';
import { CartsApiService } from './carts-api.service';
import { DailyMenusApiService } from './daily-menus-api.service';
import { ForecastApiService } from './forecast-api.service';
import { MenuItemsApiService } from './menu-items-api.service';
import { OrdersApiService } from './orders-api.service';
import { ReportsApiService } from './reports-api.service';
import { SpendingApiService } from './spending-api.service';
import { WalletsApiService } from './wallets-api.service';
import { NotificationsApiService } from './notifications-api.service';
import { WaitlistApiService } from './waitlist-api.service';
import { FavouritesApiService } from './favourites-api.service';
import { SessionsApiService } from './sessions-api.service';
import { AuditApiService } from './audit-api.service';
import { firstValueFrom } from 'rxjs';
import { problemCode } from './api-error';

// One spec for the thin HTTP services: each method sends the route and parameters of README §7.
describe('API services', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given AuthApiService, when signing in, then it POSTs the email and password to /api/v1/auth/sign-in', () => {
    TestBed.inject(AuthApiService).signIn({ email: 'ana.pop@student.example', password: 'correct horse' }).subscribe();

    const request = http.expectOne('/api/v1/auth/sign-in').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'ana.pop@student.example', password: 'correct horse' });
  });

  it('given AuthApiService, when signing out, then it POSTs to /api/v1/auth/sign-out', () => {
    TestBed.inject(AuthApiService).signOut().subscribe();

    expect(http.expectOne('/api/v1/auth/sign-out').request.method).toBe('POST');
  });

  it('given AuthApiService, when asking who is signed in, then it GETs /api/v1/auth/me', () => {
    TestBed.inject(AuthApiService).getMe().subscribe();

    expect(http.expectOne('/api/v1/auth/me').request.method).toBe('GET');
  });

  it('given AccountsApiService, when asking for a sign-up code, then it POSTs the details to /api/v1/accounts/register/code', () => {
    TestBed.inject(AccountsApiService).sendRegistrationCode({ email: 'ana.pop@info.uaic.ro', name: 'Ana Pop', password: 'correct horse' }).subscribe();

    const request = http.expectOne('/api/v1/accounts/register/code').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'ana.pop@info.uaic.ro', name: 'Ana Pop', password: 'correct horse' });
  });

  it('given AccountsApiService, when verifying a sign-up, then it POSTs the email and code to /api/v1/accounts/register/verify', () => {
    TestBed.inject(AccountsApiService).verifyRegistration({ email: 'ana.pop@info.uaic.ro', code: '123456' }).subscribe();

    const request = http.expectOne('/api/v1/accounts/register/verify').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'ana.pop@info.uaic.ro', code: '123456' });
  });

  it('given AccountsApiService, when asking for a reset code, then it POSTs the email and language to /api/v1/accounts/password/reset/code', () => {
    TestBed.inject(AccountsApiService).sendPasswordResetCode({ email: 'ana.pop@info.uaic.ro', language: 'ro' }).subscribe();

    const request = http.expectOne('/api/v1/accounts/password/reset/code').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'ana.pop@info.uaic.ro', language: 'ro' });
  });

  it('given AccountsApiService, when resetting a password, then it POSTs the email, code and new password to /api/v1/accounts/password/reset', () => {
    TestBed.inject(AccountsApiService).resetPassword({ email: 'ana.pop@info.uaic.ro', code: '123456', newPassword: 'new horse staple' }).subscribe();

    const request = http.expectOne('/api/v1/accounts/password/reset').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'ana.pop@info.uaic.ro', code: '123456', newPassword: 'new horse staple' });
  });

  it('given AccountsApiService, when changing the own password, then it PUTs both passwords to /api/v1/me/password', () => {
    TestBed.inject(AccountsApiService).changePassword({ currentPassword: 'correct horse', newPassword: 'new horse staple' }).subscribe();

    const request = http.expectOne('/api/v1/me/password').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual({ currentPassword: 'correct horse', newPassword: 'new horse staple' });
  });

  it('given AccountsApiService, when resetting a staff password, then it PUTs the password to /api/v1/accounts/staff/{id}/password', () => {
    TestBed.inject(AccountsApiService).resetStaffPassword('0195f000-0000-7000-8000-000000000001', { password: 'second-password' }).subscribe();

    const request = http.expectOne('/api/v1/accounts/staff/0195f000-0000-7000-8000-000000000001/password').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual({ password: 'second-password' });
  });

  it('given AccountsApiService, when getting the staff, then it GETs /api/v1/accounts/staff', () => {
    TestBed.inject(AccountsApiService).getStaff().subscribe();

    expect(http.expectOne('/api/v1/accounts/staff').request.method).toBe('GET');
  });

  it('given AccountsApiService, when creating a staff account, then it POSTs it to /api/v1/accounts/staff', () => {
    TestBed.inject(AccountsApiService).createStaff({ email: 'cook@canteen.example', name: 'Ion Cook', password: 'first-password', role: 'CounterStaff' }).subscribe();

    const request = http.expectOne('/api/v1/accounts/staff').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'cook@canteen.example', name: 'Ion Cook', password: 'first-password', role: 'CounterStaff' });
  });

  it('given AccountsApiService, when updating a staff account, then it PUTs only the changed fields to /api/v1/accounts/staff/{id}', () => {
    TestBed.inject(AccountsApiService).updateStaff('0195f000-0000-7000-8000-000000000001', { isActive: false }).subscribe();

    const request = http.expectOne('/api/v1/accounts/staff/0195f000-0000-7000-8000-000000000001').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual({ isActive: false });
  });

  it('given CanteenApiService, when getting the settings, then it GETs /api/v1/canteen/settings', () => {
    TestBed.inject(CanteenApiService).getSettings().subscribe();

    expect(http.expectOne('/api/v1/canteen/settings').request.method).toBe('GET');
  });

  it('given DailyMenusApiService, when getting a range, then it sends from and to', () => {
    TestBed.inject(DailyMenusApiService).getRange('2026-11-02', '2026-11-16').subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/daily-menus').request;
    expect(request.params.get('from')).toBe('2026-11-02');
    expect(request.params.get('to')).toBe('2026-11-16');
  });

  it('given DailyMenusApiService, when updating a menu, then it sends PUT with the full lists', () => {
    const body = { entries: [{ menuItemId: 'dish-1', portionsTotal: 5 }], slots: [{ start: '12:00:00', end: '12:15:00', capacity: 4 }] };
    TestBed.inject(DailyMenusApiService).update('menu-1', body).subscribe();

    const request = http.expectOne('/api/v1/daily-menus/menu-1').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual(body);
  });

  it('given DailyMenusApiService, when deleting a menu, then it sends DELETE to the menu\'s route', () => {
    TestBed.inject(DailyMenusApiService).delete('menu-1').subscribe();

    expect(http.expectOne('/api/v1/daily-menus/menu-1').request.method).toBe('DELETE');
  });

  it('given MenuItemsApiService, when listing dishes, then it asks for active ones only', () => {
    TestBed.inject(MenuItemsApiService).getProducts().subscribe();

    expect(http.expectOne(r => r.url === '/api/v1/menu-items').request.params.get('isActive')).toBe('true');
  });

  it('given MenuItemsApiService, when listing every dish, then it sends no active filter', () => {
    TestBed.inject(MenuItemsApiService).getAll().subscribe();

    expect(http.expectOne('/api/v1/menu-items').request.params.keys()).toEqual([]);
  });

  it('given MenuItemsApiService, when updating, then it PUTs the values to the dish', () => {
    TestBed.inject(MenuItemsApiService).update('0195d000-0000-7000-8000-000000000001', { name: 'Pasta', category: 'Main', price: 22, isActive: false }).subscribe();

    const request = http.expectOne('/api/v1/menu-items/0195d000-0000-7000-8000-000000000001');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ name: 'Pasta', category: 'Main', price: 22, isActive: false });
  });

  it('given MenuItemsApiService, when deleting, then it DELETEs the dish', () => {
    TestBed.inject(MenuItemsApiService).delete('0195d000-0000-7000-8000-000000000001').subscribe();

    expect(http.expectOne('/api/v1/menu-items/0195d000-0000-7000-8000-000000000001').request.method).toBe('DELETE');
  });

  it('given OrdersApiService, when cancelling, then it POSTs to the order\'s cancel route', () => {
    TestBed.inject(OrdersApiService).cancelOrder('0195b000-0000-7000-8000-000000000001').subscribe();

    expect(http.expectOne('/api/v1/orders/0195b000-0000-7000-8000-000000000001/cancel').request.method).toBe('POST');
  });

  it('given OrdersApiService, when rating dishes, then it PUTs the ratings to the order\'s ratings route (route 42)', () => {
    const ratings = [{ menuItemId: '0195d000-0000-7000-8000-000000000001', liked: true }];

    TestBed.inject(OrdersApiService).rateDishes('0195b000-0000-7000-8000-000000000001', ratings).subscribe();

    const request = http.expectOne('/api/v1/orders/0195b000-0000-7000-8000-000000000001/ratings').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual({ ratings });
  });

  it('given OrdersApiService, when changing an order, then it PUTs the window and the full lines to the order\'s route', () => {
    const change = { pickupStart: '12:15:00', lines: [{ menuItemId: '0195d000-0000-7000-8000-000000000001', quantity: 2 }] };

    TestBed.inject(OrdersApiService).updateOrder('0195b000-0000-7000-8000-000000000001', change).subscribe();

    const request = http.expectOne('/api/v1/orders/0195b000-0000-7000-8000-000000000001').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual(change);
  });

  it('given CartsApiService, when reading the cart of a day, then it GETs /api/v1/cart with the date', () => {
    TestBed.inject(CartsApiService).getCart('2026-11-03').subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/cart').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('date')).toBe('2026-11-03');
  });

  it('given CartsApiService, when saving a cart, then it PUTs the whole cart to /api/v1/cart', () => {
    const cart = { date: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: 'soup', quantity: 2 }] };

    TestBed.inject(CartsApiService).saveCart(cart).subscribe();

    const request = http.expectOne('/api/v1/cart').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual(cart);
  });

  it('given OrdersApiService, when reading the orders of a day, then it GETs /api/v1/orders with the date', () => {
    TestBed.inject(OrdersApiService).getDay('2026-11-02').subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/orders').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('date')).toBe('2026-11-02');
  });

  it('given OrdersApiService, when marking an order picked up, then it POSTs to the pickup route of the order', () => {
    TestBed.inject(OrdersApiService).markPickedUp('0195b000-0000-7000-8000-000000000001').subscribe();

    expect(http.expectOne('/api/v1/orders/0195b000-0000-7000-8000-000000000001/pickup').request.method).toBe('POST');
  });

  it('given OrdersApiService, when marking a no-show, then it POSTs to the no-show route of the order', () => {
    TestBed.inject(OrdersApiService).markNoShow('0195b000-0000-7000-8000-000000000001').subscribe();

    expect(http.expectOne('/api/v1/orders/0195b000-0000-7000-8000-000000000001/no-show').request.method).toBe('POST');
  });

  it('given OrdersApiService, when undoing a mark, then it POSTs to the undo-mark route of the order', () => {
    TestBed.inject(OrdersApiService).undoMark('0195b000-0000-7000-8000-000000000001').subscribe();

    expect(http.expectOne('/api/v1/orders/0195b000-0000-7000-8000-000000000001/undo-mark').request.method).toBe('POST');
  });

  it('given ForecastApiService, when getting the forecast, then it GETs /api/v1/menu/forecast for the brief\'s 5 days', () => {
    TestBed.inject(ForecastApiService).getForecast().subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('days')).toBe('5');
  });

  it('given ForecastApiService, when getting the accuracy, then it GETs route 31 for the API\'s 10 days', () => {
    TestBed.inject(ForecastApiService).getAccuracy().subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast/accuracy').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('days')).toBe('10');
  });

  it('given ForecastApiService, when getting the backtest, then it GETs route 69 for the API\'s 6 weeks', () => {
    TestBed.inject(ForecastApiService).getBacktest().subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast/backtest').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('weeks')).toBe('6');
  });

  it('given ForecastApiService, when getting the log, then it GETs /api/v1/forecast/logs for the dates and names the file as the API does', async () => {
    const answer = firstValueFrom(TestBed.inject(ForecastApiService).getLog('2026-11-02', '2026-12-01'));

    const request = http.expectOne(r => r.url === '/api/v1/forecast/logs');
    request.flush(new Blob(['﻿Id\r\n'], { type: 'text/csv' }), { headers: { 'Content-Disposition': 'attachment; filename=plain.csv; filename*=UTF-8\'\'campuscanteen-forecast-log.csv' } });
    const file = await answer;

    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('from')).toBe('2026-11-02');
    expect(request.request.params.get('to')).toBe('2026-12-01');
    expect(request.request.responseType).toBe('blob');
    expect(file.fileName).toBe('campuscanteen-forecast-log.csv');
    expect(file.blob.size).toBe(7);
  });

  it('given the log without a Content-Disposition or a body, when it arrives, then the file is named from the dates and empty', async () => {
    const answer = firstValueFrom(TestBed.inject(ForecastApiService).getLog('2026-11-02', '2026-12-01'));

    http.expectOne(r => r.url === '/api/v1/forecast/logs').flush(null);
    const file = await answer;

    expect(file.fileName).toBe('campuscanteen-forecast-log-2026-11-02-2026-12-01.csv');
    expect(file.blob.size).toBe(0);
  });

  it('given the log refused, when it fails, then the error carries the problem\'s code', async () => {
    const answer = firstValueFrom(TestBed.inject(ForecastApiService).getLog('2026-12-02', '2026-12-01')).catch((error: unknown) => error);

    http.expectOne(r => r.url === '/api/v1/forecast/logs')
      .flush(new Blob([JSON.stringify({ code: 'Forecast.InvalidLogRange' })]), { status: 400, statusText: 'Bad Request' });

    expect(problemCode(await answer)).toBe('Forecast.InvalidLogRange');
  });

  it('given ReportsApiService, when getting a day, then it sends the date', () => {
    TestBed.inject(ReportsApiService).getDaily('2026-11-02').subscribe();

    expect(http.expectOne(r => r.url === '/api/v1/reports/daily').request.params.get('date')).toBe('2026-11-02');
  });

  it('given ReportsApiService, when getting a period, then it sends both dates', () => {
    TestBed.inject(ReportsApiService).getPeriod('2026-10-27', '2026-11-02').subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/reports/period');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('from')).toBe('2026-10-27');
    expect(request.request.params.get('to')).toBe('2026-11-02');
  });

  it('given SpendingApiService, when getting my spending, then it GETs /api/v1/me/spending with both dates and nothing else', () => {
    TestBed.inject(SpendingApiService).getMySpending('2026-06-01', '2026-11-02').subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/me/spending').request;
    expect(request.method).toBe('GET');
    expect(request.params.keys()).toEqual(['from', 'to']);
    expect(request.params.get('from')).toBe('2026-06-01');
    expect(request.params.get('to')).toBe('2026-11-02');
    expect(request.body).toBeNull();
  });

  it('given WalletsApiService, when getting my wallet, then it asks for the page', () => {
    TestBed.inject(WalletsApiService).getMyWallet(2).subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/me/wallet').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('page')).toBe('2');
  });

  it('given WalletsApiService, when starting a card top-up, then it POSTs the amount only', () => {
    TestBed.inject(WalletsApiService).startCardTopUp({ amount: 50 }).subscribe();

    const request = http.expectOne('/api/v1/me/wallet/card-top-ups').request;
    expect([request.method, request.body]).toEqual(['POST', { amount: 50 }]);
  });

  it('given WalletsApiService, when paying the fake checkout, then it POSTs to its id with no body', () => {
    TestBed.inject(WalletsApiService).payDevCheckout('cs_fake_1').subscribe();

    const request = http.expectOne('/api/v1/dev/checkout/cs_fake_1').request;
    expect([request.method, request.body]).toEqual(['POST', null]);
  });

  it('given WalletsApiService, when topping up, then it POSTs the email and amount', () => {
    TestBed.inject(WalletsApiService).topUp({ email: 'ana.pop@info.uaic.ro', amount: 20 }).subscribe();

    const request = http.expectOne('/api/v1/wallets/top-ups').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'ana.pop@info.uaic.ro', amount: 20 });
  });

  it('given WalletsApiService, when paying out, then it POSTs the email', () => {
    TestBed.inject(WalletsApiService).payOut({ email: 'ana.pop@info.uaic.ro' }).subscribe();

    const request = http.expectOne('/api/v1/wallets/payouts').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ email: 'ana.pop@info.uaic.ro' });
  });
  describe('the profile and the students (D68)', () => {
    const accounts = () => TestBed.inject(AccountsApiService);

    it('given AccountsApiService, when reading the profile, then it GETs /api/v1/me/profile', () => {
      accounts().getProfile().subscribe();

      expect(http.expectOne('/api/v1/me/profile').request.method).toBe('GET');
    });

    it('given AccountsApiService, when saving only the language, then it PUTs only that field', () => {
      accounts().updateProfile({ language: 'ro' }).subscribe();

      const request = http.expectOne('/api/v1/me/profile').request;
      expect(request.method).toBe('PUT');
      expect(request.body).toEqual({ language: 'ro' });
    });

    it('given AccountsApiService, when downloading the data, then it saves the file under the API\'s name', async () => {
      let file: { fileName: string; blob: Blob } | undefined;
      accounts().getMyData().subscribe(answer => (file = answer));

      const request = http.expectOne('/api/v1/me/data');
      expect(request.request.responseType).toBe('blob');
      request.flush(new Blob(['{}'], { type: 'application/json' }), { headers: { 'Content-Disposition': 'attachment; filename=campuscanteen-my-data-2026-11-02.json' } });

      expect(file!.fileName).toBe('campuscanteen-my-data-2026-11-02.json');
      expect(await file!.blob.text()).toBe('{}');
    });

    it('given AccountsApiService, when deleting the own account, then it DELETEs /api/v1/me with the password in the body', () => {
      accounts().deleteMyAccount({ password: 'correct horse' }).subscribe();

      const request = http.expectOne('/api/v1/me').request;
      expect(request.method).toBe('DELETE');
      expect(request.body).toEqual({ password: 'correct horse' });
    });

    it('given AccountsApiService, when listing students with a search, then it sends the page and the search', () => {
      accounts().getStudents('pop', 2).subscribe();

      const request = http.expectOne(r => r.url === '/api/v1/accounts/students').request;
      expect(request.params.get('page')).toBe('2');
      expect(request.params.get('search')).toBe('pop');
    });

    it('given AccountsApiService, when listing students with no search, then it sends no search', () => {
      accounts().getStudents('', 1).subscribe();

      expect(http.expectOne(r => r.url === '/api/v1/accounts/students').request.params.has('search')).toBe(false);
    });

    it('given AccountsApiService, when deactivating a student, then it PUTs isActive to /api/v1/accounts/students/{id}', () => {
      accounts().updateStudent('0195f200-0000-7000-8000-000000000001', false).subscribe();

      const request = http.expectOne('/api/v1/accounts/students/0195f200-0000-7000-8000-000000000001').request;
      expect(request.method).toBe('PUT');
      expect(request.body).toEqual({ isActive: false });
    });
  });

  it('given NotificationsApiService, when reading a page, then it GETs /api/v1/me/notifications with the page', () => {
    TestBed.inject(NotificationsApiService).getMine(2).subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/me/notifications').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('page')).toBe('2');
  });

  it('given NotificationsApiService, when marking all read, then it POSTs all: true to /api/v1/me/notifications/read', () => {
    TestBed.inject(NotificationsApiService).markRead({ all: true }).subscribe();

    const request = http.expectOne('/api/v1/me/notifications/read').request;
    expect(request.method).toBe('POST');
    expect(request.body).toEqual({ all: true });
  });

  it('given FavouritesApiService, when reading, then it GETs /api/v1/me/favourites', () => {
    TestBed.inject(FavouritesApiService).getMine().subscribe();

    expect(http.expectOne('/api/v1/me/favourites').request.method).toBe('GET');
  });

  it('given FavouritesApiService, when starring, then it PUTs to /api/v1/me/favourites/{dish} with no body', () => {
    TestBed.inject(FavouritesApiService).star('dish-1').subscribe();

    const request = http.expectOne('/api/v1/me/favourites/dish-1').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toBeNull();
  });

  it('given FavouritesApiService, when unstarring, then it DELETEs /api/v1/me/favourites/{dish}', () => {
    TestBed.inject(FavouritesApiService).unstar('dish-1').subscribe();

    expect(http.expectOne('/api/v1/me/favourites/dish-1').request.method).toBe('DELETE');
  });

  it('given SessionsApiService, when reading, then it GETs /api/v1/me/sessions', () => {
    TestBed.inject(SessionsApiService).getMine().subscribe();

    expect(http.expectOne('/api/v1/me/sessions').request.method).toBe('GET');
  });

  it('given SessionsApiService, when ending one, then it DELETEs /api/v1/me/sessions/{id}', () => {
    TestBed.inject(SessionsApiService).end('session-1').subscribe();

    expect(http.expectOne('/api/v1/me/sessions/session-1').request.method).toBe('DELETE');
  });

  it('given SessionsApiService, when signing out everywhere, then it DELETEs /api/v1/me/sessions', () => {
    TestBed.inject(SessionsApiService).signOutEverywhere().subscribe();

    expect(http.expectOne('/api/v1/me/sessions').request.method).toBe('DELETE');
  });

  it('given AuditApiService, when reading a page, then it GETs /api/v1/audit with the period and the page', () => {
    TestBed.inject(AuditApiService).getLog('2026-11-01', '2026-11-30', 2).subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/audit').request;
    expect(request.method).toBe('GET');
    expect(request.params.get('from')).toBe('2026-11-01');
    expect(request.params.get('to')).toBe('2026-11-30');
    expect(request.params.get('page')).toBe('2');
  });

  it('given AuditApiService, when exporting, then it GETs /api/v1/audit/export for the period and names the file as the API does', async () => {
    const answer = firstValueFrom(TestBed.inject(AuditApiService).export('2026-11-01', '2026-11-30'));

    const request = http.expectOne(r => r.url === '/api/v1/audit/export');
    request.flush(new Blob(['\ufeffId\r\n'], { type: 'text/csv' }), { headers: { 'Content-Disposition': 'attachment; filename=campuscanteen-audit-log-2026-11-01-2026-11-30.csv' } });
    const file = await answer;

    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('from')).toBe('2026-11-01');
    expect(request.request.params.get('to')).toBe('2026-11-30');
    expect(request.request.responseType).toBe('blob');
    expect(file.fileName).toBe('campuscanteen-audit-log-2026-11-01-2026-11-30.csv');
  });

  it('given the audit export without a Content-Disposition or a body, when it arrives, then the file is named from the dates and empty', async () => {
    const answer = firstValueFrom(TestBed.inject(AuditApiService).export('2026-11-01', '2026-11-30'));

    http.expectOne(r => r.url === '/api/v1/audit/export').flush(null);
    const file = await answer;

    expect(file.fileName).toBe('campuscanteen-audit-log-2026-11-01-2026-11-30.csv');
    expect(file.blob.size).toBe(0);
  });

  it('given the audit export refused, when it fails, then the error carries the problem\'s code', async () => {
    const answer = firstValueFrom(TestBed.inject(AuditApiService).export('2026-12-02', '2026-12-01')).catch((error: unknown) => error);

    http.expectOne(r => r.url === '/api/v1/audit/export')
      .flush(new Blob([JSON.stringify({ code: 'Audit.InvalidPeriod' })]), { status: 400, statusText: 'Bad Request' });

    expect(problemCode(await answer)).toBe('Audit.InvalidPeriod');
  });

  it('given WaitlistApiService, when reading a day, then it GETs /api/v1/me/waitlist with the date', () => {
    TestBed.inject(WaitlistApiService).getMine('2026-11-03').subscribe();

    expect(http.expectOne(r => r.url === '/api/v1/me/waitlist').request.params.get('date')).toBe('2026-11-03');
  });

  it('given WaitlistApiService, when joining, then it PUTs the day and the dish to /api/v1/me/waitlist', () => {
    TestBed.inject(WaitlistApiService).join('2026-11-03', 'dish-1').subscribe();

    const request = http.expectOne('/api/v1/me/waitlist').request;
    expect(request.method).toBe('PUT');
    expect(request.body).toEqual({ menuDate: '2026-11-03', menuItemId: 'dish-1' });
  });

  it('given WaitlistApiService, when leaving, then it DELETEs /api/v1/me/waitlist with the date and the dish', () => {
    TestBed.inject(WaitlistApiService).leave('2026-11-03', 'dish-1').subscribe();

    const request = http.expectOne(r => r.url === '/api/v1/me/waitlist').request;
    expect(request.method).toBe('DELETE');
    expect([request.params.get('date'), request.params.get('menuItemId')]).toEqual(['2026-11-03', 'dish-1']);
  });
});
