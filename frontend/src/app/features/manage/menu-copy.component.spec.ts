import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MenuCopyComponent } from './menu-copy.component';
import { DailyMenu } from '../../core/models/api.models';
import { CanteenDay } from '../../core/time/canteen-time';
import { entry, menu, problem, product, slot } from '../../../testing/api-fakes';
import { words } from '../../../testing/dom';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';
const GONE = '0195d000-0000-7000-8000-000000000009';
const OTHER_GONE = '0195d000-0000-7000-8000-000000000008';

// Copying a menu to another day (CP1) through POST /daily-menus: the first free day from the API's today as the
// default, the same dishes, portions, windows and places (no bookings), deactivated dishes left out and said so, a
// day already in the list said under the field, each refusal of the API shown in the row with the form still open.
describe('MenuCopyComponent', () => {
  let fixture: ComponentFixture<MenuCopyComponent>;
  let http: HttpTestingController;
  const open: CanteenDay = { today: '2026-11-02', todayClosed: false, cutoff: '10:00' };
  // Windows out of order and partly booked, a dish partly ordered, and a deactivated dish.
  const source: DailyMenu = {
    ...menu('2026-10-28',
      [entry(PASTA, { portionsTotal: 30, portionsLeft: 18 }), entry(GONE, { portionsTotal: 5, portionsLeft: 5 }), entry(SOUP, { portionsTotal: 20, portionsLeft: 20 })],
      [slot('12:15', { capacity: 10, booked: 6 }), slot('12:00', { capacity: 20, booked: 4 })]),
    id: 'source'
  };
  const products = [product({ id: SOUP, name: 'Tomato soup', category: 'Soup' }), product({ id: PASTA, name: 'Pasta', category: 'Main' })];
  const element = () => fixture.nativeElement as HTMLElement;
  const dateField = () => element().querySelector('input[name="copy-date"]') as HTMLInputElement;
  const buttonNamed = (text: string) => Array.from(element().querySelectorAll('button')).find(b => b.textContent!.trim() === text) as HTMLButtonElement;
  const show = async (menuToCopy: DailyMenu = source, day: CanteenDay | null = open, taken: string[] = []) => {
    fixture = TestBed.createComponent(MenuCopyComponent);
    fixture.componentRef.setInput('menu', menuToCopy);
    fixture.componentRef.setInput('label', 'Wed 28 Oct');
    fixture.componentRef.setInput('products', products);
    fixture.componentRef.setInput('day', day);
    fixture.componentRef.setInput('taken', taken);
    await fixture.whenStable();
  };
  const type = async (date: string) => {
    dateField().value = date;
    dateField().dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const publish = async () => {
    buttonNamed('Publish copy').click();
    await fixture.whenStable();
    return http.expectOne(r => r.url === '/api/v1/daily-menus' && r.method === 'POST');
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given today open and free, when opened, then the date starts on today and cannot go before it', async () => {
    await show();

    expect(dateField().value).toBe('2026-11-02');
    expect(dateField().min).toBe('2026-11-02');
    expect(words(element().querySelector('cc-field')!)).toContain('Mon 2 Nov');
  });

  it('given today closed and the next days taken, when opened, then the date starts on the first free day after today', async () => {
    await show(source, { ...open, todayClosed: true }, ['2026-11-03', '2026-11-04', '2026-11-06']);

    expect(dateField().value).toBe('2026-11-05');
  });

  it('given no canteen day yet, when opened, then no date is filled in and Publish copy is disabled', async () => {
    await show(source, null);

    expect(dateField().value).toBe('');
    expect(buttonNamed('Publish copy').disabled).toBe(true);
  });

  it('given a menu, when published, then it posts the date, the active dishes with their portions and the windows by start with their places', async () => {
    await show();
    await type('2026-11-09');

    const request = await publish();
    request.flush({ ...source, id: 'copy', date: '2026-11-09' });

    expect(request.request.body).toEqual({
      date: '2026-11-09',
      entries: [{ menuItemId: PASTA, portionsTotal: 30 }, { menuItemId: SOUP, portionsTotal: 20 }],
      slots: [{ start: '12:00:00', end: '12:15:00', capacity: 20 }, { start: '12:15:00', end: '12:30:00', capacity: 10 }]
    });
  });

  it('given the API publishes the copy, when it answers, then the copy is emitted', async () => {
    await show();
    const copied: DailyMenu[] = [];
    fixture.componentInstance.copied.subscribe(item => copied.push(item));
    const answer = { ...source, id: 'copy', date: '2026-11-02' };

    (await publish()).flush(answer);
    await fixture.whenStable();

    expect(copied).toEqual([answer]);
  });

  it('given a menu, when shown, then it says how many dishes and windows are copied and that orders are not', async () => {
    await show();

    expect(element().querySelector('[data-copy-summary]')!.textContent!.replace(/\s+/g, ' ').trim()).toBe('Dishes with their portions: 2. Pickup windows with their places: 2. Orders and bookings are not copied.');
  });

  it('given one dish and one window, when shown, then the summary counts one of each', async () => {
    await show({ ...source, entries: [entry(SOUP)], slots: [slot('12:00')] });

    expect(element().querySelector('[data-copy-summary]')!.textContent!.replace(/\s+/g, ' ').trim()).toBe('Dishes with their portions: 1. Pickup windows with their places: 1. Orders and bookings are not copied.');
    expect(element().querySelector('[data-copy-left-out]')).toBeNull();
  });

  it('given one deactivated dish, when shown, then it says the dish is left out and how to copy it too', async () => {
    await show();

    expect(words(element().querySelector('[data-copy-left-out]')!)).toBe('1 deactivated dish is left out. Reactivate it in Dishes to copy it too.');
  });

  it('given two deactivated dishes, when shown, then it says they are left out', async () => {
    await show({ ...source, entries: [...source.entries, entry(OTHER_GONE)] });

    expect(words(element().querySelector('[data-copy-left-out]')!)).toBe('2 deactivated dishes are left out. Reactivate them in Dishes to copy them too.');
  });

  it('given every dish deactivated, when shown, then there is nothing to copy and Publish copy is disabled', async () => {
    await show({ ...source, entries: [entry(GONE)] });

    expect(words(element().querySelector('[data-copy-left-out]')!)).toBe('Every dish on this menu is deactivated, so there is nothing to copy. Reactivate them in Dishes first.');
    expect(buttonNamed('Publish copy').disabled).toBe(true);
  });

  it('given a menu without windows, when shown, then Publish copy is disabled', async () => {
    await show({ ...source, slots: [] });

    expect(buttonNamed('Publish copy').disabled).toBe(true);
  });

  it('given a day that already has a menu, when typed, then the field says so and Publish copy is disabled', async () => {
    await show(source, open, ['2026-11-04']);

    await type('2026-11-04');

    expect(words(element().querySelector('cc-field')!)).toContain('This day already has a menu. Choose another.');
    expect(dateField().getAttribute('aria-invalid')).toBe('true');
    expect(buttonNamed('Publish copy').disabled).toBe(true);
  });

  it('given no date, when cleared, then Publish copy is disabled', async () => {
    await show();

    await type('');

    expect(buttonNamed('Publish copy').disabled).toBe(true);
  });

  it.each([
    ['DailyMenu.AlreadyPublished', 409, 'A menu is already published for this date.'],
    ['DailyMenu.DateInPast', 422, 'A menu can only be published for today or a later date.'],
    ['MenuItem.Inactive', 422, 'One of the selected dishes is inactive.']
  ])('given the API refuses with %s, when publishing, then its message shows in the row and the form stays open', async (code, status, message) => {
    await show();
    const copied: DailyMenu[] = [];
    fixture.componentInstance.copied.subscribe(item => copied.push(item));

    const refused = problem(code, status);
    (await publish()).flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(element().querySelector('[role="alert"]')!.textContent).toContain(message);
    expect(buttonNamed('Publish copy').disabled).toBe(false);
    expect(copied).toEqual([]);
  });

  it('given an unknown failure, when publishing, then the fallback message shows', async () => {
    await show();

    const failed = problem('X', 500, '');
    (await publish()).flush(failed.body, failed.init);
    await fixture.whenStable();

    expect(element().querySelector('[role="alert"]')!.textContent).toContain('The menu could not be copied. Try again.');
  });

  it('given a copy running, when shown, then Publish copy is disabled until the API answers', async () => {
    await show();

    const request = await publish();
    expect(buttonNamed('Publish copy').disabled).toBe(true);

    request.flush({ ...source, id: 'copy' });
  });

  it('given the form, when Cancel is clicked, then it emits cancelled and sends nothing', async () => {
    await show();
    let cancelled = 0;
    fixture.componentInstance.cancelled.subscribe(() => cancelled++);

    buttonNamed('Cancel').click();

    expect(cancelled).toBe(1);
  });
});
