import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ReportsPageComponent } from './reports-page.component';
import { SAVE_FILE } from '../../core/export/csv';
import { CHART_FACTORY, ChartHandle } from '../../shared/ui/charts/echarts';
import { periodReport, problem, report, settings } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';

// The day report of any day (UI3, D51): today's on open, another date on Show report, a day without a menu said in
// words; the totals as KPI tiles, the dishes and the windows as charts with their numbers in tables, each exported.
describe('ReportsPageComponent', () => {
  let fixture: ComponentFixture<ReportsPageComponent>;
  let http: HttpTestingController;
  let saved: { fileName: string; blob: Blob }[];
  const text = () => fixture.nativeElement.textContent as string;
  const words = (element: Element) => {
    const walker = element.ownerDocument.createTreeWalker(element, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) parts.push(walker.currentNode.textContent!.trim());
    return parts.filter(Boolean).join(' ');
  };
  const all = (selector: string) => Array.from(fixture.nativeElement.querySelectorAll(selector) as NodeListOf<HTMLElement>);
  const rows = (table: string) => all(`table[${table}] tbody tr`).map(words);
  const kpis = () => all('cc-kpi').map(kpi => `${kpi.querySelector('p')!.textContent!.trim()} ${words(kpi.querySelector('[data-kpi-value]')!.parentElement!).replace(/^(\d+) \1/, '$1')}`);
  const summaries = () => all('cc-chart [role="img"]').map(chart => chart.getAttribute('aria-label'));
  const header = (name: string) => all('table[data-dishes] th').find(th => th.textContent!.trim() === name)!;
  const exportButton = (section: string) => fixture.nativeElement.querySelector(`[aria-labelledby="${section}"] cc-export-csv button`) as HTMLButtonElement;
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
    date: '2026-11-02', portionsTotal: 25, portionsOrdered: 3, toCollect: 1, pickedUp: 1, noShow: 1, turnedAway: 4, leftover: 22, wasted: 23, noShowValue: 10,
    dishes: [
      { menuItemId: '0195d000-0000-7000-8000-000000000002', name: null, portionsTotal: 5, portionsLeft: 5, portionsOrdered: 0, toCollect: 0, pickedUp: 0, noShow: 0, turnedAway: 0, leftover: 5, wasted: 5, noShowValue: 0 },
      { menuItemId: SOUP, name: 'Tomato soup', portionsTotal: 20, portionsLeft: 17, portionsOrdered: 3, toCollect: 1, pickedUp: 1, noShow: 1, turnedAway: 4, leftover: 17, wasted: 18, noShowValue: 10 }
    ],
    slots: [{ start: '12:15:00', end: '12:30:00', capacity: 20, booked: 20 }, { start: '12:00:00', end: '12:15:00', capacity: 20, booked: 3 }]
  });

  const choose = (section: string, form: string) => {
    (fixture.nativeElement.querySelector(`[aria-labelledby="${section}"] [data-form="${form}"]`) as HTMLButtonElement).click();
    fixture.detectChanges();
  };
  const offered = (section: string) => all(`[aria-labelledby="${section}"] [role="radio"]`).map(radio => radio.dataset['form']);

  beforeEach(async () => {
    saved = [];
    localStorage.clear();
    const fake = { setOption: () => {}, resize: () => {}, dispose: () => {} } as unknown as ChartHandle;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(), provideHttpClientTesting(), { provide: CHART_FACTORY, useValue: () => fake },
        { provide: SAVE_FILE, useValue: (fileName: string, blob: Blob) => saved.push({ fileName, blob }) }
      ]
    });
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

  it('given the API\'s today, when opened, then today\'s report shows with its totals as tiles', () => {
    expect(fixture.componentInstance.date()).toBe('2026-11-02');
    expect(text()).toContain('Mon 2 Nov');
    expect(kpis()).toEqual(['Ordered 3 of 25', 'To collect 1', 'Picked up 1', 'No-show 1', 'Turned away 4']);
  });

  it('given a report, when shown, then each dish is a row by name with its seven numbers, an unnamed one said so', () => {
    expect(rows('data-dishes')).toEqual([
      'Tomato soup 20 17 3 1 1 1 4',
      'Unnamed dish 5 5 0 0 0 0 0'
    ]);
  });

  it('given a report, when shown, then the dish chart says where each dish\'s portions stand', () => {
    expect(summaries()[0]).toBe('Portions per dish: Tomato soup: picked up 1, to collect 1, no-show 1, left 17; Unnamed dish: picked up 0, to collect 0, no-show 0, left 5.');
  });

  describe('each chart\'s form, the viewer\'s (D54)', () => {
    it('given two dishes, when shown, then the dishes offer four forms and the windows three, the defaults checked', () => {
      expect(offered('report-dishes-heading')).toEqual(['stacked', 'side-by-side', 'percent', 'share']);
      expect(offered('report-windows-heading')).toEqual(['columns', 'line', 'fill']);
      expect(all('[role="radio"][aria-checked="true"]').map(radio => radio.dataset['form'])).toEqual(['stacked', 'columns']);
    });

    it('given the dishes, when 100 % is chosen, then each dish is its own whole, the counts kept and their shares added', () => {
      choose('report-dishes-heading', 'percent');

      expect(summaries()[0]).toBe('Portions per dish: Tomato soup: picked up 1 (5 %), to collect 1 (5 %), no-show 1 (5 %), left 17 (85 %); Unnamed dish: picked up 0 (0 %), to collect 0 (0 %), no-show 0 (0 %), left 5 (100 %).');
    });

    it('given the dishes, when Share is chosen, then a donut says each dish\'s share of the portions cooked, and the table stays', () => {
      choose('report-dishes-heading', 'share');

      expect(summaries()[0]).toBe('Share of the portions cooked, 25 cooked: Tomato soup 20 (80 %), Unnamed dish 5 (20 %).');
      expect(rows('data-dishes')).toEqual(['Tomato soup 20 17 3 1 1 1 4', 'Unnamed dish 5 5 0 0 0 0 0']);
    });

    it('given the dishes, when Side by side is chosen, then the words are the stacked bar\'s', () => {
      choose('report-dishes-heading', 'side-by-side');

      expect(summaries()[0]).toBe('Portions per dish: Tomato soup: picked up 1, to collect 1, no-show 1, left 17; Unnamed dish: picked up 0, to collect 0, no-show 0, left 5.');
    });

    it('given Share chosen, when a day with one dish is shown, then Share is not offered and the default shows, quietly', async () => {
      choose('report-dishes-heading', 'share');

      await showReport('2026-11-03');
      reportRequest('2026-11-03').flush(report({ date: '2026-11-03', dishes: [day.dishes[1]], slots: day.slots }));
      await fixture.whenStable();
      fixture.detectChanges();

      expect(offered('report-dishes-heading')).toEqual(['stacked', 'side-by-side', 'percent']);
      expect(summaries()[0]).toMatch(/^Portions per dish: Tomato soup:/);
    });

    it('given the windows, when Fill is chosen, then each is its share of its places, full said, no window marked now', () => {
      choose('report-windows-heading', 'fill');

      expect(summaries()[1]).toBe('Orders booked per pickup window: 12:00 3 of 20 (15 %), 12:15 20 of 20 (full).');
      expect(all('cc-chart [data-legend] li').map(words)).not.toContain('Window now');
    });

    it('given the windows, when Line is chosen, then booked and places are two lines', () => {
      choose('report-windows-heading', 'line');

      expect(summaries()[1]).toBe('Orders booked per pickup window: 12:00: booked 3, places 20; 12:15: booked 20, places 20.');
    });
  });

  it('given the dish table, when a number\'s header is pressed, then the rows sort by it and the header says so; again, the other way', async () => {
    header('Left').querySelector('button')!.click();
    await fixture.whenStable();

    expect(rows('data-dishes').map(row => row.split(' ')[0])).toEqual(['Unnamed', 'Tomato']);
    expect(header('Left').getAttribute('aria-sort')).toBe('ascending');
    expect(header('Dish').getAttribute('aria-sort')).toBe('none');

    header('Left').querySelector('button')!.click();
    await fixture.whenStable();

    expect(rows('data-dishes').map(row => row.split(' ')[0])).toEqual(['Tomato', 'Unnamed']);
    expect(header('Left').getAttribute('aria-sort')).toBe('descending');
  });

  it('given the dish table, when the name\'s header is pressed twice, then the dishes run from Z to A', async () => {
    header('Dish').querySelector('button')!.click();
    await fixture.whenStable();
    header('Dish').querySelector('button')!.click();
    await fixture.whenStable();

    expect(rows('data-dishes').map(row => row.split(' ')[0])).toEqual(['Unnamed', 'Tomato']);
  });

  it('given a report, when shown, then the windows run by start time with their bookings, a full one said so, and as columns', () => {
    expect(rows('data-windows')).toEqual(['12:00 to 12:15 3 20', '12:15 to 12:30 Full, 20 20']);
    expect(summaries()[1]).toBe('Orders booked per pickup window: 12:00 3 of 20, 12:15 20 of 20.');
  });

  it('given the dish table sorted, when Export CSV is pressed, then the day\'s file holds the table\'s header and rows in its order', async () => {
    header('Left').querySelector('button')!.click();
    await fixture.whenStable();

    exportButton('report-dishes-heading').click();

    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-report-dishes-2026-11-02.csv']);
    expect((await saved[0].blob.text()).split('\r\n')).toEqual([
      'Dish,Cooked,Left,Ordered,To collect,Picked up,No-show,Turned away',
      'Unnamed dish,5,5,0,0,0,0,0',
      'Tomato soup,20,17,3,1,1,1,4',
      ''
    ]);
  });

  it('given the windows, when their Export CSV is pressed, then the file holds each window with its bookings and places', async () => {
    exportButton('report-windows-heading').click();

    expect(saved[0].fileName).toBe('campuscanteen-report-windows-2026-11-02.csv');
    expect((await saved[0].blob.text()).split('\r\n')).toEqual(['Window,Booked,Places', '12:00 to 12:15,3,20', '12:15 to 12:30,20,20', '']);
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

  it('given an empty menu, when shown, then the report says it has no dishes and no windows, with no chart and only the takings to export', async () => {
    await showReport('2026-11-04');
    reportRequest('2026-11-04').flush({ ...day, dishes: [], slots: [] });
    await fixture.whenStable();

    expect(text()).toContain('This menu has no dishes.');
    expect(text()).toContain('This menu has no pickup windows.');
    expect(all('cc-chart')).toHaveLength(0);
    expect(all('cc-export-csv')).toHaveLength(1);
    expect(fixture.nativeElement.querySelector('[data-report-takings] cc-export-csv')).not.toBeNull();
  });

  describe('the period', () => {
    const chip = (name: string) => all('[aria-label="Report over"] button').find(button => button.textContent!.trim() === name)!;
    const periodRequest = (from: string, to: string) => {
      const request = http.expectOne(r => r.url === '/api/v1/reports/period');
      expect(request.request.params.get('from')).toBe(from);
      expect(request.request.params.get('to')).toBe(to);
      return request;
    };
    const choosePeriod = async () => {
      chip('Period').click();
      await fixture.whenStable();
    };
    const showPeriod = async (from: string, to: string) => {
      fixture.componentInstance.from.set(from);
      fixture.componentInstance.to.set(to);
      fixture.detectChanges();
      (fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement).click();
    };

    it('given the page opens, when shown, then Day is chosen and no period is asked for', () => {
      expect(chip('Day').getAttribute('aria-pressed')).toBe('true');
      expect(chip('Period').getAttribute('aria-pressed')).toBe('false');
    });

    it('given the API\'s today, when Period is chosen, then the last 7 days up to today load and replace the day', async () => {
      await choosePeriod();
      periodRequest('2026-10-27', '2026-11-02').flush(periodReport());
      await fixture.whenStable();

      expect(chip('Period').getAttribute('aria-pressed')).toBe('true');
      expect(fixture.nativeElement.querySelector('cc-period-report h2').textContent).toBe('Tue 27 Oct to Mon 2 Nov');
      expect(fixture.nativeElement.querySelector('cc-day-report')).toBeNull();
    });

    it('given a period shown, when Day and then Period are chosen again, then nothing is asked again and the day comes back', async () => {
      await choosePeriod();
      periodRequest('2026-10-27', '2026-11-02').flush(periodReport());
      await fixture.whenStable();

      chip('Day').click();
      await fixture.whenStable();
      expect(fixture.nativeElement.querySelector('cc-day-report')).not.toBeNull();

      await choosePeriod();
      expect(fixture.nativeElement.querySelector('cc-period-report')).not.toBeNull();
    });

    it('given other dates, when Show period is pressed, then that period is asked for', async () => {
      await choosePeriod();
      periodRequest('2026-10-27', '2026-11-02').flush(periodReport());
      await fixture.whenStable();

      await showPeriod('2026-10-01', '2026-10-31');
      periodRequest('2026-10-01', '2026-10-31').flush(periodReport({ from: '2026-10-01', to: '2026-10-31' }));
      await fixture.whenStable();

      expect(fixture.nativeElement.querySelector('cc-period-report h2').textContent).toBe('Thu 1 Oct to Sat 31 Oct');
    });

    it('given an empty date, when shown, then Show period is disabled', async () => {
      await choosePeriod();
      periodRequest('2026-10-27', '2026-11-02').flush(periodReport());
      await fixture.whenStable();

      fixture.componentInstance.from.set('');
      fixture.detectChanges();

      expect((fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement).disabled).toBe(true);
    });

    it('given a reversed period, when the API refuses it, then its message shows and the last period goes', async () => {
      await choosePeriod();
      periodRequest('2026-10-27', '2026-11-02').flush(periodReport());
      await fixture.whenStable();

      await showPeriod('2026-11-02', '2026-10-27');
      const refused = problem('Report.InvalidPeriod', 400);
      periodRequest('2026-11-02', '2026-10-27').flush(refused.body, refused.init);
      await fixture.whenStable();

      expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('The period’s first day must be on or before its last day.');
      expect(fixture.nativeElement.querySelector('cc-period-report')).toBeNull();
    });

    it('given a period too long, when the API refuses it, then the UI\'s message names the API\'s limit', async () => {
      await choosePeriod();
      const refused = problem('Report.PeriodTooLong', 400, 'The period cannot exceed 92 days.');
      periodRequest('2026-10-27', '2026-11-02').flush(refused.body, refused.init);
      await fixture.whenStable();

      expect(fixture.nativeElement.querySelector('[role="alert"]').textContent.trim()).toBe('A report period covers at most 92 days. Pick a shorter one.');
    });

    it('given the period failed, when Period is chosen again, then it waits for Show period instead of asking again', async () => {
      await choosePeriod();
      const refused = problem('X', 500, '');
      periodRequest('2026-10-27', '2026-11-02').flush(refused.body, refused.init);
      await fixture.whenStable();

      chip('Day').click();
      await choosePeriod();

      expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('The period report could not be loaded. Try again.');
    });
  });
});

describe('ReportsPageComponent with Period chosen before the settings arrive', () => {
  it('given Period chosen early and both dates typed, when the API\'s today arrives, then the period loads with the typed dates kept', async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: CHART_FACTORY, useValue: () => ({ setOption: () => {}, resize: () => {}, dispose: () => {} }) }] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ReportsPageComponent);
    fixture.componentInstance.show('period');
    fixture.componentInstance.from.set('2026-10-01');
    fixture.componentInstance.to.set('2026-10-31');

    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
    http.expectOne(r => r.url === '/api/v1/reports/daily').flush(report());
    const period = http.expectOne(r => r.url === '/api/v1/reports/period');

    expect(period.request.params.get('from')).toBe('2026-10-01');
    expect(period.request.params.get('to')).toBe('2026-10-31');
    period.flush(periodReport());
    http.verify();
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
