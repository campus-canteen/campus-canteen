import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SortHeaderComponent, SortState, TableComponent, TableFrameComponent, ariaSort, nextSort, sortRows } from './table.component';

@Component({
  imports: [TableFrameComponent, TableComponent, SortHeaderComponent],
  template: `
    <cc-table-frame label="Dishes" maxHeight="20rem">
      <p ccTableToolbar>Toolbar</p>
      <table ccTable [stickyFirst]="sticky()">
        <thead><tr><th [attr.aria-sort]="sortOf('name')"><button ccSortHeader [direction]="sortOf('name')" (sort)="sortBy('name')">Name</button></th></tr></thead>
        <tbody><tr><td>Ciorbă</td></tr></tbody>
      </table>
    </cc-table-frame>
  `
})
class HostComponent {
  readonly sticky = signal(false);
  readonly sort = signal<SortState<'name'> | null>(null);
  sortOf(key: 'name') { return ariaSort(this.sort(), key); }
  sortBy(key: 'name') { this.sort.update(state => nextSort(state, key)); }
}

describe('TableFrameComponent and TableComponent', () => {
  const create = () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    return fixture;
  };

  it('given a table in a frame, when shown, then the frame is a named region a keyboard can reach, with its max height', () => {
    const fixture = create();

    const frame: HTMLElement = fixture.nativeElement.querySelector('[role="region"]');
    expect(frame.getAttribute('aria-label')).toBe('Dishes');
    expect(frame.tabIndex).toBe(0);
    expect(frame.style.maxHeight).toBe('20rem');
    expect(frame.querySelector('table')).not.toBeNull();
  });

  it('given a toolbar, when shown, then it is above the frame, outside the scrolling region', () => {
    const fixture = create();

    const toolbar: HTMLElement = fixture.nativeElement.querySelector('[ccTableToolbar]');
    expect(toolbar.textContent).toBe('Toolbar');
    expect(toolbar.closest('[role="region"]')).toBeNull();
  });

  // The table pattern is styles.css's classes, so the classes are what this asserts.
  it('given a table, when stickyFirst is set, then it takes the sticky first column on top of the table classes', () => {
    const fixture = create();
    const table: HTMLTableElement = fixture.nativeElement.querySelector('table');
    const before = table.className;

    fixture.componentInstance.sticky.set(true);
    fixture.detectChanges();

    expect(before).toBe('cc-table');
    expect(table.className).toBe('cc-table cc-table-sticky-first');
  });

  it('given an unsorted column, when its header is clicked twice, then the column sorts ascending, then descending', () => {
    const fixture = create();
    const header: HTMLElement = fixture.nativeElement.querySelector('th');
    const button: HTMLButtonElement = fixture.nativeElement.querySelector('button');
    const before = header.getAttribute('aria-sort');

    button.click();
    fixture.detectChanges();
    const first = header.getAttribute('aria-sort');
    button.click();
    fixture.detectChanges();

    expect(before).toBe('none');
    expect(first).toBe('ascending');
    expect(header.getAttribute('aria-sort')).toBe('descending');
    expect(button.type).toBe('button');
  });
});

@Component({
  imports: [TableFrameComponent, TableComponent],
  template: `
    <cc-table-frame label="Menus by day">
      <table ccTable [stickyFirst]="true">
        <tbody><tr><td data-first>Ciorbă</td><td><a href="/a" data-link>Order</a></td></tr></tbody>
      </table>
    </cc-table-frame>
  `
})
class WideTableHostComponent {}

// A frame scrolled sideways (a phone, a zoomed desktop): the browser brings a focused control to the frame's edge,
// where its ring is cut, or under the sticky first column, which it does not know about.
describe('TableFrameComponent, the focus inside a scrolled frame', () => {
  const box = (left: number, right: number) => ({ left, right, top: 0, bottom: 44, width: right - left, height: 44, x: left, y: 0, toJSON: () => ({}) }) as DOMRect;
  const place = (lefts: { frame: [number, number]; first: [number, number]; link: [number, number] }) => {
    const fixture = TestBed.createComponent(WideTableHostComponent);
    fixture.detectChanges();
    const frame: HTMLElement = fixture.nativeElement.querySelector('[role="region"]');
    const link: HTMLElement = fixture.nativeElement.querySelector('[data-link]');
    vi.spyOn(frame, 'getBoundingClientRect').mockReturnValue(box(...lefts.frame));
    vi.spyOn(fixture.nativeElement.querySelector('[data-first]') as HTMLElement, 'getBoundingClientRect').mockReturnValue(box(...lefts.first));
    vi.spyOn(link, 'getBoundingClientRect').mockReturnValue(box(...lefts.link));
    frame.scrollLeft = 200;
    return { frame, link };
  };

  beforeEach(() => vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame'] }));
  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('given a link the browser left under the sticky first column, when it takes the focus, then the frame scrolls it clear with room for its ring', () => {
    const { frame, link } = place({ frame: [16, 344], first: [16, 136], link: [20, 120] });

    link.focus();
    vi.advanceTimersByTime(20);

    expect(frame.scrollLeft).toBe(200 - (136 - (20 - 8)));
  });

  it('given a link flush with the frame’s right edge, when it takes the focus, then the frame scrolls on by the ring’s room', () => {
    const { frame, link } = place({ frame: [16, 344], first: [16, 136], link: [260, 344] });

    link.focus();
    vi.advanceTimersByTime(20);

    expect(frame.scrollLeft).toBe(208);
  });

  it('given a link in clear view, when it takes the focus, then the frame stays where it is', () => {
    const { frame, link } = place({ frame: [16, 344], first: [16, 136], link: [160, 240] });

    link.focus();
    vi.advanceTimersByTime(20);

    expect(frame.scrollLeft).toBe(200);
  });

  it('given the frame itself, when it takes the focus, then nothing scrolls', () => {
    const { frame } = place({ frame: [16, 344], first: [16, 136], link: [20, 120] });

    frame.focus();
    vi.advanceTimersByTime(20);

    expect(frame.scrollLeft).toBe(200);
  });
});

describe('nextSort', () => {
  it('given the table sorted by another column, when a header is clicked, then it sorts by that column ascending', () => {
    const state = nextSort<'name' | 'price'>({ key: 'price', direction: 'descending' }, 'name');

    expect(state).toEqual({ key: 'name', direction: 'ascending' });
  });

  it('given a column sorted descending, when clicked again, then it sorts ascending again', () => {
    const state = nextSort({ key: 'name', direction: 'descending' }, 'name');

    expect(state).toEqual({ key: 'name', direction: 'ascending' });
  });
});

describe('sortRows', () => {
  const rows = [{ name: 'șnițel', price: 20 }, { name: 'Ciorbă', price: 12.5 }, { name: 'supă', price: 9 }, { name: 'Dish 10', price: 9 }, { name: 'Dish 9', price: 30 }];

  it('given names, when sorted ascending, then case and accents are ignored and numbers in names sort by size', () => {
    const sorted = sortRows(rows, row => row.name, 'ascending');

    expect(sorted.map(row => row.name)).toEqual(['Ciorbă', 'Dish 9', 'Dish 10', 'șnițel', 'supă']);
  });

  it('given prices, when sorted descending, then the highest comes first, ties keep their order, and the rows are a new array', () => {
    const sorted = sortRows(rows, row => row.price, 'descending');

    expect(sorted.map(row => row.price)).toEqual([30, 20, 12.5, 9, 9]);
    expect(sorted.map(row => row.name).slice(3)).toEqual(['supă', 'Dish 10']);
    expect(rows[0].name).toBe('șnițel');
  });
});
