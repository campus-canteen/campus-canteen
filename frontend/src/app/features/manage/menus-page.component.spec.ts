import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { MenusPageComponent } from './menus-page.component';
import { Product } from '../../core/models/api.models';
import { forecast, problem, product, settings } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';

// Publishing a menu: the API's today and pickup settings, the active dishes by category, the forecast hint (R10).
describe('MenusPageComponent', () => {
  let fixture: ComponentFixture<MenusPageComponent>;
  let http: HttpTestingController;
  const soup = product({ id: SOUP, name: 'Tomato soup', category: 'Soup' });
  const pasta = product({ id: PASTA, name: 'Pasta', category: 'Main', price: 22 });
  const text = () => (fixture.nativeElement.textContent as string).replace(/\s+/g, ' ');
  const hintDishes = () => Array.from(fixture.nativeElement.querySelectorAll('[data-forecast-hint] li') as NodeListOf<HTMLElement>)
    .map(item => Array.from(item.children).map(cell => cell.textContent!.replace(/\s+/g, ' ').trim()).join(' '));
  const page = () => fixture.componentInstance;
  const publishButton = () => (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.includes('Publish daily menu'))!;
  const dishButton = (name: string) => (Array.from(fixture.nativeElement.querySelectorAll('button[aria-pressed]')) as HTMLButtonElement[]).find(b => b.textContent!.includes(name))!;
  const open = async (dishes: Product[] = [soup, pasta], forecastFails = false, forecastBody = forecast()) => {
    fixture = TestBed.createComponent(MenusPageComponent);
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
    const products = http.expectOne(r => r.url === '/api/v1/menu-items');
    expect(products.request.params.get('isActive')).toBe('true');
    products.flush({ items: dishes });
    const forecastRequest = http.expectOne(r => r.url === '/api/v1/menu/forecast');
    if (forecastFails) forecastRequest.flush(problem('Forecast.NotEnoughHistory', 422).body, problem('Forecast.NotEnoughHistory', 422).init);
    else forecastRequest.flush(forecastBody);
    await fixture.whenStable();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given the API\'s today, when opened, then the menu date starts there and cannot go before it', async () => {
    await open();

    expect(page().menuDate()).toBe('2026-11-02');
    expect(fixture.nativeElement.querySelector('input[type="date"]').getAttribute('min')).toBe('2026-11-02');
    expect(text()).toContain('Students can order until 10:00 on the day.');
  });

  it('given active dishes, when opened, then they are grouped by category in serving-line order', async () => {
    await open();

    const headings = Array.from(fixture.nativeElement.querySelectorAll('section h3') as NodeListOf<HTMLElement>).map(h => h.textContent!.trim());
    expect(headings).toEqual(['Soup', 'Main']);
  });

  it('given a search, when typed, then only matching dishes stay, and none matching says so', async () => {
    await open();

    page().search.set('past');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('button[aria-pressed]').length).toBe(1);

    page().search.set('zzz');
    fixture.detectChanges();
    expect(text()).toContain('No dish matches “zzz”.');
  });

  it('given no active dishes, when opened, then it links to Dishes and publishing stays disabled', async () => {
    await open([]);

    expect(fixture.nativeElement.querySelector('a[href="/manage/dishes"]').textContent).toContain('Add dishes in Dishes');
    expect(publishButton().disabled).toBe(true);
  });

  it('given the API\'s pickup settings, when opened, then it shows 12 windows from 12:00 to 15:00 and a capacity of 20', async () => {
    await open();

    expect(text()).toContain('Students pick one of 12 pickup windows from 12:00 to 15:00.');
    expect(page().capacity()).toBe(20);
  });

  it('given a dish clicked, when clicked again, then it is chosen and then not', async () => {
    await open();

    dishButton('Pasta').click();
    fixture.detectChanges();
    expect(dishButton('Pasta').getAttribute('aria-pressed')).toBe('true');
    expect(text()).toContain('(1 chosen)');

    dishButton('Pasta').click();
    fixture.detectChanges();
    expect(dishButton('Pasta').getAttribute('aria-pressed')).toBe('false');
  });

  it('given a forecast and the dish weights, when two dishes are chosen, then the hint shares the total out by weight (D45)', async () => {
    await open([soup, pasta], false, forecast({ dishWeights: [
      { menuItemId: PASTA, name: 'Pasta', weight: 1.5, daysServed: 30 },
      { menuItemId: SOUP, name: 'Tomato soup', weight: 0.5, daysServed: 30 }
    ] }));

    page().menuDate.set('2026-11-04');
    dishButton('Pasta').click();
    dishButton('Tomato soup').click();
    fixture.detectChanges();

    expect(text()).toContain('Forecast: about 398 portions in total. By how each dish has sold:');
    expect(hintDishes()).toEqual(['Pasta about 299', 'Tomato soup about 99']);
  });

  it('given a chosen dish never served, when shown, then it gets an average share and says it is new', async () => {
    await open();

    page().menuDate.set('2026-11-04');
    dishButton('Pasta').click();
    dishButton('Tomato soup').click();
    fixture.detectChanges();

    expect(hintDishes()).toEqual(['Pasta (new: an average share) about 199', 'Tomato soup (new: an average share) about 199']);
  });

  it('given a forecast day and no dish chosen, when shown, then the hint asks to choose dishes', async () => {
    await open();

    page().menuDate.set('2026-11-03');
    fixture.detectChanges();

    expect(text()).toContain('Forecast: about 412 portions in total. Choose dishes to see it per dish.');
  });

  it('given no forecast, when shown, then the page says so and still publishes', async () => {
    await open([soup, pasta], true);
    dishButton('Pasta').click();
    fixture.detectChanges();

    expect(text()).toContain('No forecast for this date.');
    expect(publishButton().disabled).toBe(false);
  });

  it('given chosen dishes, when publishing, then it posts the date, the portions and every window with its capacity', async () => {
    await open();
    dishButton('Pasta').click();
    page().portions.set(15);
    page().capacity.set(8);
    fixture.detectChanges();

    publishButton().click();
    const request = http.expectOne('/api/v1/daily-menus');
    request.flush({});
    await fixture.whenStable();

    expect(request.request.body.date).toBe('2026-11-02');
    expect(request.request.body.entries).toEqual([{ menuItemId: PASTA, portionsTotal: 15 }]);
    expect(request.request.body.slots.length).toBe(12);
    expect(request.request.body.slots[0]).toEqual({ start: '12:00:00', end: '12:15:00', capacity: 8 });
    expect(fixture.nativeElement.querySelector('[role="status"]').textContent).toContain('Daily menu for Mon 2 Nov published with 1 dish(es).');
  });

  it('given a date already published, when publishing, then the API\'s refusal replaces the last success', async () => {
    await open();
    dishButton('Pasta').click();
    fixture.detectChanges();
    publishButton().click();
    http.expectOne('/api/v1/daily-menus').flush({});
    await fixture.whenStable();

    publishButton().click();
    const refused = problem('DailyMenu.AlreadyPublished', 409);
    http.expectOne('/api/v1/daily-menus').flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('A menu is already published for this date.');
    expect(fixture.nativeElement.querySelector('[role="status"]')).toBeNull();
  });

  it('given the dishes or settings fail, when opened, then the banner says so', async () => {
    fixture = TestBed.createComponent(MenusPageComponent);
    const failed = problem('X', 500, '');
    http.expectOne('/api/v1/canteen/settings').flush(failed.body, failed.init);
    http.expectOne(r => r.url === '/api/v1/menu-items').flush(failed.body, failed.init);
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('The dishes could not be loaded.');
    expect(text()).toContain('The pickup windows load with the canteen settings.');
  });
});
