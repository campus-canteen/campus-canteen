import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { ForecastLogComponent } from './forecast-log.component';
import { SAVE_FILE } from '../../core/export/csv';
import { settings } from '../../../testing/api-fakes';
import { SavedFile, recordSaves } from '../../../testing/dom';

const SETTINGS = '/api/v1/canteen/settings';
const LOG = '/api/v1/forecast/logs';
const CSV = '﻿Id,Asked at\r\n';

// The administrator's forecast log download (D51, EX2): the dates start from the API's today, the file is saved as the
// API named it, and a refusal shows in the section.
describe('ForecastLogComponent', () => {
  let fixture: ComponentFixture<ForecastLogComponent>;
  let http: HttpTestingController;
  let saved: SavedFile[];
  const page = () => fixture.nativeElement as HTMLElement;
  const input = (name: string) => page().querySelector(`input[name="${name}"]`) as HTMLInputElement;
  const download = () => Array.from(page().querySelectorAll('button')).find(b => b.textContent!.includes('Download') || b.textContent!.includes('Downloading')) as HTMLButtonElement;
  const status = () => page().querySelector('[role="status"]')?.textContent?.trim() ?? '';
  const alert = () => page().querySelector('[role="alert"]')?.textContent?.trim() ?? '';
  const type = (name: string, value: string) => {
    input(name).value = value;
    input(name).dispatchEvent(new Event('input'));
  };
  const render = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };
  const answerSettings = async () => {
    http.expectOne(SETTINGS).flush(settings({ today: '2026-12-01' }));
    await render();
  };
  const logRequest = (): TestRequest => http.expectOne(request => request.url === LOG);

  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: SAVE_FILE, useValue: recordSaves(saved) }] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ForecastLogComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the API\'s today, when the section opens, then the dates cover the last 30 days up to today', async () => {
    await answerSettings();

    expect(input('from').value).toBe('2026-11-02');
    expect(input('to').value).toBe('2026-12-01');
    expect(download().disabled).toBe(false);
  });

  it('given dates typed before the settings arrive, when they arrive, then the typed dates stay', async () => {
    await render();
    type('from', '2026-10-01');
    type('to', '2026-10-31');

    await answerSettings();

    expect(input('from').value).toBe('2026-10-01');
    expect(input('to').value).toBe('2026-10-31');
  });

  it('given the settings failing, when the section opens, then it says so and the download waits for both dates', async () => {
    http.expectOne(SETTINGS).flush(null, { status: 500, statusText: 'Error' });
    await render();

    expect(alert()).toBe('The canteen settings could not be loaded. Choose both dates.');
    expect(download().disabled).toBe(true);
  });

  it('given a date cleared, when shown, then Download CSV is disabled', async () => {
    await answerSettings();

    type('from', '');
    await render();

    expect(download().disabled).toBe(true);
  });

  it('given the dates, when Download CSV is pressed, then it asks the log for them and saves the file as the API named it', async () => {
    await answerSettings();

    download().click();
    await render();
    const request = logRequest();
    expect(download().disabled).toBe(true);
    expect(download().textContent).toContain('Downloading');
    request.flush(new Blob([CSV], { type: 'text/csv' }), {
      headers: { 'Content-Disposition': 'attachment; filename=campuscanteen-forecast-log-2026-11-02-2026-12-01.csv; filename*=UTF-8\'\'campuscanteen-forecast-log-2026-11-02-2026-12-01.csv' }
    });
    await render();

    expect(request.request.params.get('from')).toBe('2026-11-02');
    expect(request.request.params.get('to')).toBe('2026-12-01');
    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-forecast-log-2026-11-02-2026-12-01.csv']);
    expect(new Uint8Array(await saved[0].blob.arrayBuffer()).slice(0, 3)).toEqual(new Uint8Array([0xef, 0xbb, 0xbf]));
    expect(status()).toBe('Saved campuscanteen-forecast-log-2026-11-02-2026-12-01.csv.');
    expect(download().disabled).toBe(false);
  });

  it('given a range the API refuses, when Download CSV is pressed, then the API\'s reason shows and nothing is saved', async () => {
    await answerSettings();
    type('from', '2026-12-05');
    await render();

    download().click();
    const refusal = { code: 'Forecast.InvalidLogRange', detail: 'from and to are both required (yyyy-MM-dd), from on or before to, and at most 366 days in all.' };
    logRequest().flush(new Blob([JSON.stringify(refusal)], { type: 'application/problem+json' }), { status: 400, statusText: 'Bad Request' });
    // The refusal's body is read back from its blob first, which takes a real turn of the event loop.
    await vi.waitFor(() => { fixture.detectChanges(); expect(alert()).not.toBe(''); });

    expect(alert()).toBe(refusal.detail);
    expect(status()).toBe('');
    expect(saved).toEqual([]);
    expect(download().disabled).toBe(false);
  });
});
