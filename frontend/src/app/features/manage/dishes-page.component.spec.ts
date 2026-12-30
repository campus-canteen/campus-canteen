import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { DishesPageComponent, dishFieldOf } from './dishes-page.component';
import { Product } from '../../core/models/api.models';
import { SAVE_FILE } from '../../core/export/csv';
import { problem, product, settings } from '../../../testing/api-fakes';
import { SavedFile, cellWords, csvLines, recordSaves, words } from '../../../testing/dom';
import { answerRecentLikes, drainRecentLikes, ratedDish } from '../../../testing/recent-likes';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';
const CAKE = '0195d000-0000-7000-8000-000000000003';
const ITEMS = '/api/v1/menu-items';

// The dish list (UC-1 to UC-5): every dish as a table row (D51, UI4), add, edit in an expanded row, deactivate and
// reactivate, delete with a second click (R13), and the export of what the table shows; a dish's description and
// allergens (D49, R21, R22, AL2) in both forms, the table and the export.
describe('DishesPageComponent', () => {
  let fixture: ComponentFixture<DishesPageComponent>;
  let http: HttpTestingController;
  const soup = product({ id: SOUP, name: 'Tomato soup', category: 'Soup', price: 12.5 });
  const pasta = product({ id: PASTA, name: 'Pasta', category: 'Main', price: 22, description: 'Penne in tomato sauce (SYNTHETIC)', allergens: ['Gluten', 'Milk'] });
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
  const addForm = () => page().querySelector('dialog form') as HTMLFormElement;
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

  afterEach(() => {
    drainRecentLikes(http);
    http.verify();
  });

  it('given nothing loaded yet, when opened, then it says the dishes are loading', async () => {
    expect(text()).toContain('Loading the dishes.');
    await load();
  });

  it('given the dishes still loading, when the page is left, then their request is cancelled (MIN-04)', () => {
    const request = http.expectOne(ITEMS);

    fixture.destroy();

    expect(request.cancelled).toBe(true);
  });

  it('given every dish, when loaded, then active ones come first by name, each with category, price and status', async () => {
    await load();

    expect(rows()).toEqual([
      'Pasta Penne in tomato sauce (SYNTHETIC) Main Gluten, Milk 22.00\u00a0RON – Not rated Active Edit Deactivate Delete',
      'Tomato soup Soup No allergens listed 12.50\u00a0RON – Not rated Active Edit Deactivate Delete',
      'Apple cake Dessert No allergens listed 9.00\u00a0RON – Not rated Deactivated Edit Reactivate Delete'
    ]);
    expect(text()).toContain('(2 active of 3)');
  });

  describe('the last 30 days\' liked share (Sprint 8 item 4)', () => {
    const liked = (id: string) => page().querySelector(`tr[data-dish="${id}"] [data-liked]`)!;

    it('given the canteen\'s today, when opened, then route 30 is asked for the 30 days ending today', async () => {
      const request = answerRecentLikes(http, [], { today: '2026-11-16' });
      await load();

      expect(request.params.get('from')).toBe('2026-10-18');
      expect(request.params.get('to')).toBe('2026-11-16');
    });

    it('given a rated dish and one on no menu lately, when loaded, then the first shows its share and count, the second the dash', async () => {
      answerRecentLikes(http, [ratedDish(SOUP, 0.84, 25)]);
      await load();

      expect(liked(SOUP).textContent!.trim()).toBe('84\u00a0% of 25\u00a0ratings');
      expect(words(liked(PASTA))).toBe('– Not rated');
    });

    it('given route 30 fails, when it answers, then the table shows every dish with dashes and no message', async () => {
      await load();

      http.expectOne('/api/v1/canteen/settings').flush(settings());
      http.expectOne(request => request.url === '/api/v1/reports/period').flush(null, { status: 500, statusText: 'Server Error' });
      fixture.detectChanges();

      expect(rows()).toHaveLength(3);
      expect(words(liked(SOUP))).toBe('– Not rated');
      expect(alert()).toBe('');
    });
  });

  it('given dishes, when loaded, then the table names its columns, the actions for a screen reader only', async () => {
    await load();

    expect(cellWords(page().querySelector('table[data-dishes] thead tr')!, 'th')).toEqual(['Dish', 'Category', 'Allergens', 'Price', 'Liked (30 days)', 'Status', 'Actions']);
  });

  it('given a dish with allergens and one without, when loaded, then the first lists them in words and the second says none are listed, muted', async () => {
    await load();

    const cells = Array.from(page().querySelectorAll('[data-dish-allergens]')) as HTMLElement[];
    expect(cells.map(cell => cell.textContent!.trim())).toEqual(['Gluten, Milk', 'No allergens listed', 'No allergens listed']);
    expect(cells[0].classList.contains('text-fg-muted')).toBe(false);
    expect(cells[1].classList.contains('text-fg-muted')).toBe(true);
  });

  it('given a dish with a description, when loaded, then it shows under the name, whole in its title; a dish without has none', async () => {
    await load();

    const descriptions = Array.from(page().querySelectorAll('[data-dish-description]')) as HTMLElement[];
    expect(descriptions.map(item => item.textContent!.trim())).toEqual(['Penne in tomato sauce (SYNTHETIC)']);
    expect(descriptions[0].title).toBe('Penne in tomato sauce (SYNTHETIC)');
  });

  it('given a search, when Export CSV is clicked, then it saves the rows the table shows, in its order, in a file without a date', async () => {
    await load();
    fixture.componentInstance.search.set('ma');
    fixture.detectChanges();

    button('Export CSV').click();

    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-dishes.csv']);
    expect(await csvLines(saved[0])).toEqual([
      'Dish,Category,Price (RON),Description,Allergens,Status',
      'Pasta,Main,22,Penne in tomato sauce (SYNTHETIC),Gluten; Milk,Active',
      'Tomato soup,Soup,12.5,,No allergens listed,Active',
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
    const openAdd = () => {
      button('Add a dish').click();
      fixture.detectChanges();
    };
    const dialog = () => page().querySelector('dialog')!;

    beforeEach(async () => {
      await load();
      openAdd();
    });

    it('given the page, when Add a dish is pressed, then its form is in a dialog named after it', () => {
      expect(dialog().hasAttribute('open')).toBe(true);
      expect(dialog().querySelector('h2')!.textContent).toBe('Add a dish');
      expect(addForm()).not.toBeNull();
    });

    it('given a dish half typed, when the dialog is closed and opened again, then what was typed is still there', () => {
      fill('Goulash', 'Main', null);

      dialog().querySelector<HTMLButtonElement>('[data-dialog-close]')!.click();
      fixture.detectChanges();
      const closed = [dialog().hasAttribute('open'), addForm()];
      openAdd();

      expect(closed).toEqual([false, null]);
      expect(fixture.componentInstance.newName()).toBe('Goulash');
    });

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

    it('given a name, category and price, when added, then it posts them trimmed, no description and no allergens, and lists the dish', async () => {
      fill('  Goulash ', ' Main ', 24);

      button('Add dish').click();
      const request = http.expectOne(ITEMS);
      request.flush(product({ id: '0195d000-0000-7000-8000-000000000004', name: 'Goulash', category: 'Main', price: 24 }));
      await fixture.whenStable();

      expect(request.request.method).toBe('POST');
      expect(request.request.body).toEqual({ name: 'Goulash', category: 'Main', price: 24, description: '', allergens: [] });
      expect(status()).toContain('Goulash added. Put it on a menu in Menus.');
      expect(rows()[0]).toContain('Goulash');
      expect(fixture.componentInstance.newName()).toBe('');
      expect(dialog().hasAttribute('open')).toBe(false);
    });

    it('given a description and pressed allergens, when added, then it posts the description trimmed and the allergens in the list\'s order, and the form empties', async () => {
      fill('Goulash', 'Main', 24);
      fixture.componentInstance.newDescription.set('  Beef stew with paprika (SYNTHETIC) ');
      const chip = (name: string) => page().querySelector(`[data-new-allergens] [data-allergen="${name}"]`) as HTMLButtonElement;
      chip('Milk').click();
      chip('Celery').click();
      chip('Gluten').click();
      fixture.detectChanges();
      expect(chip('Milk').getAttribute('aria-pressed')).toBe('true');

      button('Add dish').click();
      const request = http.expectOne(ITEMS);
      request.flush(product({ id: '0195d000-0000-7000-8000-000000000004', name: 'Goulash', category: 'Main', price: 24, allergens: ['Gluten', 'Milk', 'Celery'] }));
      await fixture.whenStable();

      expect(request.request.body).toEqual({ name: 'Goulash', category: 'Main', price: 24, description: 'Beef stew with paprika (SYNTHETIC)', allergens: ['Gluten', 'Milk', 'Celery'] });
      expect(fixture.componentInstance.newDescription()).toBe('');
      openAdd();
      expect(chip('Milk').getAttribute('aria-pressed')).toBe('false');
    });

    it('given a description too long, when added, then the API\'s message shows under Description', async () => {
      fill('Goulash', 'Main', 24);
      const tooLong = problem('MenuItem.DescriptionTooLong', 400, 'A dish description has at most 300 characters.');

      button('Add dish').click();
      http.expectOne(ITEMS).flush(tooLong.body, tooLong.init);
      await fixture.whenStable();

      expect(fieldMessage(addForm(), 'Description')).toBe('A dish description has at most 300 characters.');
      expect(alert()).toBe('');
    });

    it('given an allergen the API does not know, when added, then the banner says to reload and choose again', async () => {
      fill('Goulash', 'Main', 24);

      button('Add dish').click();
      http.expectOne(ITEMS).flush(fail('MenuItem.UnknownAllergen', 400).body, fail('MenuItem.UnknownAllergen', 400).init);
      await fixture.whenStable();

      expect(alert()).toContain('One of the allergens is not on the list of 14.');
    });

    it('given a duplicate name, when added, then the message shows under Name', async () => {
      fill('Pasta', 'Main', 20);

      button('Add dish').click();
      http.expectOne(ITEMS).flush(fail('MenuItem.DuplicateName', 409).body, fail('MenuItem.DuplicateName', 409).init);
      await fixture.whenStable();

      expect(fieldMessage(addForm(), 'Name')).toBe('A dish with this name already exists.');
      expect(alert()).toBe('');
    });

    it('given a refusal of no field, when added, then it shows in the dialog, which stays open', async () => {
      fill('Pasta', 'Main', 20);

      button('Add dish').click();
      http.expectOne(ITEMS).flush(fail('Auth.Forbidden', 403).body, fail('Auth.Forbidden', 403).init);
      await fixture.whenStable();

      expect(dialog().querySelector('[role="alert"]')!.textContent).toContain('Your account cannot do this.');
      expect(dialog().hasAttribute('open')).toBe(true);
    });
  });

  describe('changing', () => {
    beforeEach(async () => { await load(); });

    it('given Edit, when saved, then it PUTs the new values and the row shows them', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();
      const expanded = page().querySelector('tr[data-dish-editor] td') as HTMLTableCellElement;
      expect(expanded.colSpan).toBe(7);
      expect(expanded.querySelector('form')!.getAttribute('aria-label')).toBe('Edit Pasta');
      fixture.componentInstance.editPrice.set(23.5);
      fixture.detectChanges();

      (editForm().querySelector('button[type="submit"]') as HTMLButtonElement).click();
      const request = http.expectOne(`${ITEMS}/${PASTA}`);
      request.flush({ ...pasta, price: 23.5 });
      await fixture.whenStable();

      expect(request.request.method).toBe('PUT');
      expect(request.request.body).toEqual({ name: 'Pasta', category: 'Main', price: 23.5, description: 'Penne in tomato sauce (SYNTHETIC)', allergens: ['Gluten', 'Milk'] });
      expect(status()).toContain('Pasta saved.');
      expect(rows()[0]).toContain('23.50\u00a0RON');
      expect(editForm()).toBeNull();
    });

    it('given Edit, when the form opens, then it holds the dish\'s description and its allergens pressed', () => {
      button('Edit Pasta').click();
      fixture.detectChanges();

      const description = editForm().querySelector('input[name="editDescription"]') as HTMLInputElement;
      const pressed = Array.from(editForm().querySelectorAll('[data-allergen][aria-pressed="true"]')).map(chip => chip.textContent!.trim());
      expect(fixture.componentInstance.editDescription()).toBe('Penne in tomato sauce (SYNTHETIC)');
      expect(description).not.toBeNull();
      expect(pressed).toEqual(['Gluten', 'Milk']);
    });

    it('given Edit, when an allergen is released, the description cleared and saved, then it PUTs an empty description and the allergens left', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();
      (editForm().querySelector('[data-allergen="Gluten"]') as HTMLButtonElement).click();
      fixture.componentInstance.editDescription.set('   ');
      fixture.detectChanges();

      (editForm().querySelector('button[type="submit"]') as HTMLButtonElement).click();
      const request = http.expectOne(`${ITEMS}/${PASTA}`);
      request.flush({ ...pasta, description: '', allergens: ['Milk'] });
      await fixture.whenStable();

      expect(request.request.body).toEqual({ name: 'Pasta', category: 'Main', price: 22, description: '', allergens: ['Milk'] });
      expect(rows()[0]).toContain('Pasta Main Milk 22.00\u00a0RON');
    });

    it('given a description too long, when saved, then the API\'s message shows under Description', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();
      const tooLong = problem('MenuItem.DescriptionTooLong', 400, 'A dish description has at most 300 characters.');

      (editForm().querySelector('button[type="submit"]') as HTMLButtonElement).click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(tooLong.body, tooLong.init);
      await fixture.whenStable();

      expect(fieldMessage(editForm(), 'Description')).toBe('A dish description has at most 300 characters.');
    });

    it('given Edit, when Cancel is pressed, then the row shows again unchanged', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();

      button('Cancel').click();
      fixture.detectChanges();

      expect(editForm()).toBeNull();
      expect(rows()[0]).toContain('22.00\u00a0RON');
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
      expect(rows()[2]).toContain('Pasta Penne in tomato sauce (SYNTHETIC) Main Gluten, Milk 22.00\u00a0RON – Not rated Deactivated');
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

    // The row's buttons swap under the focus (Sprint 7 item 5): it follows them instead of falling to the page.
    it('given Delete pressed, when it asks again, then the focus is on Keep, and Keep gives it back to the row\'s Delete', () => {
      button('Delete Pasta').click();
      fixture.detectChanges();
      const keep = button('Keep');
      const onKeep = document.activeElement === keep;

      keep.click();
      fixture.detectChanges();

      expect(onKeep).toBe(true);
      expect(document.activeElement).toBe(button('Delete Pasta'));
    });

    it('given Edit pressed, when the editor opens, then the focus is in its first field, and Cancel gives it back to the row\'s Edit', () => {
      button('Edit Pasta').click();
      fixture.detectChanges();
      const inEditor = document.activeElement === editForm().querySelector('input');

      button('Cancel').click();
      fixture.detectChanges();

      expect(inEditor).toBe(true);
      expect(document.activeElement).toBe(button('Edit Pasta'));
    });

    it('given an edit saved, when the row shows again, then the focus is on its Edit', async () => {
      button('Edit Pasta').click();
      fixture.detectChanges();

      (editForm().querySelector('button[type="submit"]') as HTMLButtonElement).click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(pasta);
      await fixture.whenStable();
      fixture.detectChanges();

      expect(document.activeElement).toBe(button('Edit Pasta'));
    });

    it('given Delete confirmed, when the dish leaves the list, then the focus is on the table, not lost', async () => {
      button('Delete Pasta').click();
      fixture.detectChanges();

      button('Delete Pasta for good').click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(null, { status: 204, statusText: 'No Content' });
      await fixture.whenStable();
      fixture.detectChanges();

      expect(document.activeElement).toBe(page().querySelector('.cc-table-frame'));
    });

    it('given a delete the API refuses, when the row\'s buttons come back, then the focus is on its Delete', async () => {
      button('Delete Pasta').click();
      fixture.detectChanges();

      button('Delete Pasta for good').click();
      http.expectOne(`${ITEMS}/${PASTA}`).flush(fail('MenuItem.InUse', 409).body, fail('MenuItem.InUse', 409).init);
      await fixture.whenStable();
      fixture.detectChanges();

      expect(document.activeElement).toBe(button('Delete Pasta'));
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
  for (const [code, field] of [['MenuItem.NameRequired', 'name'], ['MenuItem.DuplicateName', 'name'], ['MenuItem.InvalidPrice', 'price'], ['MenuItem.DescriptionTooLong', 'description'], ['MenuItem.UnknownAllergen', null], ['MenuItem.InUse', null]] as const) {
    it(`given ${code}, when placed, then it goes to ${field ?? 'the banner'}`, () => {
      expect(dishFieldOf(code)).toBe(field);
    });
  }
});
