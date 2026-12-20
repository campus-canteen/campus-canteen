import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuditPageComponent } from './audit-page.component';
import { SAVE_FILE } from '../../core/export/csv';
import { AuditEntry, AuditLogPage } from '../../core/models/api.models';
import { auditEntry, problem, settings } from '../../../testing/api-fakes';
import { SavedFile, recordSaves } from '../../../testing/dom';

const SETTINGS = '/api/v1/canteen/settings';
const LOG = '/api/v1/audit';
const EXPORT = '/api/v1/audit/export';
const nbsp = '\u00a0';

function pageOf(entries: AuditEntry[], overrides: Partial<AuditLogPage> = {}): AuditLogPage {
  return { from: '2026-11-03', to: '2026-12-02', entries, page: 1, pageSize: 50, totalCount: entries.length, ...overrides };
}

// The administrator's audit log (R45, D78, routes 67 and 68): the last 30 days from the API's today, newest first, paged
// by the API, each action a sentence with its time, and the period exported as the API's CSV.
describe('AuditPageComponent', () => {
  let fixture: ComponentFixture<AuditPageComponent>;
  let http: HttpTestingController;
  let saved: SavedFile[];
  const page = () => fixture.nativeElement as HTMLElement;
  const input = (name: string) => page().querySelector(`input[name="${name}"]`) as HTMLInputElement;
  const button = (selector: string) => page().querySelector(selector) as HTMLButtonElement;
  const rows = () => Array.from(page().querySelectorAll('table[data-audit-entries] tbody tr')) as HTMLTableRowElement[];
  const spans = (cell: Element) => Array.from(cell.querySelectorAll('span')).map(span => span.textContent!.trim());
  const status = () => page().querySelector('[role="status"]')?.textContent?.trim() ?? '';
  const alert = () => page().querySelector('[role="alert"]')?.textContent?.trim() ?? '';
  const log = (): TestRequest => http.expectOne(request => request.url === LOG);
  const type = (name: string, value: string) => {
    input(name).value = value;
    input(name).dispatchEvent(new Event('input'));
  };
  const render = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };
  const open = async (entries: AuditEntry[] = [auditEntry()], overrides: Partial<AuditLogPage> = {}) => {
    http.expectOne(SETTINGS).flush(settings({ today: '2026-12-02' }));
    await render();
    log().flush(pageOf(entries, overrides));
    await render();
  };

  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: SAVE_FILE, useValue: recordSaves(saved) }] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AuditPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the API\'s today, when the page opens, then it asks for the first page of the last 30 days and says it is loading', async () => {
    http.expectOne(SETTINGS).flush(settings({ today: '2026-12-02' }));
    await render();

    const request = log();
    expect(request.request.params.get('from')).toBe('2026-11-03');
    expect(request.request.params.get('to')).toBe('2026-12-02');
    expect(request.request.params.get('page')).toBe('1');
    expect(input('from').value).toBe('2026-11-03');
    expect(input('to').value).toBe('2026-12-02');
    expect(page().textContent).toContain('Loading the audit log.');
    request.flush(pageOf([]));
  });

  it('given entries, when loaded, then each row says what was done, when in the canteen\'s time, and by whom', async () => {
    await open([
      auditEntry({ action: 'DishChanged', amount: 12.5, previousAmount: 10, atUtc: '2026-11-02T08:00:00Z' }),
      auditEntry({ atUtc: '2026-11-02T07:15:00Z' })
    ], { totalCount: 2 });

    expect(rows().map(row => spans(row.cells[0]))).toEqual([
      [`Changed the dish Tomato soup (SYNTHETIC): its price went from 10.00${nbsp}RON to 12.50${nbsp}RON.`, 'Mon 2 Nov, 10:00'],
      [`Added the dish Tomato soup (SYNTHETIC) at 12.50${nbsp}RON.`, 'Mon 2 Nov, 09:15']
    ]);
    expect(spans(rows()[0].cells[1])).toEqual(['Maria Manager (SYNTHETIC)', 'manager@canteen.example']);
    expect(rows()[0].getAttribute('data-entry')).toBe('DishChanged');
    expect(page().querySelector('[data-audit-count]')!.textContent).toBe('(2 in all)');
  });

  it('given an actor deleted since, when loaded, then By names a deleted account and shows no email', async () => {
    await open([auditEntry({ actor: { id: 'actor-1', name: null, email: null } })]);

    expect(spans(rows()[0].cells[1])).toEqual(['a deleted account']);
  });

  it('given no action in the period, when loaded, then it says so instead of a table', async () => {
    await open([]);

    expect(page().querySelector('table')).toBeNull();
    expect(page().querySelector('[data-audit-empty]')!.textContent).toContain('No staff action in this period.');
  });

  it('given one page, when loaded, then there is no Newer or Older', async () => {
    await open();

    expect(page().querySelector('[data-older]')).toBeNull();
  });

  it('given more than a page, when Older is pressed, then it asks for page 2 of the period shown and moves the focus to the heading', async () => {
    await open([auditEntry()], { totalCount: 120 });
    type('from', '2026-01-01');
    await render();

    button('[data-older]').click();
    const request = log();
    request.flush(pageOf([auditEntry()], { page: 2, totalCount: 120 }));
    await render();

    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('from')).toBe('2026-11-03');
    expect(page().textContent).toContain('Page 2 of 3');
    expect(document.activeElement).toBe(page().querySelector('#audit-heading'));
    expect(button('[data-newer]').disabled).toBe(false);
  });

  it('given other days typed, when Show is pressed, then it asks for their first page and keeps the button in place while it loads', async () => {
    await open();
    type('from', '2026-10-01');
    type('to', '2026-10-31');
    await render();

    button('[data-show]').click();
    fixture.detectChanges();
    const request = log();

    expect(request.request.params.get('from')).toBe('2026-10-01');
    expect(request.request.params.get('to')).toBe('2026-10-31');
    expect(request.request.params.get('page')).toBe('1');
    expect(button('[data-show]').disabled).toBe(false);
    expect(button('[data-show]').getAttribute('aria-disabled')).toBe('true');
    request.flush(pageOf([]));
  });

  it('given a read on its way, when Show is pressed again, then nothing more is sent', async () => {
    await open();
    button('[data-show]').click();

    button('[data-show]').click();

    http.expectOne(request => request.url === LOG).flush(pageOf([]));
  });

  it('given a date cleared, when shown, then Show and Export CSV are disabled', async () => {
    await open();

    type('to', '');
    await render();

    expect(button('[data-show]').disabled).toBe(true);
    expect(button('[data-export]').disabled).toBe(true);
  });

  it('given a period the API refuses, when read, then its reason shows in the language with the API\'s limit', async () => {
    http.expectOne(SETTINGS).flush(settings({ today: '2026-12-02' }));
    await render();

    const refusal = problem('Audit.InvalidPeriod', 400);
    log().flush({ ...refusal.body, detail: "Give 'from' and 'to' (yyyy-MM-dd), 'from' not after 'to', at most 366 days." }, refusal.init);
    await render();

    expect(alert()).toBe('Choose a first and a last day, the first on or before the last, at most 366 days in all.');
  });

  it('given a read failing with no reason, when read, then the page says the log could not be loaded', async () => {
    http.expectOne(SETTINGS).flush(settings({ today: '2026-12-02' }));
    await render();

    log().flush(null, { status: 500, statusText: 'Server Error' });
    await render();

    expect(alert()).toBe('The audit log could not be loaded. Try again.');
  });

  it('given the settings failing, when the page opens, then it says so and reads nothing until both days are chosen', async () => {
    http.expectOne(SETTINGS).flush(null, { status: 500, statusText: 'Server Error' });
    await render();

    expect(alert()).toBe('The canteen settings could not be loaded. Choose both days and press Show.');
    expect(button('[data-show]').disabled).toBe(true);
    http.expectNone(request => request.url === LOG);
  });

  it('given dates typed before the settings arrive, when they arrive, then the typed dates are read', async () => {
    await render();
    type('from', '2026-10-01');
    type('to', '2026-10-31');

    http.expectOne(SETTINGS).flush(settings({ today: '2026-12-02' }));
    await render();

    const request = log();
    expect(request.request.params.get('from')).toBe('2026-10-01');
    expect(request.request.params.get('to')).toBe('2026-10-31');
    request.flush(pageOf([]));
  });

  it('given the period, when Export CSV is pressed, then it saves the API\'s file and says so', async () => {
    await open();

    button('[data-export]').click();
    await render();
    const request = http.expectOne(r => r.url === EXPORT);
    expect(button('[data-export]').disabled).toBe(true);
    request.flush(new Blob(['\ufeffId\r\n'], { type: 'text/csv' }), { headers: { 'Content-Disposition': 'attachment; filename=campuscanteen-audit-log-2026-11-03-2026-12-02.csv' } });
    await render();

    expect(request.request.params.get('from')).toBe('2026-11-03');
    expect(request.request.params.get('to')).toBe('2026-12-02');
    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-audit-log-2026-11-03-2026-12-02.csv']);
    expect(status()).toBe('Saved campuscanteen-audit-log-2026-11-03-2026-12-02.csv.');
    expect(button('[data-export]').disabled).toBe(false);
  });

  it('given an export the API refuses, when Export CSV is pressed, then the reason shows and nothing is saved', async () => {
    await open();

    button('[data-export]').click();
    http.expectOne(r => r.url === EXPORT).flush(new Blob([JSON.stringify({ code: 'Audit.InvalidPeriod', detail: 'At most 366 days.' })]), { status: 400, statusText: 'Bad Request' });
    // The refusal's body is read back from its blob first, which takes a real turn of the event loop.
    await vi.waitFor(() => { fixture.detectChanges(); expect(alert()).not.toBe(''); });

    expect(alert()).toBe('Choose a first and a last day, the first on or before the last, at most 366 days in all.');
    expect(saved).toEqual([]);
  });

  it('given an export failing with no reason, when Export CSV is pressed, then the page says it could not be exported', async () => {
    await open();

    button('[data-export]').click();
    http.expectOne(r => r.url === EXPORT).flush(null, { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => { fixture.detectChanges(); expect(alert()).not.toBe(''); });

    expect(alert()).toBe('The audit log could not be exported. Try again.');
  });

  it('given a read on its way, when the page is left, then the request is cancelled', async () => {
    http.expectOne(SETTINGS).flush(settings({ today: '2026-12-02' }));
    await render();
    const request = log();

    fixture.destroy();

    expect(request.cancelled).toBe(true);
  });
});
