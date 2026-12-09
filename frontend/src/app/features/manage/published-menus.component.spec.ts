import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PublishedMenusComponent } from './published-menus.component';
import { DailyMenu, Product } from '../../core/models/api.models';
import { CanteenDay } from '../../core/time/canteen-time';
import { SAVE_FILE } from '../../core/export/csv';
import { entry, menu, product, slot } from '../../../testing/api-fakes';
import { SavedFile, cellWords, csvLines, recordSaves, words } from '../../../testing/dom';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';
const GONE = '0195d000-0000-7000-8000-000000000009';

// The published menus' table (D51, UI4): a row group per menu in date order, dishes joined by name with ordered of
// cooked, windows counted with places booked of those offered and each one listed, Open or Locked from the API's clock
// (a hint, R14), the editor in an expanded row, a delete that asks twice, and the export of a row per menu and dish.
describe('PublishedMenusComponent', () => {
  let fixture: ComponentFixture<PublishedMenusComponent>;
  const products: Product[] = [product({ id: SOUP, name: 'Tomato soup', category: 'Soup' }), product({ id: PASTA, name: 'Pasta', category: 'Main' })];
  const today = { ...menu('2026-11-02', [entry(SOUP)]), id: 'today' };
  const later = {
    ...menu('2026-11-04', [entry(PASTA, { portionsTotal: 30, portionsLeft: 18 }), entry(GONE, { portionsTotal: 5, portionsLeft: 5 }), entry(SOUP, { portionsTotal: 20, portionsLeft: 20 })],
      [slot('12:00', { booked: 4, capacity: 20 }), slot('12:15', { booked: 0, capacity: 10 })]),
    id: 'later'
  };
  const card = (date: string) => fixture.nativeElement.querySelector(`[data-menu-date="${date}"]`) as HTMLElement;
  const rows = (element: HTMLElement, label: string) => Array.from(element.querySelectorAll(`ul[aria-label^="${label}"] li`) as NodeListOf<HTMLElement>).map(words);
  const editButton = (date: string, label: string) => card(date).querySelector(`button[aria-label="Edit the menu of ${label}"]`) as HTMLButtonElement;
  let saved: SavedFile[];
  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: SAVE_FILE, useValue: recordSaves(saved) }] });
  });

  const show = async (menus: DailyMenu[], day: CanteenDay | null = { today: '2026-11-02', todayClosed: false, cutoff: '10:00' }) => {
    fixture = TestBed.createComponent(PublishedMenusComponent);
    fixture.componentRef.setInput('menus', menus);
    fixture.componentRef.setInput('products', products);
    fixture.componentRef.setInput('day', day);
    await fixture.whenStable();
  };

  it('given menus out of order, when shown, then they are in date order with today labelled', async () => {
    await show([later, today]);

    const dates = Array.from(fixture.nativeElement.querySelectorAll('[data-menu-date]') as NodeListOf<HTMLElement>).map(item => item.dataset['menuDate']);
    expect(dates).toEqual(['2026-11-02', '2026-11-04']);
    expect(words(card('2026-11-02').querySelector('td')!)).toBe('Today, Mon 2 Nov');
    expect(words(card('2026-11-04').querySelector('td')!)).toBe('Wed 4 Nov');
  });

  it('given menus, when shown, then the table has a column for the day, dishes, windows, state and the actions', async () => {
    await show([later]);

    expect(cellWords(fixture.nativeElement.querySelector('table[data-menus] thead tr'), 'th')).toEqual(['Day', 'Dishes, ordered of cooked', 'Pickup windows', 'State', 'Actions']);
  });

  it('given a dish partly ordered, when shown, then its bar is as long as the share ordered', async () => {
    await show([later]);

    const bars = Array.from(card('2026-11-04').querySelectorAll('ul[aria-label^="Dishes"] li [aria-hidden="true"] > span') as NodeListOf<HTMLElement>);
    expect(bars.map(bar => bar.style.width)).toEqual(['0%', '40%', '0%']);
  });

  it('given a menu, when shown, then its dishes are named in serving-line order with portions ordered of cooked, a deactivated dish last', async () => {
    await show([later]);

    expect(rows(card('2026-11-04'), 'Dishes')).toEqual(['Tomato soup 0 of 20', 'Pasta 12 of 30', 'A deactivated dish 0 of 5']);
  });

  it('given a menu, when shown, then its windows are counted with the places booked of those offered, each one listed', async () => {
    await show([later]);

    const windows = card('2026-11-04').querySelectorAll('td')[2] as HTMLElement;
    expect(words(windows)).toMatch(/^2 windows 4 of 30 places booked Each window/);
    expect(rows(card('2026-11-04'), 'Pickup windows')).toEqual(['12:00 4 of 20', '12:15 0 of 10']);
  });

  it('given a menu with one window, when shown, then it says window, not windows', async () => {
    await show([{ ...later, slots: [slot('12:00', { booked: 1, capacity: 5 })] }]);

    expect(words(card('2026-11-04').querySelectorAll('td')[2] as HTMLElement)).toMatch(/^1 window 1 of 5 places booked/);
  });

  it('given a menu without windows, when shown, then it has none to list', async () => {
    await show([{ ...later, slots: [] }]);

    expect(words(card('2026-11-04').querySelectorAll('td')[2] as HTMLElement)).toBe('0 windows 0 of 0 places booked');
    expect(card('2026-11-04').querySelector('details')).toBeNull();
  });

  it('given today still open and a later day, when shown, then both are Open with Delete', async () => {
    await show([today, later]);

    expect(card('2026-11-02').textContent).toContain('Open');
    expect(Array.from(card('2026-11-02').querySelectorAll('button')).map(b => b.textContent!.trim())).toEqual(['Copy to…', 'Edit', 'Delete']);
  });

  it('given today closed by the API\'s clock, when shown, then today is Locked with only Copy to and the later day stays Open', async () => {
    await show([today, later], { today: '2026-11-02', todayClosed: true, cutoff: '10:00' });

    expect(card('2026-11-02').textContent).toContain('Locked');
    expect(Array.from(card('2026-11-02').querySelectorAll('button')).map(b => b.textContent!.trim())).toEqual(['Copy to…']);
    expect(card('2026-11-04').textContent).toContain('Open');
  });

  it('given Delete clicked, when confirmed, then it emits the menu once', async () => {
    await show([later]);
    const emitted: DailyMenu[] = [];
    fixture.componentInstance.delete.subscribe(item => emitted.push(item));

    (card('2026-11-04').querySelector('button[aria-label="Delete the menu of Wed 4 Nov"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(emitted).toEqual([]);
    (card('2026-11-04').querySelector('button[aria-label="Confirm delete of the menu of Wed 4 Nov"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(emitted).toEqual([later]);
    expect(card('2026-11-04').querySelector('button[aria-label="Delete the menu of Wed 4 Nov"]')).not.toBeNull();
  });

  // The row's buttons swap under the focus (Sprint 7 item 5): it follows them instead of falling to the page.
  it('given Delete clicked, when it asks again, then the focus is on Keep, and Keep gives it back to the row\'s Delete', async () => {
    await show([today, later]);
    const remove = () => card('2026-11-04').querySelector('button[aria-label="Delete the menu of Wed 4 Nov"]') as HTMLButtonElement;

    remove().click();
    fixture.detectChanges();
    const keep = card('2026-11-04').querySelector('[data-keep]') as HTMLButtonElement;
    const onKeep = document.activeElement === keep;
    keep.click();
    fixture.detectChanges();

    expect(keep.textContent!.trim()).toBe('Keep');
    expect(onKeep).toBe(true);
    expect(document.activeElement).toBe(remove());
  });

  it('given a delete confirmed, when the row waits for the API, then the focus is on the table, not lost', async () => {
    await show([later]);

    (card('2026-11-04').querySelector('button[aria-label="Delete the menu of Wed 4 Nov"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    (card('2026-11-04').querySelector('button[aria-label="Confirm delete of the menu of Wed 4 Nov"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(document.activeElement).toBe(fixture.nativeElement.querySelector('.cc-table-frame'));
  });

  it('given a delete running, when shown, then its Delete is disabled', async () => {
    await show([later]);
    fixture.componentRef.setInput('busy', 'later');
    await fixture.whenStable();

    expect(Array.from(card('2026-11-04').querySelectorAll('button')).every(b => b.disabled)).toBe(true);
  });

  it('given an open menu, when Edit is clicked, then the editor opens in a row under its own, the others keep theirs, and Cancel closes it', async () => {
    await show([today, later]);

    editButton('2026-11-04', 'Wed 4 Nov').click();
    await fixture.whenStable();
    const expanded = card('2026-11-04').querySelector('tr[data-menu-editor] td') as HTMLTableCellElement;
    expect(expanded.colSpan).toBe(5);
    expect(expanded.querySelector('cc-menu-editor')).not.toBeNull();
    expect(editButton('2026-11-04', 'Wed 4 Nov').getAttribute('aria-expanded')).toBe('true');
    expect(editButton('2026-11-02', 'Today, Mon 2 Nov').getAttribute('aria-expanded')).toBe('false');
    expect(card('2026-11-04').querySelector('button[aria-label^="Delete"]')).toBeNull();
    expect(card('2026-11-02').querySelector('cc-menu-editor')).toBeNull();

    (Array.from(card('2026-11-04').querySelectorAll('button')).find(b => b.textContent!.trim() === 'Cancel') as HTMLButtonElement).click();
    await fixture.whenStable();
    expect(card('2026-11-04').querySelector('cc-menu-editor')).toBeNull();
    expect(rows(card('2026-11-04'), 'Dishes').length).toBe(3);
  });

  it('given the editor open, when Edit is clicked again, then it closes and Delete comes back', async () => {
    await show([later]);
    editButton('2026-11-04', 'Wed 4 Nov').click();
    await fixture.whenStable();

    editButton('2026-11-04', 'Wed 4 Nov').click();
    await fixture.whenStable();

    expect(card('2026-11-04').querySelector('cc-menu-editor')).toBeNull();
    expect(editButton('2026-11-04', 'Wed 4 Nov').getAttribute('aria-expanded')).toBe('false');
    expect(card('2026-11-04').querySelector('button[aria-label="Delete the menu of Wed 4 Nov"]')).not.toBeNull();
  });

  it('given menus, when Export CSV is clicked, then it saves a row per menu and dish, the menus by date, named for the dates', async () => {
    await show([later, today]);

    (Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).find(b => words(b) === 'Export CSV')!).click();

    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-published-menus-2026-11-02-2026-11-04.csv']);
    expect(await csvLines(saved[0])).toEqual([
      'Date,Dish,Category,Ordered,Cooked',
      '2026-11-02,Tomato soup,Soup,0,10',
      '2026-11-04,Tomato soup,Soup,0,20',
      '2026-11-04,Pasta,Main,12,30',
      '2026-11-04,A deactivated dish,,0,5',
      ''
    ]);
  });

  it('given one menu in the editor, when Edit is clicked on another, then only that one is edited', async () => {
    await show([today, later]);

    (card('2026-11-04').querySelector('button[aria-label="Edit the menu of Wed 4 Nov"]') as HTMLButtonElement).click();
    await fixture.whenStable();
    (card('2026-11-02').querySelector('button[aria-label="Edit the menu of Today, Mon 2 Nov"]') as HTMLButtonElement).click();
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelectorAll('cc-menu-editor').length).toBe(1);
    expect(card('2026-11-02').querySelector('cc-menu-editor')).not.toBeNull();
  });

  it('given the editor saved, when the API answers, then the card closes it and emits the saved menu', async () => {
    await show([later]);
    const saved: DailyMenu[] = [];
    fixture.componentInstance.saved.subscribe(item => saved.push(item));
    (card('2026-11-04').querySelector('button[aria-label="Edit the menu of Wed 4 Nov"]') as HTMLButtonElement).click();
    await fixture.whenStable();

    const portions = card('2026-11-04').querySelector('input[aria-label="Portions of Pasta"]') as HTMLInputElement;
    portions.value = '40';
    portions.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    (Array.from(card('2026-11-04').querySelectorAll('button')).find(b => b.textContent!.trim() === 'Save changes') as HTMLButtonElement).click();
    TestBed.inject(HttpTestingController).expectOne('/api/v1/daily-menus/later').flush(later);
    await fixture.whenStable();

    expect(saved).toEqual([later]);
    expect(card('2026-11-04').querySelector('cc-menu-editor')).toBeNull();
  });

  it('given today locked, when shown, then it has no Edit', async () => {
    await show([today], { today: '2026-11-02', todayClosed: true, cutoff: '10:00' });

    expect(card('2026-11-02').querySelector('button[aria-label^="Edit"]')).toBeNull();
  });

  it('given a dish with no portions cooked, when shown, then its bar is empty', async () => {
    await show([{ ...later, entries: [entry(SOUP, { portionsTotal: 0, portionsLeft: 0 })] }]);

    expect((card('2026-11-04').querySelector('ul[aria-label^="Dishes"] li [aria-hidden="true"] > span') as HTMLElement).style.width).toBe('0%');
  });

  describe('copying (CP1)', () => {
    const past = { ...menu('2026-10-28', [entry(SOUP, { portionsTotal: 12, portionsLeft: 2 })]), id: 'past' };
    const copyButton = (date: string, label: string) => card(date).querySelector(`button[aria-label="Copy to another day: the menu of ${label}"]`) as HTMLButtonElement;
    const buttonsOf = (date: string) => Array.from(card(date).querySelectorAll('tr:first-child button')).map(b => b.textContent!.trim());
    const withSource = async (source: DailyMenu, menus: DailyMenu[] = [later]) => {
      await show(menus);
      fixture.componentRef.setInput('source', source);
      await fixture.whenStable();
    };

    it('given an open menu, when Copy to is clicked, then the copy form opens in a row under its own and Delete goes', async () => {
      await show([today, later]);

      copyButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();

      const expanded = card('2026-11-04').querySelector('tr[data-menu-copy] td') as HTMLTableCellElement;
      expect(expanded.colSpan).toBe(5);
      expect(expanded.querySelector('cc-menu-copy')).not.toBeNull();
      expect(copyButton('2026-11-04', 'Wed 4 Nov').getAttribute('aria-expanded')).toBe('true');
      expect(buttonsOf('2026-11-04')).toEqual(['Copy to…', 'Edit']);
      expect(card('2026-11-02').querySelector('cc-menu-copy')).toBeNull();
    });

    it('given the copy form, when shown, then its date skips the days already in the list', async () => {
      await show([today, later]);

      copyButton('2026-11-02', 'Today, Mon 2 Nov').click();
      await fixture.whenStable();

      expect((card('2026-11-02').querySelector('input[name="copy-date"]') as HTMLInputElement).value).toBe('2026-11-03');
    });

    it('given the copy form open, when Copy to is clicked again, then it closes and Delete comes back', async () => {
      await show([later]);
      copyButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();

      copyButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();

      expect(card('2026-11-04').querySelector('cc-menu-copy')).toBeNull();
      expect(buttonsOf('2026-11-04')).toEqual(['Copy to…', 'Edit', 'Delete']);
    });

    it('given the editor open, when Copy to is clicked, then the editor closes and the copy form opens; Edit turns it back', async () => {
      await show([later]);
      editButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();

      copyButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();
      expect(card('2026-11-04').querySelector('cc-menu-editor')).toBeNull();
      expect(card('2026-11-04').querySelector('cc-menu-copy')).not.toBeNull();

      editButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();
      expect(card('2026-11-04').querySelector('cc-menu-copy')).toBeNull();
      expect(card('2026-11-04').querySelector('cc-menu-editor')).not.toBeNull();
    });

    it('given the copy form, when Cancel is clicked, then it closes', async () => {
      await show([later]);
      copyButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();

      (Array.from(card('2026-11-04').querySelectorAll('button')).find(b => b.textContent!.trim() === 'Cancel') as HTMLButtonElement).click();
      await fixture.whenStable();

      expect(card('2026-11-04').querySelector('cc-menu-copy')).toBeNull();
    });

    it('given a copy published, when the API answers, then the form closes and the copy is emitted', async () => {
      await show([later]);
      const copied: DailyMenu[] = [];
      fixture.componentInstance.copied.subscribe(item => copied.push(item));
      copyButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();

      (Array.from(card('2026-11-04').querySelectorAll('button')).find(b => b.textContent!.trim() === 'Publish copy') as HTMLButtonElement).click();
      const answer = { ...later, id: 'copy', date: '2026-11-02' };
      TestBed.inject(HttpTestingController).expectOne(r => r.url === '/api/v1/daily-menus' && r.method === 'POST').flush(answer);
      await fixture.whenStable();

      expect(copied).toEqual([answer]);
      expect(card('2026-11-04').querySelector('cc-menu-copy')).toBeNull();
    });

    it('given a past day\'s menu, when shown, then it comes first as Past with only Copy to and Close', async () => {
      await withSource(past);

      const dates = Array.from(fixture.nativeElement.querySelectorAll('[data-menu-date]') as NodeListOf<HTMLElement>).map(item => item.dataset['menuDate']);
      expect(dates).toEqual(['2026-10-28', '2026-11-04']);
      expect(card('2026-10-28').hasAttribute('data-past')).toBe(true);
      expect(card('2026-11-04').hasAttribute('data-past')).toBe(false);
      expect(card('2026-10-28').textContent).toContain('Past');
      expect(buttonsOf('2026-10-28')).toEqual(['Copy to…', 'Close']);
      expect(rows(card('2026-10-28'), 'Dishes')).toEqual(['Tomato soup 10 of 12']);
    });

    it('given a past day\'s menu and no menu published, when shown, then the table shows the past one', async () => {
      await withSource(past, []);

      expect(card('2026-10-28')).not.toBeNull();
      expect(fixture.nativeElement.textContent).not.toContain('No menu is published from today on.');
    });

    it('given a past day\'s menu, when Export CSV is clicked, then the file holds only the published menus', async () => {
      await withSource(past);

      (Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).find(b => words(b) === 'Export CSV')!).click();

      expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-published-menus-2026-11-04.csv']);
      expect((await csvLines(saved[0])).some(line => line.startsWith('2026-10-28'))).toBe(false);
    });

    it('given the past day\'s copy form open, when Close is clicked, then the form closes and it emits sourceClosed', async () => {
      await withSource(past);
      let closed = 0;
      fixture.componentInstance.sourceClosed.subscribe(() => closed++);
      copyButton('2026-10-28', 'Wed 28 Oct').click();
      await fixture.whenStable();

      (card('2026-10-28').querySelector('button[aria-label="Close the menu of Wed 28 Oct"]') as HTMLButtonElement).click();
      await fixture.whenStable();

      expect(closed).toBe(1);
      expect(fixture.componentInstance.copying()).toBe('');
    });

    it('given another menu\'s copy form open, when the past day is closed, then that form stays open', async () => {
      await withSource(past);
      copyButton('2026-11-04', 'Wed 4 Nov').click();
      await fixture.whenStable();

      (card('2026-10-28').querySelector('button[aria-label="Close the menu of Wed 28 Oct"]') as HTMLButtonElement).click();
      await fixture.whenStable();

      expect(card('2026-11-04').querySelector('cc-menu-copy')).not.toBeNull();
    });
  });

  it('given no menu, when loaded, then it says none is published; while loading it says nothing', async () => {
    await show([]);
    expect(fixture.nativeElement.textContent).toContain('No menu is published from today on.');

    fixture.componentRef.setInput('loading', true);
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent.trim()).toBe('');
  });
});
