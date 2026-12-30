import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MePageComponent } from './me-page.component';
import { ThemeStore } from '../../core/state/theme.store';
import { SessionStore } from '../../core/state/session.store';
import { account, profile } from '../../../testing/api-fakes';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { words } from '../../../testing/dom';

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStubComponent {}

// Me holds Sign out (its own spec: account-card) and the theme switch, tested through it.
describe('MePageComponent', () => {
  let harness: RouterTestingHarness;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const button = (label: string) => (Array.from(doc().querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim() === label)!;
  /** The rows of Me that lead to another page, in their order. */
  const rowLinks = () => Array.from(doc().querySelectorAll<HTMLAnchorElement>('cc-me-page a[href]'));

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

  it('given Me, when shown, then it has the Favourite dishes section', () => {
    const section = doc().querySelector('[data-me-favourites]')!;

    expect(section.querySelector('h2')!.textContent).toContain('Favourite dishes');
    expect(section.querySelector('cc-favourite-dishes')).not.toBeNull();
  });

  it('given Me, when shown, then it links to the wallet', () => {
    expect(doc().querySelector('a[href="/wallet"]')!.textContent).toContain('Wallet');
  });

  it('given Me, when shown, then a row after the Wallet one goes to Spending and says what it shows', () => {
    const link = doc().querySelector<HTMLAnchorElement>('a[data-spending-link]')!;

    expect(link.getAttribute('href')).toBe('/spending');
    expect(words(link)).toBe('Spending By month and by dish');
    expect(link.hasAttribute('aria-label')).toBe(false);
    expect(rowLinks().map(row => row.getAttribute('href'))).toEqual(['/orders', '/wallet', '/spending']);
  });

  // The end-to-end helpers reach a page from Me by a part of its row's name (goTo): one row only may say each name.
  for (const name of ['Wallet', 'My orders']) {
    it(`given Me's rows, when named, then "${name}" is in one row's name only, and not in Spending's`, () => {
      const named = rowLinks().filter(row => words(row).toLowerCase().includes(name.toLowerCase()));

      expect(named).toHaveLength(1);
      expect(named[0].hasAttribute('data-spending-link')).toBe(false);
    });
  }

  it('given Me, when shown, then Change password is a button, and the form shows once its dialog opens', () => {
    const section = doc().querySelector('[aria-labelledby="password-title"]')!;

    expect(section.querySelector('h2')!.textContent!.trim()).toBe('Change password');
    expect(section.querySelector('cc-change-password')).toBeNull();

    (section.querySelector('[data-open-change-password]') as HTMLButtonElement).click();
    harness.detectChanges();

    expect(section.querySelector('dialog[open] cc-change-password')).not.toBeNull();
  });

  it('given Me, when shown, then a Where you are signed in section follows Change password', () => {
    const section = doc().querySelector('[data-sessions-section]')!;

    expect(section.querySelector('h2')!.textContent!.trim()).toBe('Where you are signed in');
    expect(section.querySelector('cc-sessions')).not.toBeNull();
    expect(doc().querySelector('[aria-labelledby="password-title"]')!.compareDocumentPosition(section) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('given Me, when choosing Dark, then the theme is dark and Dark is pressed', () => {
    button('Dark').click();
    harness.detectChanges();

    expect(TestBed.inject(ThemeStore).choice()).toBe('dark');
    expect(button('Dark').getAttribute('aria-pressed')).toBe('true');
    expect(button('Device').getAttribute('aria-pressed')).toBe('false');
  });

  it('given a student signed in, when Me is shown, then Sign out is beside the title', () => {
    expect(button('Sign out')).toBeTruthy();
  });

  it('given Me, when shown, then it offers the three languages with English pressed (D57)', () => {
    harness.detectChanges();

    const languages = doc().querySelector('[aria-labelledby="language-title"] [role="group"]')!;
    expect(Array.from(languages.querySelectorAll('button')).map(b => [b.textContent!.trim(), b.getAttribute('aria-pressed')]))
      .toEqual([['Română', 'false'], ['English', 'true'], ['Français', 'false']]);
  });

  describe('the profile (D68)', () => {
    const answer = (overrides = {}) => {
      TestBed.inject(HttpTestingController).expectOne('/api/v1/me/profile').flush(profile(overrides));
      harness.detectChanges();
    };

    it('given the profile, when it loads, then the Account section shows the email and the name to change', async () => {
      expect(doc().body.textContent).toContain('Loading your profile.');

      answer();
      await harness.fixture.whenStable();

      const section = doc().querySelector('[aria-labelledby="profile-title"]')!;
      expect(section.querySelector('h2')!.textContent!.trim()).toBe('Account');
      expect(section.querySelector('[data-profile-email]')!.textContent).toBe('ana.pop@student.example');
      expect((section.querySelector('input[name="name"]') as HTMLInputElement).value).toBe('Ana Pop (SYNTHETIC)');
    });

    it('given the profile fails, when it answers, then the section says so', () => {
      TestBed.inject(HttpTestingController).expectOne('/api/v1/me/profile').flush(null, { status: 500, statusText: 'Error' });
      harness.detectChanges();

      expect(doc().querySelector('[aria-labelledby="profile-title"] [role="alert"]')!.textContent).toContain('Your profile could not be loaded.');
    });

    it('given a stored language, when shown, then the language section says the emails come in it', () => {
      answer({ language: 'ro' });

      expect(doc().querySelector('[data-email-language]')!.textContent).toBe('Your emails come in Română.');
    });

    it('given no stored language, when shown, then it says the emails follow the page until one is chosen', () => {
      answer();

      expect(doc().querySelector('[data-email-language]')!.textContent).toContain('the language of the page you are on');
    });

    it('given the allergens section, when an allergen is checked, then the menu\'s filter has it', () => {
      answer();
      const milk = doc().querySelector('[data-me-allergens] [data-allergen="Milk"] input') as HTMLInputElement;

      milk.click();
      harness.detectChanges();

      expect(TestBed.inject(AllergenFilterStore).avoided()).toEqual(['Milk']);
    });

    it('given Me, when shown, then it offers Download my data and Delete my account', () => {
      answer();

      expect(doc().querySelector('[aria-labelledby="data-title"] [data-download-data]')!.textContent).toContain('Download my data');
      expect(doc().querySelector('[aria-labelledby="delete-title"] [data-open-delete]')!.textContent).toContain('Delete my account');
    });
  });
});
