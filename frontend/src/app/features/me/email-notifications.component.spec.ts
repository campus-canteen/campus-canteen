import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { EmailNotificationsComponent } from './email-notifications.component';
import { Profile } from '../../core/models/api.models';
import { profile } from '../../../testing/api-fakes';

describe('EmailNotificationsComponent', () => {
  let fixture: ComponentFixture<EmailNotificationsComponent>;
  let http: HttpTestingController;
  let saved: Profile[];
  const box = (kind: string) => fixture.nativeElement.querySelector(`[data-email-kind="${kind}"] input`) as HTMLInputElement;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(EmailNotificationsComponent);
    fixture.componentRef.setInput('profile', profile({ emailNotifications: ['TopUpCredited'] }));
    saved = [];
    fixture.componentInstance.saved.subscribe(each => saved.push(each));
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the account’s choice, when shown, then a checkbox per kind is ticked as it says', () => {
    expect(fixture.nativeElement.querySelectorAll('input[type="checkbox"]').length).toBe(4);
    expect(box('TopUpCredited').checked).toBe(true);
    expect(box('DishBack').checked).toBe(false);
    expect(fixture.nativeElement.querySelector('[data-email-kind="DishBack"]').textContent).toContain('A dish I wait for is back');
  });

  it('given a kind ticked, when changed, then it PUTs the whole choice in the API’s order and passes on the profile', () => {
    box('DishBack').click();
    fixture.detectChanges();

    const request = http.expectOne('/api/v1/me/profile');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ emailNotifications: ['DishBack', 'TopUpCredited'] });
    request.flush(profile({ emailNotifications: ['DishBack', 'TopUpCredited'] }));
    expect(saved[0].emailNotifications).toEqual(['DishBack', 'TopUpCredited']);
  });

  it('given a kind unticked, when changed, then it is left out', () => {
    box('TopUpCredited').click();
    fixture.detectChanges();

    expect(http.expectOne('/api/v1/me/profile').request.body).toEqual({ emailNotifications: [] });
  });

  it('given two quick changes, when saved, then the second waits for the first and an older answer never unticks the newer click', () => {
    box('DishBack').click();
    box('NoShowRecorded').click();
    fixture.detectChanges();

    http.expectOne('/api/v1/me/profile').flush(profile({ emailNotifications: ['DishBack', 'TopUpCredited'] }));
    fixture.componentRef.setInput('profile', saved[0]);
    fixture.detectChanges();
    expect(box('NoShowRecorded').checked).toBe(true);

    expect(http.expectOne('/api/v1/me/profile').request.body).toEqual({ emailNotifications: ['DishBack', 'TopUpCredited', 'NoShowRecorded'] });
  });

  it('given a save refused, when it answers, then it says so', () => {
    box('DishBack').click();

    http.expectOne('/api/v1/me/profile').flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-emails-error]').textContent).toContain('Your choice could not be saved.');
  });
});
