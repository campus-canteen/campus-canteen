import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ReportsPageComponent } from './reports-page.component';
import { problem, report, settings } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';

// The day report of any day: today's on open, another date on Show report, and a day without a menu said in words.
describe('ReportsPageComponent', () => {
  let fixture: ComponentFixture<ReportsPageComponent>;
  let http: HttpTestingController;
  const text = () => fixture.nativeElement.textContent as string;
  const words = (element: Element) => {
    const walker = element.ownerDocument.createTreeWalker(element, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) parts.push(walker.currentNode.textContent!.trim());
    return parts.filter(Boolean).join(' ');
  };
  const rows = () => Array.from(fixture.nativeElement.querySelectorAll('cc-day-report tbody tr') as NodeListOf<HTMLElement>).map(words);
  const reportRequest = (date: string) => {
    const request = http.expectOne(r => r.url === '/api/v1/reports/daily');
    expect(request.request.params.get('date')).toBe(date);
    return request;
  };
  const showReport = async (date: string) => {
    fixture.componentInstance.date.set(date);
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement).click();
  };
  const day = report({
    date: '2026-11-02', turnedAway: 4,
    dishes: [
      { menuItemId: SOUP, name: 'Tomato soup', portionsTotal: 20, portionsLeft: 17, portionsOrdered: 3, toCollect: 1, pickedUp: 1, noShow: 1, turnedAway: 4 },
      { menuItemId: '0195d000-0000-7000-8000-000000000002', name: null, portionsTotal: 5, portionsLeft: 5, portionsOrdered: 0, toCollect: 0, pickedUp: 0, noShow: 0, turnedAway: 0 }
    ],
    slots: [{ start: '12:00:00', end: '12:15:00', capacity: 20, booked: 3 }]
  });

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ReportsPageComponent);
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
    reportRequest('2026-11-02').flush(day);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('given a date picked before the API\'s today arrives, when it arrives, then the picked date\'s report loads, not today\'s', async () => {
    const late = TestBed.createComponent(ReportsPageComponent);
    late.componentInstance.date.set('2026-11-05');

    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
    reportRequest('2026-11-05').flush(report({ date: '2026-11-05' }));
    await late.whenStable();

    expect(late.componentInstance.date()).toBe('2026-11-05');
    expect(late.nativeElement.textContent).toContain('Thu 5 Nov');
  });

  it('given the API\'s today, when opened, then today\'s report shows with its totals', () => {
    expect(fixture.componentInstance.date()).toBe('2026-11-02');
    expect(text()).toContain('Mon 2 Nov');
    expect(words(fixture.nativeElement.querySelector('cc-day-report dl'))).toBe('Cooked 20 Ordered 3 To collect 1 Picked up 1 No-show 1 Turned away 4');
  });

  it('given a report, when shown, then each dish is a row by name with its seven numbers, turned away sold out last, an unnamed one said so', () => {
    expect(rows()).toEqual([
      'Tomato soup Cooked 20 Left 17 Ordered 3 To collect 1 Picked up 1 No-show 1 Turned away 4',
      'Unnamed dish Cooked 5 Left 5 Ordered 0 To collect 0 Picked up 0 No-show 0 Turned away 0'
    ]);
  });

  it('given a report, when shown, then its pickup windows show their orders', () => {
    expect(words(fixture.nativeElement.querySelector('cc-window-load'))).toBe('12:00 to 12:15 3 of 20');
  });

  it('given another date, when Show report is pressed, then that day\'s report replaces it', async () => {
    await showReport('2026-10-30');
    reportRequest('2026-10-30').flush({ ...day, date: '2026-10-30' });
    await fixture.whenStable();

    expect(text()).toContain('Fri 30 Oct');
  });

  it('given a date without a menu, when Show report is pressed, then it says so instead of an error', async () => {
    await showReport('2026-11-01');
    const missing = problem('DailyMenu.NotFound', 404);
    reportRequest('2026-11-01').flush(missing.body, missing.init);
    await fixture.whenStable();

    expect(text()).toContain('No menu was published for Sun 1 Nov.');
    expect(fixture.nativeElement.querySelector('cc-day-report')).toBeNull();
    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeNull();
  });

  it('given the API refuses, when Show report is pressed, then its message shows', async () => {
    await showReport('2026-11-03');
    const refused = problem('Auth.Forbidden', 403);
    reportRequest('2026-11-03').flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('Your account cannot do this.');
  });

  it('given an empty menu, when shown, then the report says it has no dishes and no windows', async () => {
    await showReport('2026-11-04');
    reportRequest('2026-11-04').flush({ ...day, dishes: [], slots: [] });
    await fixture.whenStable();

    expect(text()).toContain('This menu has no dishes.');
    expect(text()).toContain('This menu has no pickup windows.');
  });
});

describe('ReportsPageComponent without settings', () => {
  it('given the settings fail, when opened, then it says so and asks for no report', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ReportsPageComponent);

    const failed = problem('X', 500, '');
    http.expectOne('/api/v1/canteen/settings').flush(failed.body, failed.init);
    await fixture.whenStable();

    expect(fixture.nativeElement.textContent).toContain('The canteen settings could not be loaded.');
    http.verify();
  });
});
