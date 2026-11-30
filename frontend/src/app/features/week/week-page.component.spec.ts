import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { WeekPageComponent } from './week-page.component';
import { CanteenSettings, DailyMenu, Product } from '../../core/models/api.models';
import { entry, menu, problem, product, settings } from '../../../testing/api-fakes';
import { cellWords, words } from '../../../testing/dom';

describe('WeekPageComponent', () => {
  let fixture: ComponentFixture<WeekPageComponent>;
  let http: HttpTestingController;
  const soup = product({ id: 'soup', name: 'Tomato soup', category: 'Soup' });
  const pasta = product({ id: 'pasta', name: 'Pasta', category: 'Main' });
  const today = menu('2026-11-02', [entry(soup.id)]);
  const tomorrow = { ...menu('2026-11-03', [entry(pasta.id), entry(soup.id, { portionsLeft: 0 })]), id: 'tomorrow' };
  const text = () => (fixture.nativeElement.textContent as string).replace(/\s+/g, ' ');
  /** The day columns' headers, and the dish rows' cells (dish first, then one per day). */
  const days = () => Array.from(fixture.nativeElement.querySelectorAll('th[data-day]') as NodeListOf<HTMLElement>);
  const rows = () => Array.from(fixture.nativeElement.querySelectorAll('table[data-week] tbody tr') as NodeListOf<HTMLElement>).map(row => cellWords(row));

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

  it('given two menus out of order, when loaded, then a column per day in date order, today labelled', () => {
    answerLoad(settings(), [tomorrow, today], [soup, pasta]);

    expect(days().map(day => day.getAttribute('data-day'))).toEqual(['2026-11-02', '2026-11-03']);
    expect(words(days()[0])).toMatch(/^Today, Mon 2 Nov/);
    expect(words(days()[1])).toMatch(/^Tue 3 Nov/);
  });

  it('given dishes on either day, when loaded, then a row per dish in serving-line order with its category and the portions left each day', () => {
    answerLoad(settings(), [tomorrow, today], [soup, pasta]);

    expect(rows()).toEqual([
      ['Tomato soup Soup', '10 left', 'Sold out'],
      ['Pasta Main', '– Not on this menu', '10 left']
    ]);
  });

  it('given portions left, when loaded, then the cell reads with a space between the number and left, as rendered', () => {
    answerLoad(settings(), [today], [soup]);

    // textContent, not words(): words() joins pieces with spaces and hid "10left" (UI4's e2e run found it).
    expect(fixture.nativeElement.querySelector('table[data-week] tbody td:nth-child(2)').textContent.trim()).toBe('10 left');
  });

  it('given a dish on one day only, when loaded, then the other day shows a dash, read as not on this menu', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    const cell = fixture.nativeElement.querySelectorAll('table[data-week] tbody tr')[1].querySelectorAll('td')[1] as HTMLElement;
    expect(cell.querySelector('[aria-hidden="true"]')!.textContent).toBe('–');
    expect(cell.querySelector('.sr-only')!.textContent).toBe('Not on this menu');
  });

  it('given today closed, when loaded, then today says Closed and links to see its menu, a later day to order', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    expect(words(days()[0])).toContain('Closed');
    expect(words(days()[0].querySelector('a')!)).toBe('See the menu for today');
    expect(days()[0].querySelector('a')!.getAttribute('href')).toBe('/?day=2026-11-02');
    expect(words(days()[1])).toContain('Open until 10:00');
    expect(words(days()[1].querySelector('a')!)).toBe('Order for Tue 3 Nov');
    expect(days()[1].querySelector('a')!.getAttribute('href')).toBe('/?day=2026-11-03');
  });

  it('given today open, when loaded, then its link reads Order for today', () => {
    answerLoad(settings(), [today], [soup]);

    expect(words(days()[0].querySelector('a')!)).toBe('Order for today');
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
