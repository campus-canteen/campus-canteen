import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CanteenClockStore, ELAPSED_MS } from './canteen-clock.store';
import { problem, settings } from '../../../testing/api-fakes';

describe('CanteenClockStore', () => {
  let clock: CanteenClockStore;
  let http: HttpTestingController;
  /** The elapsed clock the store reads, moved by hand together with the fake timers. */
  let elapsed = 0;
  const pass = (ms: number) => { elapsed += ms; vi.advanceTimersByTime(ms); };

  beforeEach(() => {
    vi.useFakeTimers();
    elapsed = 1_000;
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: ELAPSED_MS, useValue: () => elapsed }]
    });
    clock = TestBed.inject(CanteenClockStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    TestBed.resetTestingModule();
    vi.useRealTimers();
  });

  it('given nothing loaded, when asked, then there is no day and no countdown', () => {
    expect(clock.day()).toBeNull();
    expect(clock.secondsToCutoff()).toBeNull();
    expect(clock.countdown()).toBe('');
  });

  it('given today open at 09:48:30, when loaded, then the day comes from the API and 11 min 30 s are left', () => {
    clock.load().subscribe();

    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02', nowLocal: '09:48:30' }));

    expect(clock.day()).toEqual({ today: '2026-11-02', todayClosed: false, cutoff: '10:00' });
    expect(clock.secondsToCutoff()).toBe(690);
    expect(clock.countdown()).toBe('12\u00a0min');
  });

  it('given the time from the API, when time passes, then the time now adds the elapsed seconds, also once today is closed', () => {
    clock.load().subscribe();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ todayOrdersClosed: true, nowLocal: '12:14:50' }));

    pass(15_000);

    expect(clock.nowSeconds()).toBe(12 * 3600 + 15 * 60 + 5);
  });

  it('given nothing loaded, when asked the time now, then it is not known', () => {
    expect(clock.nowSeconds()).toBeNull();
  });

  it('given today closed, when loaded, then there is no countdown', () => {
    clock.load().subscribe();

    http.expectOne('/api/v1/canteen/settings').flush(settings({ todayOrdersClosed: true, nowLocal: '10:30:00' }));

    expect(clock.secondsToCutoff()).toBeNull();
    expect(clock.countdown()).toBe('');
  });

  it('given a countdown, when time passes, then it counts down by the elapsed seconds', () => {
    clock.load().subscribe();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ nowLocal: '09:59:00' }));

    pass(15_000);

    expect(clock.secondsToCutoff()).toBe(45);
    expect(clock.countdown()).toBe('45\u00a0s');
  });

  it('given the countdown reaches zero, when the next second ticks, then it asks the API again, which closes today', () => {
    clock.load().subscribe();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ nowLocal: '09:59:58' }));

    pass(2_000);
    http.expectOne('/api/v1/canteen/settings').flush(settings({ todayOrdersClosed: true, nowLocal: '10:00:00' }));

    expect(clock.day()!.todayClosed).toBe(true);
    expect(clock.countdown()).toBe('');
  });

  it('given the API fails when asked again at zero, when the next second ticks, then it asks once more', () => {
    clock.load().subscribe();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ nowLocal: '09:59:59' }));
    pass(1_000);
    const error = problem('Server.Unexpected', 500);
    http.expectOne('/api/v1/canteen/settings').flush(error.body, error.init);

    pass(1_000);

    http.expectOne('/api/v1/canteen/settings').flush(settings({ todayOrdersClosed: true, nowLocal: '10:00:01' }));
    expect(clock.day()!.todayClosed).toBe(true);
  });

  it('given a page loads again, when the API answers, then the countdown restarts from the new time', () => {
    clock.load().subscribe();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ nowLocal: '09:00:00' }));
    pass(5_000);

    clock.load().subscribe();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ nowLocal: '09:30:00' }));

    expect(clock.secondsToCutoff()).toBe(1800);
  });
});
