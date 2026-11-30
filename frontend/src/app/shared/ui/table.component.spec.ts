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
