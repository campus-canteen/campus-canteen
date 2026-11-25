import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MenuEditorComponent } from './menu-editor.component';
import { DailyMenu, UpdateDailyMenuRequest } from '../../core/models/api.models';
import { pickupWindows } from '../../core/time/canteen-time';
import { entry, menu, problem, product, settings, slot } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';
const PIE = '0195d000-0000-7000-8000-000000000003';
const GONE = '0195d000-0000-7000-8000-000000000009';
const MENU = '0195a000-0000-7000-8000-0000000000aa';

// Editing a published menu in its card: portions and places with their minimums (what is ordered or booked), removes
// disabled with a reason when something is ordered, dishes and default windows added, the full PUT body, Save only
// when something changed, each refusal shown in the card with the editor still open (R14), Cancel without a request.
describe('MenuEditorComponent', () => {
  let fixture: ComponentFixture<MenuEditorComponent>;
  let http: HttpTestingController;
  const products = [
    product({ id: SOUP, name: 'Tomato soup', category: 'Soup' }),
    product({ id: PASTA, name: 'Pasta', category: 'Main' }),
    product({ id: PIE, name: 'Apple pie', category: 'Dessert' })
  ];
  // Pasta has 3 ordered (12 of 15 left) and the 12:15 window 3 booked; the soup has none; a deactivated dish is on it too.
  const published: DailyMenu = {
    ...menu('2026-11-04',
      [entry(PASTA, { portionsTotal: 15, portionsLeft: 12 }), entry(SOUP, { portionsTotal: 10, portionsLeft: 10 }), entry(GONE, { portionsTotal: 5, portionsLeft: 5 })],
      [slot('12:00', { capacity: 20, booked: 0 }), slot('12:15', { capacity: 20, booked: 3 })]),
    id: MENU
  };
  const element = () => fixture.nativeElement as HTMLElement;
  const editor = () => fixture.componentInstance;
  const byLabel = <T extends HTMLElement>(label: string) => element().querySelector(`[aria-label="${label}"]`) as T;
  const buttonNamed = (text: string) => Array.from(element().querySelectorAll('button')).find(b => b.textContent!.trim() === text) as HTMLButtonElement;
  const words = (node: Element) => node.textContent!.replace(/\s+/g, ' ').trim();
  const type = async (label: string, value: string) => {
    const field = byLabel<HTMLInputElement>(label);
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const choose = async (name: string, value: string) => {
    const select = element().querySelector(`select[name="${name}"]`) as HTMLSelectElement;
    select.value = value;
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  };
  const save = async () => {
    buttonNamed('Save changes').click();
    await fixture.whenStable();
    return http.expectOne(r => r.url === `/api/v1/daily-menus/${MENU}` && r.method === 'PUT');
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(MenuEditorComponent);
    fixture.componentRef.setInput('menu', published);
    fixture.componentRef.setInput('label', 'Wed 4 Nov');
    fixture.componentRef.setInput('products', products);
    fixture.componentRef.setInput('defaultWindows', pickupWindows(settings()));
    fixture.componentRef.setInput('defaultPortions', 25);
    fixture.componentRef.setInput('defaultCapacity', 8);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  it('given a menu, when opened, then each dish has its portions with what is ordered as the minimum, a deactivated dish last', () => {
    expect(Array.from(element().querySelectorAll('[data-dish-row]')).map(row => Array.from(row.children).map(words).filter(Boolean).join(' '))).toEqual([
      'Tomato soup Remove', 'Pasta 3 ordered Remove', 'A deactivated dish Remove'
    ]);
    expect(byLabel<HTMLInputElement>('Portions of Pasta').min).toBe('3');
    expect(byLabel<HTMLInputElement>('Portions of Tomato soup').min).toBe('1');
    expect(Number(byLabel<HTMLInputElement>('Portions of Pasta').value)).toBe(15);
  });

  it('given a dish or window with orders, when shown, then its Remove is disabled and the others are not', () => {
    expect(byLabel<HTMLButtonElement>('Remove Pasta').disabled).toBe(true);
    expect(byLabel<HTMLButtonElement>('Remove Tomato soup').disabled).toBe(false);
    expect(byLabel<HTMLButtonElement>('Remove the window at 12:15').disabled).toBe(true);
    expect(byLabel<HTMLButtonElement>('Remove the window at 12:00').disabled).toBe(false);
    expect(byLabel<HTMLInputElement>('Places at 12:15').min).toBe('3');
  });

  it('given nothing changed, when shown, then Save is disabled; a change enables it and undoing it disables it again', async () => {
    expect(buttonNamed('Save changes').disabled).toBe(true);

    await type('Portions of Pasta', '18');
    expect(buttonNamed('Save changes').disabled).toBe(false);

    await type('Portions of Pasta', '15');
    expect(buttonNamed('Save changes').disabled).toBe(true);
  });

  it('given every window removed but the booked one, when the last free one goes too, then Save stays enabled; with no dish left it is disabled', async () => {
    byLabel<HTMLButtonElement>('Remove the window at 12:00').click();
    await fixture.whenStable();
    expect(buttonNamed('Save changes').disabled).toBe(false);

    editor().dishes.set([]);
    await fixture.whenStable();
    expect(buttonNamed('Save changes').disabled).toBe(true);
  });

  it('given the active dishes, when adding, then only those not on the menu are offered and the new one gets the publish form\'s portions', async () => {
    const options = Array.from(element().querySelectorAll('select[name="new-dish"] option')).map(words);
    expect(options).toEqual(['Choose a dish', 'Apple pie']);
    expect(buttonNamed('Add dish').disabled).toBe(true);

    await choose('new-dish', PIE);
    buttonNamed('Add dish').click();
    await fixture.whenStable();

    expect(Number(byLabel<HTMLInputElement>('Portions of Apple pie').value)).toBe(25);
    expect(element().querySelector('select[name="new-dish"]')).toBeNull();
  });

  it('given the default windows, when adding one, then those on the menu are not offered and the new one gets the publish form\'s places, in time order', async () => {
    const options = Array.from(element().querySelectorAll('select[name="new-window"] option')).map(words);
    expect(options.length).toBe(11);
    expect(options[1]).toBe('12:30 to 12:45');

    await choose('new-window', '12:30:00');
    buttonNamed('Add window').click();
    await fixture.whenStable();

    expect(Array.from(element().querySelectorAll('[data-window-row]')).map(row => words(row).slice(0, 5))).toEqual(['12:00', '12:15', '12:30']);
    expect(Number(byLabel<HTMLInputElement>('Places at 12:30').value)).toBe(8);
  });

  it('given changes, when saved, then it sends every kept dish and window with the new ones and emits the saved menu', async () => {
    const saved: DailyMenu[] = [];
    editor().saved.subscribe(item => saved.push(item));
    await type('Portions of Pasta', '20');
    byLabel<HTMLButtonElement>('Remove Tomato soup').click();
    await choose('new-dish', PIE);
    buttonNamed('Add dish').click();
    await choose('new-window', '12:30:00');
    buttonNamed('Add window').click();
    await fixture.whenStable();

    const request = await save();
    expect(buttonNamed('Save changes').disabled).toBe(true);
    request.flush(published);
    await fixture.whenStable();

    expect(request.request.body as UpdateDailyMenuRequest).toEqual({
      entries: [{ menuItemId: PASTA, portionsTotal: 20 }, { menuItemId: GONE, portionsTotal: 5 }, { menuItemId: PIE, portionsTotal: 25 }],
      slots: [
        { start: '12:00:00', end: '12:15:00', capacity: 20 },
        { start: '12:15:00', end: '12:30:00', capacity: 20 },
        { start: '12:30:00', end: '12:45:00', capacity: 8 }
      ]
    });
    expect(saved).toEqual([published]);
  });

  it.each([
    ['DailyMenu.BelowReserved', 422, 'Portions or places cannot go below what students have already ordered.'],
    ['DailyMenu.InUse', 409, 'Students have ordered from this menu'],
    ['DailyMenu.Locked', 422, 'This menu’s day has closed for orders'],
    ['DailyMenu.EmptySlots', 400, 'Keep at least one pickup window.'],
    ['DailyMenu.DuplicateItem', 400, 'A dish can be on the menu only once.'],
    ['DailyMenu.DuplicateSlot', 400, 'Two pickup windows cannot start at the same time.'],
    ['DailyMenu.UnknownMenuItem', 422, 'One of the dishes no longer exists.'],
    ['DailyMenu.InvalidPortions', 400, 'Portions per dish must be at least 1.'],
    ['PickupSlot.InvalidCapacity', 400, 'Pickup capacity must be at least 1.'],
    ['Concurrency.Conflict', 409, 'Someone else changed this at the same moment.']
  ])('given the API refuses with %s, when saving, then its message shows in the editor, which stays open', async (code, status, message) => {
    const saved: DailyMenu[] = [];
    editor().saved.subscribe(item => saved.push(item));
    await type('Portions of Pasta', '2');

    const refused = problem(code, status);
    (await save()).flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(element().querySelector('[role="alert"]')!.textContent).toContain(message);
    expect(saved).toEqual([]);
    expect(buttonNamed('Save changes').disabled).toBe(false);
  });

  it('given a window\'s places changed, when saved, then Save is enabled and the body carries the new capacity', async () => {
    await type('Places at 12:00', '25');
    expect(buttonNamed('Save changes').disabled).toBe(false);

    const request = await save();
    request.flush(published);
    await fixture.whenStable();

    expect((request.request.body as UpdateDailyMenuRequest).slots[0]).toEqual({ start: '12:00:00', end: '12:15:00', capacity: 25 });
    expect((request.request.body as UpdateDailyMenuRequest).slots[1].capacity).toBe(20);
  });

  it('given changes, when cancelled, then it emits cancelled and sends nothing', async () => {
    let cancelled = 0;
    editor().cancelled.subscribe(() => cancelled++);
    await type('Portions of Pasta', '30');

    buttonNamed('Cancel').click();

    expect(cancelled).toBe(1);
  });
});
