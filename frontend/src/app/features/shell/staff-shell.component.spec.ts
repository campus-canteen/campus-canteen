import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { StaffShellComponent } from './staff-shell.component';
import { SessionStore } from '../../core/state/session.store';
import { account } from '../../../testing/api-fakes';

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStub {}

describe('StaffShellComponent', () => {
  let harness: RouterTestingHarness;
  const element = () => harness.routeNativeElement!.ownerDocument;
  const rail = () => element().querySelector('#staff-rail') as HTMLElement;
  const railLinks = () => Array.from(rail().querySelectorAll('nav')[0].querySelectorAll('a')) as HTMLAnchorElement[];
  const menuButton = () => element().querySelector('button[aria-controls="staff-rail"]') as HTMLButtonElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([
        { path: 'manage', component: StaffShellComponent, data: { area: 'manage' }, children: [{ path: '', component: PageStub }, { path: 'menus', component: PageStub }] },
        { path: 'counter', component: StaffShellComponent, data: { area: 'counter' }, children: [{ path: '', component: PageStub }] }
      ], withComponentInputBinding())]
    });
    TestBed.inject(SessionStore).signedIn(account({ name: 'Mara Ionescu (SYNTHETIC)', role: 'Manager' }));
    harness = await RouterTestingHarness.create();
  });

  it('given the manager area, when shown, then the rail lists its five pages and marks the current one', async () => {
    await harness.navigateByUrl('/manage/menus');
    harness.detectChanges();

    expect(railLinks().map(a => a.textContent!.trim())).toEqual(['Today', 'Menus', 'Dishes', 'Forecast', 'Reports']);
    expect(railLinks().filter(a => a.getAttribute('aria-current') === 'page').map(a => a.textContent!.trim())).toEqual(['Menus']);
  });

  it('given a manager signed in, when the rail shows, then its foot names the account and offers Sign out', async () => {
    await harness.navigateByUrl('/manage');
    harness.detectChanges();

    expect(rail().querySelector('cc-account-card')!.textContent).toContain('Mara Ionescu (SYNTHETIC)');
    expect(rail().querySelector('cc-account-card button')!.textContent).toContain('Sign out');
  });

  it('given the counter area, when shown, then the rail has the counter only', async () => {
    await harness.navigateByUrl('/counter');
    harness.detectChanges();

    expect(railLinks().map(a => a.textContent!.trim())).toEqual(['Counter']);
    expect(element().querySelector('header')!.textContent).toContain('Counter staff');
  });

  it('given a narrow screen, when pressing Menu, then the rail opens and a navigation closes it', async () => {
    await harness.navigateByUrl('/manage');
    expect(rail().classList).toContain('hidden');

    menuButton().click();
    harness.detectChanges();
    expect(rail().classList).not.toContain('hidden');
    expect(menuButton().getAttribute('aria-expanded')).toBe('true');

    await TestBed.inject(Router).navigateByUrl('/manage/menus');
    harness.detectChanges();
    expect(rail().classList).toContain('hidden');
  });

  it('given the rail open on a narrow screen, when tapping the current page, then it closes though the URL stays', async () => {
    await harness.navigateByUrl('/manage/menus');
    menuButton().click();
    harness.detectChanges();

    railLinks()[1].click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/manage/menus');
    expect(rail().classList).toContain('hidden');
  });

  it('given the rail open on a narrow screen, when pressing Escape, then it closes', async () => {
    await harness.navigateByUrl('/manage');
    menuButton().click();
    harness.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    harness.detectChanges();

    expect(rail().classList).toContain('hidden');
  });
});
