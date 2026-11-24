import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TodayPageComponent } from './today-page.component';
import { DailyReport, Product } from '../../core/models/api.models';
import { problem, product, report, settings } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';

// The manager's today: today's report read with the dishes' categories, the windows' load and the sold-out dishes.
describe('TodayPageComponent', () => {
  let fixture: ComponentFixture<TodayPageComponent>;
  let http: HttpTestingController;
  const text = () => fixture.nativeElement.textContent as string;
  /** An element's text as read aloud: every piece of text separated by a space. */
  const words = (element: Element) => {
    const walker = element.ownerDocument.createTreeWalker(element, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) parts.push(walker.currentNode.textContent!.trim());
    return parts.filter(Boolean).join(' ');
  };
  const totals = () => Array.from(fixture.nativeElement.querySelectorAll('dl > div') as NodeListOf<HTMLElement>).map(words);
  const products: Product[] = [product({ id: SOUP, name: 'Tomato soup', category: 'Soup' }), product({ id: PASTA, name: 'Pasta', category: 'Main', price: 22 })];
  const today = report({
    date: '2026-11-02', portionsTotal: 30, portionsOrdered: 12, toCollect: 7, pickedUp: 4, noShow: 1,
    dishes: [
      { menuItemId: PASTA, name: 'Pasta', portionsTotal: 10, portionsLeft: 0, portionsOrdered: 10, toCollect: 6, pickedUp: 3, noShow: 1, turnedAway: 0 },
      { menuItemId: SOUP, name: 'Tomato soup', portionsTotal: 20, portionsLeft: 18, portionsOrdered: 2, toCollect: 1, pickedUp: 1, noShow: 0, turnedAway: 0 }
    ],
    slots: [{ start: '12:00:00', end: '12:15:00', capacity: 20, booked: 20 }, { start: '12:15:00', end: '12:30:00', capacity: 20, booked: 3 }]
  });
  const answer = async (dailyReport: DailyReport | ReturnType<typeof problem>, closed = false) => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02', todayOrdersClosed: closed }));
    const request = http.expectOne(r => r.url === '/api/v1/reports/daily');
    expect(request.request.params.get('date')).toBe('2026-11-02');
    if ('init' in dailyReport) request.flush(dailyReport.body, dailyReport.init);
    else request.flush(dailyReport);
    const dishes = http.match('/api/v1/menu-items');
    dishes.forEach(r => { if (!r.cancelled) r.flush({ items: products }); });
    await fixture.whenStable();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(TodayPageComponent);
  });

  afterEach(() => http.verify());

  it('given today open, when loaded, then it names the day and the time left to order from the API\'s clock', async () => {
    await answer(today);

    expect(text()).toContain('Mon 2 Nov');
    expect(text()).toContain('Students can order for another 30 min, until 10:00.');
  });

  it('given today closed, when loaded, then it says ordering closed at the cutoff', async () => {
    await answer(today, true);

    expect(text()).toContain('Ordering for today closed at 10:00.');
  });

  it('given today\'s report, when loaded, then the totals show', async () => {
    await answer(today);

    expect(totals()).toEqual(['Ordered 12 of 30', 'To collect 7', 'Picked up 4', 'No-show 1']);
  });

  it('given a sold-out dish, when loaded, then it is named as sold out and its pan says so', async () => {
    await answer(today);

    expect(text()).toContain('Sold out: Pasta.');
    const pans = Array.from(fixture.nativeElement.querySelectorAll('cc-pan') as NodeListOf<HTMLElement>);
    expect(pans.map(pan => pan.querySelector('h3')!.textContent)).toEqual(['Tomato soup', 'Pasta']);
    expect(pans[1].textContent).toContain('Sold out');
    expect(pans[0].textContent).toContain('18 left');
  });

  it('given no dish sold out, when loaded, then it says none has', async () => {
    await answer({ ...today, dishes: [today.dishes[1]] });

    expect(text()).toContain('No dish has sold out.');
    expect(text()).not.toContain('Turned away');
  });

  it('given students turned away sold out, when loaded, then the portions show with each dish that turned them away, by name', async () => {
    await answer({
      ...today,
      turnedAway: 12,
      dishes: [{ ...today.dishes[0], turnedAway: 11 }, { ...today.dishes[1], turnedAway: 1 }]
    });

    expect(text()).toContain('Turned away: 12 portions students asked for when too few were left. Pasta: 11, Tomato soup: 1.');
  });

  it('given one portion turned away, when loaded, then it says portion, not portions', async () => {
    await answer({ ...today, turnedAway: 1, dishes: [{ ...today.dishes[0], turnedAway: 1 }, today.dishes[1]] });

    expect(text()).toContain('Turned away: 1 portion students asked for when too few were left. Pasta: 1.');
  });

  it('given today\'s windows, when loaded, then each shows its orders of its places', async () => {
    await answer(today);

    const windows = Array.from(fixture.nativeElement.querySelectorAll('cc-window-load') as NodeListOf<HTMLElement>).map(words);
    expect(windows).toEqual(['12:00 to 12:15 Full, 20', '12:15 to 12:30 3 of 20']);
  });

  it('given a dish missing from the dish list, when loaded, then it still shows under Other with the report\'s name', async () => {
    await answer({ ...today, dishes: [{ ...today.dishes[0], menuItemId: '0195d000-0000-7000-8000-00000000beef', name: 'Old stew' }] });

    expect(fixture.nativeElement.querySelector('cc-pan h3').textContent).toBe('Old stew');
    expect(text()).toContain('Other');
  });

  it('given no menu today, when loaded, then it says so and links to Menus', async () => {
    await answer(problem('DailyMenu.NotFound', 404));

    expect(text()).toContain('No menu is published for today.');
    expect(fixture.nativeElement.querySelector('a[href="/manage/menus"]').textContent).toContain('Go to Menus');
  });

  it('given the report fails, when loaded, then the API\'s message shows', async () => {
    await answer(problem('Auth.Forbidden', 403));

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('Your account cannot do this.');
  });

  it('given the settings fail, when loaded, then it says so and asks nothing else', async () => {
    http.expectOne('/api/v1/canteen/settings').flush(problem('X', 500, '').body, problem('X', 500, '').init);
    await fixture.whenStable();

    expect(text()).toContain('The canteen settings could not be loaded. Try Refresh.');
  });

  it('given the page shown, when Refresh is pressed, then it asks the API again', async () => {
    await answer(today);

    (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.includes('Refresh'))!.click();
    await answer({ ...today, portionsOrdered: 13 });

    expect(totals()[0]).toBe('Ordered 13 of 30');
  });
});
