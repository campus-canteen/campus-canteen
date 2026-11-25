import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PublishedMenusComponent } from './published-menus.component';
import { DailyMenu, Product } from '../../core/models/api.models';
import { CanteenDay } from '../../core/time/canteen-time';
import { entry, menu, product, slot } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';
const GONE = '0195d000-0000-7000-8000-000000000009';

// The published menus' cards: in date order, dishes joined by name with ordered of cooked, windows with booked of
// capacity, Open or Locked from the API's clock (a hint, R14), and a delete that asks twice.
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
  const rows = (element: HTMLElement, label: string) => Array.from(element.querySelectorAll(`ul[aria-label^="${label}"] li`) as NodeListOf<HTMLElement>)
    .map(item => Array.from(item.children).map(cell => cell.textContent!.replace(/\s+/g, ' ').trim()).join(' '));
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
    expect(card('2026-11-02').querySelector('h3')!.textContent).toBe('Today, Mon 2 Nov');
    expect(card('2026-11-04').querySelector('h3')!.textContent).toBe('Wed 4 Nov');
  });

  it('given a menu, when shown, then its dishes are named in serving-line order with portions ordered of cooked, a deactivated dish last', async () => {
    await show([later]);

    expect(rows(card('2026-11-04'), 'Dishes')).toEqual(['Tomato soup 0 of 20', 'Pasta 12 of 30', 'A deactivated dish 0 of 5']);
  });

  it('given a menu, when shown, then each window shows places booked of its capacity', async () => {
    await show([later]);

    expect(rows(card('2026-11-04'), 'Pickup windows')).toEqual(['12:00 4 of 20', '12:15 0 of 10']);
  });

  it('given today still open and a later day, when shown, then both are Open with Delete', async () => {
    await show([today, later]);

    expect(card('2026-11-02').textContent).toContain('Open');
    expect(card('2026-11-02').querySelector('button')!.textContent!.trim()).toBe('Delete');
  });

  it('given today closed by the API\'s clock, when shown, then today is Locked without Delete and the later day stays Open', async () => {
    await show([today, later], { today: '2026-11-02', todayClosed: true, cutoff: '10:00' });

    expect(card('2026-11-02').textContent).toContain('Locked');
    expect(card('2026-11-02').querySelector('button')).toBeNull();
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

  it('given a delete running, when shown, then its Delete is disabled', async () => {
    await show([later]);
    fixture.componentRef.setInput('busy', 'later');
    await fixture.whenStable();

    expect((card('2026-11-04').querySelector('button') as HTMLButtonElement).disabled).toBe(true);
  });

  it('given no menu, when loaded, then it says none is published; while loading it says nothing', async () => {
    await show([]);
    expect(fixture.nativeElement.textContent).toContain('No menu is published from today on.');

    fixture.componentRef.setInput('loading', true);
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent.trim()).toBe('');
  });
});
