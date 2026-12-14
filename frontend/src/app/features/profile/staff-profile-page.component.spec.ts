import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { StaffProfilePageComponent } from './staff-profile-page.component';
import { SessionStore } from '../../core/state/session.store';
import { account, profile } from '../../../testing/api-fakes';

// The staff profile (D68): the name, the language saved to the account and the password; nothing a student has.
describe('StaffProfilePageComponent', () => {
  let fixture: ComponentFixture<StaffProfilePageComponent>;
  let http: HttpTestingController;
  const page = () => fixture.nativeElement as HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(SessionStore).signedIn(account({ role: 'Manager', email: 'manager@canteen.example' }));
    fixture = TestBed.createComponent(StaffProfilePageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the profile, when it loads, then the page shows the name to change, the languages and Change password, and no student section', async () => {
    http.expectOne('/api/v1/me/profile').flush(profile({ role: 'Manager', email: 'manager@canteen.example', name: 'Canteen Manager (SYNTHETIC)' }));
    fixture.detectChanges();
    await fixture.whenStable();

    expect(page().querySelector('h1')!.textContent!.trim()).toBe('Profile');
    expect((page().querySelector('input[name="name"]') as HTMLInputElement).value).toBe('Canteen Manager (SYNTHETIC)');
    expect(page().querySelectorAll('[data-language]').length).toBe(3);
    expect(page().querySelector('cc-change-password')).not.toBeNull();
    expect(page().querySelector('[data-open-delete], [data-download-data], [data-allergen]')).toBeNull();
  });

  it('given the profile fails, when it answers, then the page says so', () => {
    http.expectOne('/api/v1/me/profile').flush(null, { status: 500, statusText: 'Error' });
    fixture.detectChanges();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('Your profile could not be loaded.');
  });
});
