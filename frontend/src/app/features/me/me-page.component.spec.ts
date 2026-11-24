import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MePageComponent } from './me-page.component';
import { ThemeStore } from '../../core/state/theme.store';

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStub {}

// Me holds the theme switch and the temporary area switch (until B3); both are tested through it.
describe('MePageComponent', () => {
  let harness: RouterTestingHarness;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const button = (label: string) => (Array.from(doc().querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim() === label)!;
  const areaLinks = () => Array.from(doc().querySelectorAll('nav[aria-label="Areas"] a')) as HTMLAnchorElement[];

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'me', component: MePageComponent }, { path: 'orders', component: PageStub }, { path: 'manage', component: PageStub }])]
    });
    harness = await RouterTestingHarness.create('/me');
  });

  afterEach(() => {
    TestBed.inject(ThemeStore).choice.set('system');
    TestBed.tick();
  });

  it('given Me, when shown, then it links to My orders', () => {
    expect(doc().querySelector('a[href="/orders"]')!.textContent).toContain('My orders');
  });

  it('given Me, when choosing Dark, then the theme is dark and Dark is pressed', () => {
    button('Dark').click();
    harness.detectChanges();

    expect(TestBed.inject(ThemeStore).choice()).toBe('dark');
    expect(button('Dark').getAttribute('aria-pressed')).toBe('true');
    expect(button('Device').getAttribute('aria-pressed')).toBe('false');
  });

  it('given Me in the student area, when shown, then the area switch marks Student and links to every area', () => {
    expect(areaLinks().map(a => a.getAttribute('href'))).toEqual(['/', '/manage', '/counter', '/admin']);
    expect(areaLinks().filter(a => a.getAttribute('aria-current') === 'true').map(a => a.textContent!.trim())).toEqual(['Student']);
  });

  it('given the area switch, when choosing Manager, then it goes to the manager area', async () => {
    areaLinks()[1].click();
    await harness.fixture.whenStable();

    expect(doc().querySelector('cc-page-stub')).not.toBeNull();
  });
});
