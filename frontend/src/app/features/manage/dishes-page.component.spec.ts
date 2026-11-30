import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DishesPageComponent, dishFieldOf } from './dishes-page.component';
import { Product } from '../../core/models/api.models';
import { SAVE_FILE } from '../../core/export/csv';
import { problem, product } from '../../../testing/api-fakes';
import { SavedFile, cellWords, csvLines, recordSaves, words } from '../../../testing/dom';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';
const CAKE = '0195d000-0000-7000-8000-000000000003';
const ITEMS = '/api/v1/menu-items';

// The dish list (UC-1 to UC-5): every dish as a table row (D51, UI4), add, edit in an expanded row, deactivate and
// reactivate, delete with a second click (R13), and the export of what the table shows.
describe('DishesPageComponent', () => {
  let fixture: ComponentFixture<DishesPageComponent>;
  let http: HttpTestingController;
  const soup = product({ id: SOUP, name: 'Tomato soup', category: 'Soup', price: 12.5 });
  const pasta = product({ id: PASTA, name: 'Pasta', category: 'Main', price: 22 });
  const cake = product({ id: CAKE, name: 'Apple cake', category: 'Dessert', price: 9, isActive: false });
  const page = () => fixture.nativeElement as HTMLElement;
  const text = () => page().textContent ?? '';
  const button = (name: string) => Array.from(page().querySelectorAll('button'))
    .find(b => (b.getAttribute('aria-label') ?? b.textContent!.trim()) === name) as HTMLButtonElement;
  const rows = () => Array.from(page().querySelectorAll('tbody tr')).map(words);
  const status = () => page().querySelector('[role="status"]')?.textContent ?? '';
  const alert = () => page().querySelector('[role="alert"]')?.textContent ?? '';
  const fieldMessage = (form: Element, label: string) => Array.from(form.querySelectorAll('cc-field'))
    .find(field => field.querySelector('span')!.textContent!.trim() === label)!.querySelector('p')?.textContent ?? '';
  const addForm = () => page().querySelector('section form') as HTMLFormElement;
  const editForm = () => page().querySelector('tbody form') as HTMLFormElement;
  const load = async (dishes: Product[] = [soup, pasta, cake]) => {
    const request = http.expectOne(ITEMS);
    expect(request.request.params.has('isActive')).toBe(false);
    request.flush({ items: dishes });
    await fixture.whenStable();
  };
  const fail = (code: string, status: number) => problem(code, status);
  let saved: SavedFile[];

  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: SAVE_FILE, useValue: recordSaves(saved) }] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(DishesPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given nothing loaded yet, when opened, then it says the dishes are loading', async () => {
    expect(text()).toContain('Loading the dishes.');
    await load();
  });

  it('given every dish, when loaded, then active ones come first by name, each with category, price and status', async () => {
    await load();

    expect(rows()).toEqual([
      'Pasta Main 22.00 RON Active Edit Deactivate Delete',
      'Tomato soup Soup 12.50 RON Active Edit Deactivate Delete',
      'Apple cake Dessert 9.00 RON Deactivated Edit Reactivate Delete'
    ]);
    expect(text()).toContain('(2 active of 3)');
  });

  it('given dishes, when loaded, then the table names its columns, the actions for a screen reader only', async () => {
    await load();

    expect(cellWords(page().querySelector('table[data-dishes] thead tr')!, 'th')).toEqual(['Dish', 'Category', 'Price', 'Status', 'Actions']);
  });

  it('given a search, when Export CSV is clicked, then it saves the rows the table shows, in its order, in a file without a date', async () => {
    await load();
    fixture.componentInstance.search.set('ma');
    fixture.detectChanges();

    button('Export CSV').click();

    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-dishes.csv']);
    expect(await csvLines(saved[0])).toEqual([
      'Dish,Category,Price (RON),Status',
      'Pasta,Main,22,Active',
      'Tomato soup,Soup,12.5,Active',
      ''
    ]);
  });

  it('given no dishes, when loaded, then it says how to add the first', async () => {
    await load([]);

    expect(text()).toContain('No dishes yet.');
  });

  it('given a search, when typed, then only matching dishes stay, and none matching says so', async () => {
    await load();

    fixture.componentInstance.search.set('dess');
    fixture.detectChanges();
    expect(rows().length).toBe(1);

    fixture.componentInstance.search.set('zzz');
    fixture.detectChanges();
    expect(text()).toContain('No dish matches “zzz”.');
  });

  it('given the list fails, when opened, then the API\'s message shows', async () => {
    http.expectOne(ITEMS).flush(fail('Auth.Forbidden', 403).body, fail('Auth.Forbidden', 403).init);
    await fixture.whenStable();

    expect(alert()).toContain('Your account cannot do this.');
  });

  describe('adding', () => {
    beforeEach(async () => { await load(); });

    const fill = (name: string, category: string, price: number | null) => {
      fixture.componentInstance.newName.set(name);
      fixture.componentInstance.newCategory.set(category);
      fixture.componentInstance.newPrice.set(price);
      fixture.detectChanges();
    };

    it('given a field missing, when shown, then Add dish is disabled', () => {
      fill('Pasta', 'Main', null);

      expect(button('Add dish').disabled).toBe(true);
    });

    it('given a name, category and price, when added, then it posts them trimmed and lists the dish', async () => {
      fill('  Goulash ', ' Main ', 24);

      button('Add dish').click();
      const request = http.expectOne(ITEMS);
      request.flush(product({ id: '0195d000-0000-7000-8000-000000000004', name: 'Goulash', category: 'Main', price: 24 }));
      await fixture.whenStable();

      expect(request.request.method).toBe('POST');
      expect(request.request.body).toEqual({ name: 'Goulash', category: 'Main', price: 24 });
      expect(status()).toContain('Goulash added. Put it on a menu in Menus.');
      expect(rows()[0]).toContain('Goulash');
      expect(fixture.componentInstance.newName()).toBe('');
    });

    it('given a duplicate name, when added, then the message shows under Name', async () => {
      fill('Pasta', 'Main', 20);

      button('Add dish').click();
      http.expectOne(ITEMS).flush(fail('MenuItem.DuplicateName', 409).body, fail('MenuItem.DuplicateName', 409).init);
      await fixture.whenStable();

      expect(fieldMessage(addForm(), 'Name')).toBe('A dish with this name already exists.');
      expect(alert()).toBe('');
    });

    it('given a refusal of no field, when added, then it shows in the banner', async () => {
      fill('Pasta', 'Main', 20);

      button('Add dish').click();
      http.expectOne(ITEMS).flush(fail('Auth.Forbidden', 403).body, fail('Auth.Forbidden', 403).init);
      await fixture.whenStable();

      expect(alert()).toContain('Your account cannot do this.');
    });
  });

  describe('changing', () => {
    beforeEach(async () => { await load(); });

    it('given Edit, when saved, then it PUTs the new values and the row shows them', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();
      const expanded = page().querySelector('tr[data-dish-editor] td') as HTMLTableCellElement;
      expect(expanded.colSpan).toBe(5);
      expect(expanded.querySelector('form')!.getAttribute('aria-label')).toBe('Edit Pasta');
      fixture.componentInstance.editPrice.set(23.5);
      fixture.detectChanges();

      (editForm().querySelector('button[type="submit"]') as HTMLButtonElement).click();
      const request = http.expectOne(`${ITEMS}/${PASTA}`);
      request.flush({ ...pasta, price: 23.5 });
      await fixture.whenStable();

      expect(request.request.method).toBe('PUT');
      expect(request.request.body).toEqual({ name: 'Pasta', category: 'Main', price: 23.5 });
      expect(status()).toContain('Pasta saved.');
      expect(rows()[0]).toContain('23.50 RON');
      expect(editForm()).toBeNull();
    });

    it('given Edit, when Cancel is pressed, then the row shows again unchanged', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();

      button('Cancel').click();
      fixture.detectChanges();

      expect(editForm()).toBeNull();
      expect(rows()[0]).toContain('22.00 RON');
    });

    it('given an invalid price, when saved, then the API\'s message shows under Price', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();

      (editForm().querySelector('button[type="submit"]') as HTMLButtonElement).click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(fail('MenuItem.InvalidPrice', 400).body, fail('MenuItem.InvalidPrice', 400).init);
      await fixture.whenStable();

      expect(fieldMessage(editForm(), 'Price (RON)')).toBe('Enter a price greater than zero.');
    });

    it('given a dish deleted elsewhere, when saved, then it says so and loads the list again', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();

      (editForm().querySelector('button[type="submit"]') as HTMLButtonElement).click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(fail('MenuItem.NotFound', 404).body, fail('MenuItem.NotFound', 404).init);
      await load([soup, cake]);

      expect(alert()).toContain('This dish no longer exists.');
      expect(rows().length).toBe(2);
    });

    it('given an active dish, when deactivated, then it sends isActive false with its values and the row says Deactivated', async () => {
      button('Deactivate Pasta').click();
      const request = http.expectOne(`${ITEMS}/${PASTA}`);
      request.flush({ ...pasta, isActive: false });
      await fixture.whenStable();

      expect(request.request.body).toEqual({ name: 'Pasta', category: 'Main', price: 22, isActive: false });
      expect(status()).toContain('Pasta is deactivated');
      expect(rows()[2]).toContain('Pasta Main 22.00 RON Deactivated');
    });

    it('given an inactive dish, when reactivated, then it sends isActive true', async () => {
      button('Reactivate Apple cake').click();
      const request = http.expectOne(`${ITEMS}/${CAKE}`);
      request.flush({ ...cake, isActive: true });
      await fixture.whenStable();

      expect(request.request.body.isActive).toBe(true);
      expect(status()).toContain('Apple cake is active again');
    });

    it('given the API refuses a deactivation, when pressed, then its message shows in the banner', async () => {
      button('Deactivate Pasta').click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(fail('Concurrency.Conflict', 409).body, fail('Concurrency.Conflict', 409).init);
      await fixture.whenStable();

      expect(alert()).toContain('Someone else changed this at the same moment.');
    });

    it('given Delete, when pressed once, then it asks again and sends nothing', () => {
      button('Delete Pasta').click();
      fixture.detectChanges();

      expect(text()).toContain('Delete for good?');
      button('Keep').click();
      fixture.detectChanges();
      expect(text()).not.toContain('Delete for good?');
    });

    it('given Delete confirmed, when the API agrees, then the dish leaves the list', async () => {
      button('Delete Pasta').click();
      fixture.detectChanges();

      button('Delete Pasta for good').click();
      const request = http.expectOne(`${ITEMS}/${PASTA}`);
      request.flush(null, { status: 204, statusText: 'No Content' });
      await fixture.whenStable();

      expect(request.request.method).toBe('DELETE');
      expect(status()).toContain('Pasta deleted.');
      expect(rows().length).toBe(2);
    });

    it('given a dish on a menu, when its delete is confirmed, then the API\'s refusal says to deactivate it (R13)', async () => {
      button('Delete Pasta').click();
      fixture.detectChanges();

      button('Delete Pasta for good').click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(fail('MenuItem.InUse', 409).body, fail('MenuItem.InUse', 409).init);
      await fixture.whenStable();

      expect(alert()).toContain('This dish is on a published menu, so it cannot be deleted. Deactivate it instead.');
      expect(rows().length).toBe(3);
    });

    it('given a dish already deleted, when its delete is confirmed, then the list loads again', async () => {
      button('Delete Pasta').click();
      fixture.detectChanges();

      button('Delete Pasta for good').click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(fail('MenuItem.NotFound', 404).body, fail('MenuItem.NotFound', 404).init);
      await load([soup, cake]);

      expect(rows().length).toBe(2);
    });
  });
});

describe('dishFieldOf', () => {
  for (const [code, field] of [['MenuItem.NameRequired', 'name'], ['MenuItem.DuplicateName', 'name'], ['MenuItem.InvalidPrice', 'price'], ['MenuItem.InUse', null]] as const) {
    it(`given ${code}, when placed, then it goes to ${field ?? 'the banner'}`, () => {
      expect(dishFieldOf(code)).toBe(field);
    });
  }
});
