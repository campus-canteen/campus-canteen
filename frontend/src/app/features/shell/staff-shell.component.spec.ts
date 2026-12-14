import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { StaffShellComponent } from './staff-shell.component';
import { SessionStore } from '../../core/state/session.store';
import { account } from '../../../testing/api-fakes';
import { RAIL_KEY } from '../../core/state/rail.store';
import { REDUCED_MOTION, WIDE_SCREEN } from '../../shared/ui/motion';

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStubComponent {}

describe('StaffShellComponent', () => {
  let harness: RouterTestingHarness;
  const element = () => harness.routeNativeElement!.ownerDocument;
  const rail = () => element().querySelector('#staff-rail') as HTMLElement;
  const railLinks = () => Array.from(rail().querySelectorAll('nav')[0].querySelectorAll('a')) as HTMLAnchorElement[];
  const menuButton = () => element().querySelector('button[aria-controls="staff-rail"]') as HTMLButtonElement;
  const railToggle = () => rail().querySelector('[data-rail-toggle]') as HTMLButtonElement;
  const linkNames = () => railLinks().map(a => a.querySelector('span')!.textContent!.trim());
  const tips = () => Array.from(rail().querySelectorAll('[aria-hidden="true"].absolute')).map(tip => tip.textContent!.trim());
  const column = () => rail().parentElement!;
  const content = () => element().querySelector('#content') as HTMLElement;
  const motionOff = signal(true);
  const wide = signal(false);

  beforeEach(async () => {
    localStorage.clear();
    motionOff.set(true);
    wide.set(false);
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: REDUCED_MOTION, useValue: motionOff }, { provide: WIDE_SCREEN, useValue: wide }, provideRouter([
        { path: 'manage', component: StaffShellComponent, data: { area: 'manage' }, children: [{ path: '', component: PageStubComponent }, { path: 'menus', component: PageStubComponent }] },
        { path: 'counter', component: StaffShellComponent, data: { area: 'counter' }, children: [{ path: '', component: PageStubComponent }] }
      ], withComponentInputBinding())]
    });
    TestBed.inject(SessionStore).signedIn(account({ name: 'Mara Ionescu (SYNTHETIC)', role: 'Manager' }));
    harness = await RouterTestingHarness.create();
  });

  it('given the manager area, when shown, then the rail lists its five pages and the profile and marks the current one', async () => {
    await harness.navigateByUrl('/manage/menus');
    harness.detectChanges();

    expect(railLinks().map(a => a.textContent!.trim())).toEqual(['Today', 'Menus', 'Dishes', 'Forecast', 'Reports', 'Profile']);
    expect(railLinks().filter(a => a.getAttribute('aria-current') === 'page').map(a => a.textContent!.trim())).toEqual(['Menus']);
  });

  it('given a manager signed in, when the rail shows, then its foot names the account and offers Sign out', async () => {
    await harness.navigateByUrl('/manage');
    harness.detectChanges();

    expect(rail().querySelector('cc-account-card')!.textContent).toContain('Mara Ionescu (SYNTHETIC)');
    expect(rail().querySelector('cc-account-card button')!.textContent).toContain('Sign out');
  });

  it('given the rail, when shown, then its foot offers the three languages under the theme (D57)', async () => {
    await harness.navigateByUrl('/counter');
    harness.detectChanges();

    const foot = rail().querySelector('[data-rail-foot]')!;
    expect(foot.querySelector('cc-language-switch')!.previousElementSibling!.textContent!.trim()).toBe('Language');
    expect(Array.from(foot.querySelectorAll('cc-language-switch button')).map(b => b.textContent!.trim())).toEqual(['Română', 'English', 'Français']);
  });

  it('given the counter area, when shown, then the rail has the counter and the profile', async () => {
    await harness.navigateByUrl('/counter');
    harness.detectChanges();

    expect(railLinks().map(a => a.textContent!.trim())).toEqual(['Counter', 'Profile']);
    expect(element().querySelector('header')!.textContent).toContain('Counter staff');
  });

  it('given a narrow screen, when pressing Menu, then the rail slides in and a navigation slides it out', async () => {
    await harness.navigateByUrl('/manage');
    expect(rail().classList).toContain('invisible');

    menuButton().click();
    harness.detectChanges();
    expect(rail().classList).not.toContain('invisible');
    expect(menuButton().getAttribute('aria-expanded')).toBe('true');

    await TestBed.inject(Router).navigateByUrl('/manage/menus');
    harness.detectChanges();
    expect(rail().classList).toContain('invisible');
  });

  it('given the rail open on a narrow screen, when tapping the current page, then it closes though the URL stays', async () => {
    await harness.navigateByUrl('/manage/menus');
    menuButton().click();
    harness.detectChanges();

    railLinks()[1].click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/manage/menus');
    expect(rail().classList).toContain('invisible');
  });

  it('given the rail open on a narrow screen, when pressing Escape, then it closes', async () => {
    await harness.navigateByUrl('/manage');
    menuButton().click();
    harness.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    harness.detectChanges();

    expect(rail().classList).toContain('invisible');
  });

  it('given the rail open on a narrow screen, when shown, then the page behind it is inert, and no longer once it closes', async () => {
    await harness.navigateByUrl('/manage');
    harness.detectChanges();
    expect(content().hasAttribute('inert')).toBe(false);

    menuButton().click();
    harness.detectChanges();
    expect(content().hasAttribute('inert')).toBe(true);

    menuButton().click();
    harness.detectChanges();
    expect(content().hasAttribute('inert')).toBe(false);
  });

  it('given the focus in the open rail, when Escape closes it, then the focus is back on Menu', async () => {
    await harness.navigateByUrl('/manage');
    menuButton().click();
    harness.detectChanges();
    railLinks()[1].focus();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    harness.detectChanges();

    expect(rail().classList).toContain('invisible');
    expect(document.activeElement).toBe(menuButton());
  });

  it('given the rail open, when Escape is pressed inside a dialog, then the rail stays open: that Escape is the dialog’s', async () => {
    await harness.navigateByUrl('/manage');
    menuButton().click();
    harness.detectChanges();
    const dialog = rail().querySelector('dialog') as HTMLElement;

    dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    harness.detectChanges();

    expect(rail().classList).not.toContain('invisible');
  });

  it('given the rail open, when the screen turns wide, then the drawer is closed and the page takes the focus again', async () => {
    await harness.navigateByUrl('/manage');
    menuButton().click();
    harness.detectChanges();

    wide.set(true);
    harness.detectChanges();

    expect(menuButton().getAttribute('aria-expanded')).toBe('false');
    expect(content().hasAttribute('inert')).toBe(false);
  });

  it('given the shell, when shown, then Skip to content is its first link', async () => {
    await harness.navigateByUrl('/manage');
    harness.detectChanges();

    expect(element().querySelector('a')!.textContent).toBe('Skip to content');
  });

  it('given nothing stored, when a wide rail shows, then it is whole with Hide menu at its foot', async () => {
    await harness.navigateByUrl('/manage');
    harness.detectChanges();

    expect(column().className).toContain('lg:grid-cols-[16rem_minmax(0,1fr)]');
    expect(railToggle().textContent!.trim()).toBe('Hide menu');
    expect(railToggle().getAttribute('aria-expanded')).toBe('true');
    expect(railToggle().getAttribute('aria-controls')).toBe('staff-rail');
    expect(rail().querySelector('[data-rail-foot]')!.classList).not.toContain('lg:hidden');
    expect(tips()).toEqual([]);
  });

  it('given the whole rail, when pressing Hide menu, then it folds to the strip of icons, remembered, the current page still marked', async () => {
    await harness.navigateByUrl('/manage/menus');
    harness.detectChanges();
    railToggle().focus();

    railToggle().click();
    harness.detectChanges();

    expect(localStorage.getItem(RAIL_KEY)).toBe('hidden');
    expect(column().className).toContain('lg:grid-cols-[3.5rem_minmax(0,1fr)]');
    expect(railToggle().textContent).toContain('Show menu');
    expect(railToggle().getAttribute('aria-expanded')).toBe('false');
    expect(railToggle().classList).toContain('order-first');
    expect(document.activeElement).toBe(railToggle());
    expect(rail().querySelector('[data-rail-head]')!.classList).not.toContain('lg:block');
    expect(rail().querySelector('[data-rail-foot]')!.classList).toContain('lg:hidden');
    expect(linkNames()).toEqual(['Today', 'Menus', 'Dishes', 'Forecast', 'Reports', 'Profile']);
    expect(railLinks().every(a => a.querySelector('span')!.classList.contains('lg:sr-only'))).toBe(true);
    expect(tips()).toEqual(['Today', 'Menus', 'Dishes', 'Forecast', 'Reports', 'Profile', 'Show menu']);
    expect(railLinks().filter(a => a.getAttribute('aria-current') === 'page').map(a => a.querySelector('span')!.textContent!.trim())).toEqual(['Menus']);
  });

  it('given the strip, when shown, then a tip starts at its icon’s edge and can take the pointer, so moving onto it does not lose it', async () => {
    localStorage.setItem(RAIL_KEY, 'hidden');
    await harness.navigateByUrl('/manage');
    harness.detectChanges();

    const tip = railLinks()[0].querySelector('[aria-hidden="true"].absolute')!;
    expect(tip.classList).toContain('left-full');
    expect(tip.classList).toContain('pl-3');
    expect(tip.classList).not.toContain('pointer-events-none');
    expect(tip.classList).toContain('invisible');
    expect(tip.classList).toContain('group-hover:visible');
    expect(tip.classList).toContain('group-focus-visible:visible');
  });

  it('given the strip’s tips, when Escape is pressed, then they are put away until the focus or the pointer reaches an icon again', async () => {
    localStorage.setItem(RAIL_KEY, 'hidden');
    await harness.navigateByUrl('/manage');
    harness.detectChanges();
    railLinks()[1].focus();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    harness.detectChanges();
    const afterEscape = tips();
    railLinks()[2].focus();
    harness.detectChanges();
    const afterFocus = tips().length;
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    harness.detectChanges();
    railToggle().dispatchEvent(new Event('pointerenter'));
    harness.detectChanges();

    expect(afterEscape).toEqual([]);
    expect(afterFocus).toBe(7);
    expect(tips().length).toBe(7);
  });

  it('given the rail hidden before, when the shell opens, then it is the strip, and Show menu brings the whole rail back', async () => {
    localStorage.setItem(RAIL_KEY, 'hidden');
    await harness.navigateByUrl('/manage');
    harness.detectChanges();
    expect(column().className).toContain('lg:grid-cols-[3.5rem_minmax(0,1fr)]');

    railToggle().click();
    harness.detectChanges();

    expect(column().className).toContain('lg:grid-cols-[16rem_minmax(0,1fr)]');
    expect(railToggle().textContent!.trim()).toBe('Hide menu');
    expect(rail().querySelector('[data-rail-foot]')!.classList).not.toContain('lg:hidden');
    expect(localStorage.getItem(RAIL_KEY)).toBeNull();
  });

  it('given motion allowed, when folding and unfolding, then the texts fade before the column narrows and after it widens', async () => {
    motionOff.set(false);
    await harness.navigateByUrl('/manage');
    harness.detectChanges();
    const foot = () => rail().querySelector('[data-rail-foot]')!.classList;
    vi.useFakeTimers();
    try {
      railToggle().click();
      harness.detectChanges();
      expect(foot()).toContain('lg:opacity-0');
      expect(column().className).toContain('16rem');
      vi.advanceTimersByTime(120);
      harness.detectChanges();
      expect(column().className).toContain('3.5rem');

      railToggle().click();
      harness.detectChanges();
      expect(column().className).toContain('16rem');
      expect(foot()).toContain('lg:opacity-0');
      vi.advanceTimersByTime(400);
      harness.detectChanges();
      expect(foot()).not.toContain('lg:opacity-0');
    } finally {
      vi.useRealTimers();
    }
  });

  it('given the strip on a wide screen, when the drawer opens on a narrow one, then it slides in and its links keep their names', async () => {
    localStorage.setItem(RAIL_KEY, 'hidden');
    await harness.navigateByUrl('/manage');
    menuButton().click();
    harness.detectChanges();

    expect(rail().classList).toContain('translate-x-0');
    expect(element().querySelector('[data-backdrop]')!.classList).toContain('opacity-100');
    expect(railLinks().every(a => !a.querySelector('span')!.classList.contains('sr-only'))).toBe(true);
  });
});
