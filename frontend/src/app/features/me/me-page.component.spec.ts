import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MePageComponent } from './me-page.component';
import { ThemeStore } from '../../core/state/theme.store';
import { SessionStore } from '../../core/state/session.store';
import { account } from '../../../testing/api-fakes';

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStubComponent {}

// Me holds the account (its own spec: account-card) and the theme switch, tested through it.
describe('MePageComponent', () => {
  let harness: RouterTestingHarness;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const button = (label: string) => (Array.from(doc().querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim() === label)!;

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: 'me', component: MePageComponent }, { path: 'orders', component: PageStubComponent }])]
    });
    TestBed.inject(SessionStore).signedIn(account());
    harness = await RouterTestingHarness.create('/me');
  });

  afterEach(() => {
    TestBed.inject(ThemeStore).choice.set('system');
    TestBed.tick();
  });

  it('given Me, when shown, then it links to My orders', () => {
    expect(doc().querySelector('a[href="/orders"]')!.textContent).toContain('My orders');
  });

  it('given Me, when shown, then it links to the wallet', () => {
    expect(doc().querySelector('a[href="/wallet"]')!.textContent).toContain('Wallet');
  });

  it('given Me, when shown, then it has a Change password section with the form', () => {
    const section = doc().querySelector('[aria-labelledby="password-title"]')!;

    expect(section.querySelector('h2')!.textContent!.trim()).toBe('Change password');
    expect(section.querySelector('cc-change-password')).not.toBeNull();
  });

  it('given Me, when choosing Dark, then the theme is dark and Dark is pressed', () => {
    button('Dark').click();
    harness.detectChanges();

    expect(TestBed.inject(ThemeStore).choice()).toBe('dark');
    expect(button('Dark').getAttribute('aria-pressed')).toBe('true');
    expect(button('Device').getAttribute('aria-pressed')).toBe('false');
  });

  it('given a student signed in, when Me is shown, then it shows their name, email and Sign out', () => {
    expect(doc().querySelector('cc-account-card')!.textContent).toContain('Ana Pop (SYNTHETIC)');
    expect(doc().querySelector('cc-account-card')!.textContent).toContain('ana.pop@student.example');
    expect(button('Sign out')).toBeTruthy();
  });

  it('given Me, when shown, then it offers the three languages with English pressed (D57)', () => {
    harness.detectChanges();

    const languages = doc().querySelector('[aria-labelledby="language-title"] [role="group"]')!;
    expect(Array.from(languages.querySelectorAll('button')).map(b => [b.textContent!.trim(), b.getAttribute('aria-pressed')]))
      .toEqual([['Română', 'false'], ['English', 'true'], ['Français', 'false']]);
  });
});
