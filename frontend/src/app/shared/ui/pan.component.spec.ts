import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { REDUCED_MOTION } from './motion';
import { DESCRIPTION_PREVIEW, PanComponent, panState } from './pan.component';

describe('panState', () => {
  const cases: [number, number, string][] = [[10, 10, 'full'], [3, 10, 'full'], [2, 10, 'low'], [1, 3, 'full'], [0, 10, 'soldout'], [-1, 10, 'soldout']];
  for (const [left, total, state] of cases) {
    it(`given ${left} of ${total} left, when asked, then the pan is ${state}`, () => {
      const result = panState(left, total);

      expect(result).toBe(state);
    });
  }
});

describe('PanComponent', () => {
  let fixture: ComponentFixture<PanComponent>;
  const meter = () => fixture.nativeElement.querySelector('[role="meter"]') as HTMLElement;
  const fill = () => meter().firstElementChild as HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(PanComponent);
    fixture.componentRef.setInput('name', 'Ciorbă de perișoare');
    fixture.componentRef.setInput('category', 'Soup');
    fixture.componentRef.setInput('price', 12.5);
    fixture.componentRef.setInput('total', 20);
  });

  it('given portions left, when shown, then it shows the dish, its price, the portions left in words and a bar as long as the share left', () => {
    fixture.componentRef.setInput('left', 15);

    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Ciorbă de perișoare');
    expect(text).toContain('12.50');
    expect(text).toContain('15 left');
    expect(text).toContain('of 20');
    expect(fill().style.width).toBe('75%');
    expect(meter().getAttribute('aria-valuenow')).toBe('15');
    expect(meter().getAttribute('aria-valuemax')).toBe('20');
  });

  it('given few portions left, when shown, then the words say only that many are left', () => {
    fixture.componentRef.setInput('left', 3);

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Only 3 left');
    expect(meter().getAttribute('aria-valuetext')).toBe('Only 3 left');
  });

  it('given no portions left, when shown, then it says Sold out, the bar is empty and the pan is hatched', () => {
    fixture.componentRef.setInput('left', 0);

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sold out');
    expect(fill().style.width).toBe('0%');
    expect(meter().classList).toContain('hatch');
  });

  it('given a soup, when shown, then the fill and the category mark are in the soup colour', () => {
    fixture.componentRef.setInput('left', 15);

    fixture.detectChanges();

    expect(fill().classList).toContain('bg-soup');
  });

  it('given a category with no food colour, when shown, then it is in steel', () => {
    fixture.componentRef.setInput('category', 'Drinks');
    fixture.componentRef.setInput('left', 15);

    fixture.detectChanges();

    expect(fill().classList).toContain('bg-rim-strong');
  });
});

// The dish's description and allergens (D49, AL2): one line with More for a long description, allergens in words.
describe('PanComponent description and allergens', () => {
  let fixture: ComponentFixture<PanComponent>;
  const find = (selector: string) => fixture.nativeElement.querySelector(selector) as HTMLElement | null;
  const long = 'Slow-cooked beef with paprika, onions and sour cream (SYNTHETIC)';

  beforeEach(() => {
    fixture = TestBed.createComponent(PanComponent);
    for (const [name, value] of Object.entries({ name: 'Goulash', category: 'Main', price: 24, left: 5, total: 20 })) fixture.componentRef.setInput(name, value);
  });

  it('given no description and no allergens, when shown, then there is no description and it says No allergens listed, muted', () => {
    fixture.detectChanges();

    expect(find('[data-pan-description]')).toBeNull();
    expect(find('[data-pan-allergens]')!.textContent!.trim()).toBe('No allergens listed');
    expect(find('[data-pan-allergens]')!.classList.contains('text-fg-muted')).toBe(true);
  });

  it('given allergens, when shown, then they read as words after Allergens:', () => {
    fixture.componentRef.setInput('allergens', ['Gluten', 'Milk']);

    fixture.detectChanges();

    const allergens = find('[data-pan-allergens]')!;
    expect(allergens.textContent!.replace(/\s+/g, ' ').trim()).toBe('Allergens: Gluten, Milk');
    expect(allergens.classList.contains('text-fg-muted')).toBe(false);
  });

  it('given a short description, when shown, then it shows whole with no More', () => {
    fixture.componentRef.setInput('description', 'Beef stew (SYNTHETIC)');

    fixture.detectChanges();

    expect(find('[data-pan-description]')!.textContent!.trim()).toBe('Beef stew (SYNTHETIC)');
    expect(find('[data-pan-description]')!.classList.contains('line-clamp-1')).toBe(false);
    expect(find('[data-pan-more]')).toBeNull();
  });

  it('given a long description, when shown, then it is cut to one line with More, which names the dish and controls the text', () => {
    fixture.componentRef.setInput('description', long);

    fixture.detectChanges();

    const more = find('[data-pan-more]') as HTMLButtonElement;
    expect(long.length).toBeGreaterThan(DESCRIPTION_PREVIEW);
    expect(find('[data-pan-description]')!.classList.contains('line-clamp-1')).toBe(true);
    expect(more.textContent!.replace(/\s+/g, ' ').trim()).toBe('More about Goulash');
    expect(more.getAttribute('aria-expanded')).toBe('false');
    expect(more.getAttribute('aria-controls')).toBe(find('[data-pan-description]')!.id);
  });

  it('given a long description, when More is pressed, then all of it shows and the button says Less', () => {
    fixture.componentRef.setInput('description', long);
    fixture.detectChanges();

    (find('[data-pan-more]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(find('[data-pan-description]')!.classList.contains('line-clamp-1')).toBe(false);
    expect(find('[data-pan-more]')!.getAttribute('aria-expanded')).toBe('true');
    expect(find('[data-pan-more]')!.textContent).toContain('Less');
  });
});

describe('PanComponent with motion', () => {
  afterEach(() => vi.useRealTimers());

  it('given motion, when the pan arrives, then its fill starts empty and moves to the portions left a frame later', () => {
    vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] });
    TestBed.configureTestingModule({ providers: [{ provide: REDUCED_MOTION, useValue: signal(false) }] });
    const fixture = TestBed.createComponent(PanComponent);
    for (const [name, value] of Object.entries({ name: 'Pasta', category: 'Main', price: 20, left: 5, total: 20 })) fixture.componentRef.setInput(name, value);
    const fill = () => fixture.nativeElement.querySelector('[data-pan-fill]') as HTMLElement;

    fixture.detectChanges();
    const before = fill().style.width;
    vi.advanceTimersByTime(100);
    fixture.detectChanges();

    expect(before).toBe('0%');
    expect(fill().style.width).toBe('25%');
    expect(fixture.nativeElement.querySelector('[role="meter"]').getAttribute('aria-valuenow')).toBe('5');
  });
});
