import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { WeekPageComponent } from './week-page.component';
import { CanteenSettings, DailyMenu, Product } from '../../core/models/api.models';
import { entry, menu, problem, product, settings } from '../../../testing/api-fakes';

describe('WeekPageComponent', () => {
  let fixture: ComponentFixture<WeekPageComponent>;
  let http: HttpTestingController;
  const soup = product({ id: 'soup', name: 'Tomato soup', category: 'Soup' });
  const pasta = product({ id: 'pasta', name: 'Pasta', category: 'Main' });
  const today = menu('2026-11-02', [entry(soup.id)]);
  const tomorrow = { ...menu('2026-11-03', [entry(pasta.id), entry(soup.id, { portionsLeft: 0 })]), id: 'tomorrow' };
  const text = () => (fixture.nativeElement.textContent as string).replace(/\s+/g, ' ');
  const days = () => Array.from(fixture.nativeElement.querySelectorAll('article') as NodeListOf<HTMLElement>);

  /** Answers the page's loads: the canteen's clock, then the menus and the dishes. */
  function answerLoad(canteen: CanteenSettings, menus: DailyMenu[], products: Product[]): void {
    http.expectOne('/api/v1/canteen/settings').flush(canteen);
    http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: menus });
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: products });
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(WeekPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the menus still loading, when shown, then it says so', () => {
    expect(text()).toContain('Loading the menus…');

    answerLoad(settings(), [], []);
  });

  it('given the API settings, when loading, then it asks for the menus from the API\'s today to 14 days later', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-30' }));

    const range = http.expectOne(r => r.url === '/api/v1/daily-menus').request.params;
    expect(range.get('from')).toBe('2026-11-30');
    expect(range.get('to')).toBe('2026-12-14');
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [] });
  });

  it('given two menus out of order, when loaded, then each day shows in date order with its dishes by category', () => {
    answerLoad(settings(), [tomorrow, today], [soup, pasta]);

    expect(days().map(day => day.getAttribute('aria-label'))).toEqual(['Today, Mon 2 Nov', 'Tue 3 Nov']);
    const categories = Array.from(days()[1].querySelectorAll('h3')).map(h => h.textContent!.trim());
    expect(categories).toEqual(['Soup', 'Main']);
    expect(days()[0].textContent).toContain('10 left');
  });

  it('given a sold-out dish, when loaded, then it reads Sold out', () => {
    answerLoad(settings(), [tomorrow], [soup, pasta]);

    expect(days()[0].textContent!.replace(/\s+/g, ' ')).toContain('Tomato soupSold out');
  });

  it('given today closed, when loaded, then today says Closed and links to see its menu, a later day to order', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    expect(days()[0].textContent).toContain('Closed');
    expect(days()[0].querySelector('a')!.textContent).toContain('See the menu');
    expect(days()[0].querySelector('a')!.getAttribute('href')).toBe('/?day=2026-11-02');
    expect(days()[1].textContent).toContain('Open until 10:00');
    expect(days()[1].querySelector('a')!.textContent).toContain('Order for Tue 3 Nov');
    expect(days()[1].querySelector('a')!.getAttribute('href')).toBe('/?day=2026-11-03');
  });

  it('given today open, when loaded, then its link says Order for today', () => {
    answerLoad(settings(), [today], [soup]);

    expect(days()[0].querySelector('a')!.textContent).toContain('Order for today');
  });

  it('given no menu published, when loaded, then it says so', () => {
    answerLoad(settings(), [], []);

    expect(text()).toContain('No menu published yet');
  });

  it('given the API fails, when loading, then its message shows', () => {
    const error = problem('Server.Unexpected', 500, 'Something broke on the server.');

    http.expectOne('/api/v1/canteen/settings').flush(error.body, error.init);
    fixture.detectChanges();

    expect(text()).toContain('Something broke on the server.');
    expect(text()).not.toContain('No menu published yet');
  });
});
