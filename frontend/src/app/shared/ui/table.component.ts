import { Component, computed, input, output } from '@angular/core';
import { IconComponent } from '../icon.component';
import { revealFocused } from './focus';

/**
 * The table pattern (D51): every list of records is a semantic table, at every width. Three small pieces, no grid
 * component, so a page keeps writing its own `<table>`:
 *
 * - `cc-table-frame`: a toolbar slot (`[ccTableToolbar]`: the filter, *Export CSV*) above a frame that scrolls
 *   sideways on a narrow screen instead of turning rows into cards; the frame is a named region a keyboard can scroll.
 * - `table[ccTable]`: the classes of styles.css's `.cc-table` (sticky header, hairlines, `td.cc-num` for numbers),
 *   with `stickyFirst` keeping the first column in view while the rest scrolls.
 * - `button[ccSortHeader]` inside a `th` whose `aria-sort` the page sets from `ariaSort(...)`; only where a person
 *   sorts (Dishes, Reports).
 */
@Component({
  selector: 'cc-table-frame',
  template: `
    <div class="mb-3 flex flex-wrap items-center justify-between gap-3 empty:hidden"><ng-content select="[ccTableToolbar]" /></div>
    <div class="cc-table-frame" role="region" tabindex="0" [attr.aria-label]="label()" [style.max-height]="maxHeight()" (focusin)="reveal($event)">
      <ng-content />
    </div>
  `,
  host: { class: 'block' }
})
export class TableFrameComponent {
  /** The region's name, read when the keyboard reaches the frame ("Dishes, scrolls sideways"). */
  readonly label = input.required<string>();
  /** A long table's frame height, so its header stays in view (it sticks inside the frame). */
  readonly maxHeight = input<string | null>(null);

  /**
   * A control the keyboard reaches inside a frame scrolled sideways is brought clear of the frame's edges, so its focus
   * ring is whole, and out from under the sticky first column (`revealFocused`).
   */
  reveal(event: FocusEvent): void {
    const target = event.target as HTMLElement;
    revealFocused(event.currentTarget as HTMLElement, target, () => {
      const cell = target.closest('td, th');
      const first = cell?.parentElement?.firstElementChild;
      return cell && first && first !== cell && target.closest('.cc-table-sticky-first') ? first.getBoundingClientRect().right : null;
    });
  }
}

@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- an attribute on the native element it keeps (D43)
  selector: 'table[ccTable]',
  template: '<ng-content />',
  host: { '[class]': 'classes()' }
})
export class TableComponent {
  readonly stickyFirst = input(false);
  readonly classes = computed(() => (this.stickyFirst() ? 'cc-table cc-table-sticky-first' : 'cc-table'));
}

export type SortDirection = 'ascending' | 'descending';

export interface SortState<K extends string> {
  key: K;
  direction: SortDirection;
}

/** Clicking a header sorts by it ascending; clicking it again turns the order around. */
export function nextSort<K extends string>(state: SortState<K> | null, key: K): SortState<K> {
  return state?.key === key && state.direction === 'ascending' ? { key, direction: 'descending' } : { key, direction: 'ascending' };
}

/** The `aria-sort` of a column: its direction when the table is sorted by it, else `none`. */
export function ariaSort<K extends string>(state: SortState<K> | null, key: K): SortDirection | 'none' {
  return state?.key === key ? state.direction : 'none';
}

/**
 * Rows sorted by one value, as a new array: text in the reader's order ignoring case and accents (Ș sorts with S),
 * numbers by size; ties keep their order.
 */
export function sortRows<T>(rows: readonly T[], value: (row: T) => string | number, direction: SortDirection): T[] {
  const sign = direction === 'ascending' ? 1 : -1;
  return [...rows].sort((a, b) => {
    const left = value(a);
    const right = value(b);
    const order = typeof left === 'number' && typeof right === 'number'
      ? left - right
      : String(left).localeCompare(String(right), undefined, { sensitivity: 'base', numeric: true });
    return order * sign;
  });
}

/** A column header that sorts: the header's words, and a chevron that shows the direction (none while unsorted). */
@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- an attribute on the native element it keeps (D43)
  selector: 'button[ccSortHeader]',
  imports: [IconComponent],
  template: `
    <ng-content />
    <cc-icon name="chevron" class="transition-transform duration-quick ease-out" [class.opacity-0]="direction() === 'none'"
      [class.rotate-180]="direction() === 'ascending'" />
  `,
  host: {
    type: 'button',
    class: 'inline-flex min-h-tap items-center gap-1 rounded px-1 -mx-1 font-semibold text-fg-muted hover:bg-sunken hover:text-fg',
    '(click)': 'sort.emit()'
  }
})
export class SortHeaderComponent {
  readonly direction = input<SortDirection | 'none'>('none');
  readonly sort = output<void>();
}
