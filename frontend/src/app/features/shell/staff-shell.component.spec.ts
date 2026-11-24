import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { StaffShellComponent } from './staff-shell.component';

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
      providers: [provideRouter([
        { path: 'manage', component: StaffShellComponent, data: { area: 'manage' }, children: [{ path: '', component: PageStub }, { path: 'menus', component: PageStub }] },
        { path: 'counter', component: StaffShellComponent, data: { area: 'counter' }, children: [{ path: '', component: PageStub }] }
      ], withComponentInputBinding())]
    });
    harness = await RouterTestingHarness.create();
  });

  it('given the manager area, when shown, then the rail lists its five pages and marks the current one', async () => {
    await harness.navigateByUrl('/manage/menus');
    harness.detectChanges();

    expect(railLinks().map(a => a.textContent!.trim())).toEqual(['Today', 'Menus', 'Dishes', 'Forecast', 'Reports']);
    expect(railLinks().filter(a => a.getAttribute('aria-current') === 'page').map(a => a.textContent!.trim())).toEqual(['Menus']);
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

  it('given the rail open on a narrow screen, when pressing Escape, then it closes', async () => {
    await harness.navigateByUrl('/manage');
    menuButton().click();
    harness.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    harness.detectChanges();

    expect(rail().classList).toContain('hidden');
  });
});
