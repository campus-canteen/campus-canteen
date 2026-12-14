import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CartStore } from '../../core/state/cart.store';
import { account, dish, profile } from '../../../testing/api-fakes';
import { SessionStore } from '../../core/state/session.store';
import { loadCart } from '../../../testing/cart';
import { LANGUAGE_KEY, RELOAD, useLanguage } from '../../core/state/language.store';
import { LanguageSwitchComponent } from './language-switch.component';

describe('LanguageSwitchComponent', () => {
  let reloads: number;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    reloads = 0;
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: RELOAD, useValue: () => reloads++ }] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    useLanguage('en');
    http.verify();
  });

  function show() {
    const fixture = TestBed.createComponent(LanguageSwitchComponent);
    fixture.detectChanges();
    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('button'));
    return { fixture, buttons };
  }

  it('given the app in English, when shown, then the three languages are named in their own words and marked so', () => {
    const { buttons } = show();

    expect(buttons.map(button => button.textContent?.trim())).toEqual(['Română', 'English', 'Français']);
    expect(buttons.map(button => button.lang)).toEqual(['ro', 'en', 'fr']);
  });

  it('given the three languages, when shown, then each name has its flag before it, hidden from screen readers', () => {
    const { buttons } = show();

    const flags = buttons.map(button => button.querySelector('img[data-flag]') as HTMLImageElement);
    expect(flags.map(flag => flag.getAttribute('src'))).toEqual(['/flags/ro.svg', '/flags/en.svg', '/flags/fr.svg']);
    expect(flags.every(flag => flag.alt === '' && flag.getAttribute('aria-hidden') === 'true')).toBe(true);
    expect(buttons.every(button => button.firstElementChild?.matches('img[data-flag]'))).toBe(true);
  });

  it('given the app in French, when shown, then only Français is pressed', () => {
    useLanguage('fr');

    const { buttons } = show();

    expect(buttons.map(button => button.getAttribute('aria-pressed'))).toEqual(['false', 'false', 'true']);
  });

  it('given the group, when read by a screen reader, then it is named Language', () => {
    const { fixture } = show();

    expect(fixture.nativeElement.querySelector('[role="group"]').getAttribute('aria-label')).toBe('Language');
  });

  it('given English, when pressing Română, then Romanian is stored and the page reloads', () => {
    const { buttons } = show();

    buttons[0].click();

    expect(localStorage.getItem(LANGUAGE_KEY)).toBe('ro');
    expect(reloads).toBe(1);
  });

  it('given a cart change waiting to be saved, when pressing Română, then the cart is saved first and the page reloads after (D60)', () => {
    const cart = TestBed.inject(CartStore);
    loadCart(cart, http, '2026-11-03');
    cart.add(dish({ id: 'soup' }));
    const { buttons } = show();

    buttons[0].click();
    expect(reloads).toBe(0);
    const save = http.expectOne({ method: 'PUT', url: '/api/v1/cart' });
    save.flush(null);

    expect(save.request.body.lines).toEqual([{ menuItemId: 'soup', quantity: 1 }]);
    expect(reloads).toBe(1);
  });

  it('given English, when pressing English, then nothing reloads', () => {
    const { buttons } = show();

    buttons[1].click();

    expect(reloads).toBe(0);
  });
  describe('signed in (D68)', () => {
    it('given a signed-in account, when another language is chosen, then it is saved to the account before the reload', () => {
      TestBed.inject(SessionStore).signedIn(account());
      const { fixture, buttons } = show();
      const saved: string[] = [];
      fixture.componentInstance.saved.subscribe(answer => saved.push(answer.language ?? ''));

      buttons[0].click();
      expect(reloads).toBe(0);
      const request = http.expectOne('/api/v1/me/profile');
      expect(request.request.method).toBe('PUT');
      expect(request.request.body).toEqual({ language: 'ro' });
      request.flush(profile({ language: 'ro' }));

      expect(saved).toEqual(['ro']);
      expect(localStorage.getItem(LANGUAGE_KEY)).toBe('ro');
      expect(reloads).toBe(1);
    });

    it('given the save refused, when another language is chosen, then the page still switches', () => {
      TestBed.inject(SessionStore).signedIn(account());
      const { buttons } = show();

      buttons[2].click();
      http.expectOne('/api/v1/me/profile').flush(null, { status: 500, statusText: 'Error' });

      expect(reloads).toBe(1);
    });

    it('given a signed-in account, when the language shown is pressed, then it is saved to the account without a reload', () => {
      TestBed.inject(SessionStore).signedIn(account());
      const { buttons } = show();

      buttons[1].click();
      http.expectOne('/api/v1/me/profile').flush(profile({ language: 'en' }));

      expect(reloads).toBe(0);
    });

    it('given nobody signed in, when another language is chosen, then nothing is sent and the page switches', () => {
      const { buttons } = show();

      buttons[0].click();

      expect(reloads).toBe(1);
    });
  });
});
