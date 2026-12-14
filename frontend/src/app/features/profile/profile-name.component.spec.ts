import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ProfileNameComponent } from './profile-name.component';
import { SessionStore } from '../../core/state/session.store';
import { Profile } from '../../core/models/api.models';
import { account, problem, profile } from '../../../testing/api-fakes';

const PROFILE = '/api/v1/me/profile';

// The name and email of the profile (D68, R36): the email shown, the name saved alone, the API's length limit under the field.
describe('ProfileNameComponent', () => {
  let fixture: ComponentFixture<ProfileNameComponent>;
  let http: HttpTestingController;
  let saved: Profile[];
  const page = () => fixture.nativeElement as HTMLElement;
  const input = () => page().querySelector('input[name="name"]') as HTMLInputElement;
  const save = () => page().querySelector('button[type="submit"]') as HTMLButtonElement;
  const type = (value: string) => {
    input().value = value;
    input().dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };
  const submit = () => {
    page().querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(SessionStore).signedIn(account());
    fixture = TestBed.createComponent(ProfileNameComponent);
    fixture.componentRef.setInput('profile', profile());
    saved = [];
    fixture.componentInstance.saved.subscribe(answer => saved.push(answer));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given a profile, when shown, then the email is text that cannot change and the name is in the field', () => {
    expect(page().querySelector('[data-profile-email]')!.textContent).toBe('ana.pop@student.example');
    expect(input().value).toBe('Ana Pop (SYNTHETIC)');
    expect(save().disabled).toBe(true);
  });

  it('given a new name, when saved, then only the name is sent trimmed, the session shows it and it says so', () => {
    type('  Ana Maria Pop  ');
    submit();

    const request = http.expectOne(PROFILE);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ name: 'Ana Maria Pop' });
    request.flush(profile({ name: 'Ana Maria Pop' }));
    fixture.detectChanges();

    expect(TestBed.inject(SessionStore).account()!.name).toBe('Ana Maria Pop');
    expect(saved.map(answer => answer.name)).toEqual(['Ana Maria Pop']);
    expect(page().querySelector('[role="status"]')!.textContent).toContain('Your name is saved.');
  });

  it('given an empty name, when shown, then Save name is disabled and nothing is sent', () => {
    type('   ');
    submit();

    expect(save().disabled).toBe(true);
  });

  it('given a name too long, when saved, then the API\'s words show under the field', () => {
    type('A'.repeat(101));
    submit();
    const refusal = problem('Account.NameTooLong', 400, 'Name must have at most 100 characters.');
    http.expectOne(PROFILE).flush(refusal.body, refusal.init);
    fixture.detectChanges();

    expect(page().querySelector('cc-field')!.textContent).toContain('Name must have at most 100 characters.');
    expect(input().getAttribute('aria-invalid')).toBe('true');
  });

  it('given the API unreachable, when saved, then it says so in an alert', () => {
    type('Ana Maria Pop');
    submit();
    http.expectOne(PROFILE).error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });
    fixture.detectChanges();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('not reachable');
  });
});
