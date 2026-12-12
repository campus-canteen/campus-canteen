import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { problem, settings } from '../../../testing/api-fakes';
import { PERIOD_URL, SETTINGS_URL, answerRecentLikes, ratedDish } from '../../../testing/recent-likes';
import { NOT_RATED, RECENT_LIKES_DAYS, recentLikes } from './recent-likes';

const SOUP = '0195d000-0000-7000-8000-000000000101';
const PIE = '0195d000-0000-7000-8000-000000000102';

@Component({ selector: 'cc-likes-host', template: '' })
class HostComponent {
  readonly likes = recentLikes();
}

// The last 30 days' ratings per dish (Sprint 8 item 4): route 30 from the canteen's today (D31), a side read that
// leaves the dashes when it fails.
describe('recentLikes', () => {
  let http: HttpTestingController;
  let host: HostComponent;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    host = TestBed.createComponent(HostComponent).componentInstance;
  });

  afterEach(() => http.verify());

  it('given the canteen\'s today, when loaded, then it asks route 30 for the 30 days ending today, today included', () => {
    const request = answerRecentLikes(http, [], { today: '2026-11-02' });

    expect(RECENT_LIKES_DAYS).toBe(30);
    expect(request.params.get('from')).toBe('2026-10-04');
    expect(request.params.get('to')).toBe('2026-11-02');
  });

  it('given today early in a month, when loaded, then the 30 days reach back into the month before', () => {
    const request = answerRecentLikes(http, [], { today: '2026-03-01' });

    expect(request.params.get('from')).toBe('2026-01-31');
    expect(request.params.get('to')).toBe('2026-03-01');
  });

  it('given rated and unrated dishes, when route 30 answers, then each dish has its share and count, by its id', () => {
    answerRecentLikes(http, [ratedDish(SOUP, 0.84, 25), ratedDish(PIE, null, 0)]);

    expect(host.likes().get(SOUP)).toEqual({ likedShare: 0.84, ratings: 25 });
    expect(host.likes().get(PIE)).toEqual(NOT_RATED);
  });

  it('given no answer yet, when read, then no dish has ratings', () => {
    expect(host.likes().size).toBe(0);

    answerRecentLikes(http, []);
  });

  it('given route 30 refuses, when it answers, then no dish has ratings and nothing is thrown', () => {
    const refused = problem('Auth.SignInRequired', 401);
    http.expectOne(SETTINGS_URL).flush(settings());

    http.expectOne(request => request.url === PERIOD_URL).flush(refused.body, refused.init);

    expect(host.likes().size).toBe(0);
  });

  it('given the settings fail, when they answer, then route 30 is never asked', () => {
    http.expectOne(SETTINGS_URL).flush(null, { status: 500, statusText: 'Server Error' });

    http.expectNone(request => request.url === PERIOD_URL);
    expect(host.likes().size).toBe(0);
  });
});
