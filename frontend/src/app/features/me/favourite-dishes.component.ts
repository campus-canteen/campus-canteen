import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { problemMessage } from '../../core/api/api-error';
import { FavouritesApiService } from '../../core/api/favourites-api.service';
import { FavouriteDish, Guid } from '../../core/models/api.models';
import { ButtonComponent } from '../../shared/ui/button.component';
import { categoryLabel } from '../../shared/ui/food';
import { focusWhenRendered } from '../../shared/ui/focus';
import { RonPipe } from '../../shared/ui/ron.pipe';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';

/** Accessible names that hold a dish's name: the visible word first (2.5.3). */
export const LABELS = {
  removeOf: (name: string) => $localize`:@@favourites.removeOf:Remove ${name}:name: from favourites`
};

/**
 * Me's *Favourite dishes* (R43, route 61): the dishes the student starred, newest first, each with *Remove* (route 63).
 * A dish the canteen does not offer now stays starred and says so. The menu shows the starred ones first.
 */
@Component({
  selector: 'cc-favourite-dishes',
  imports: [ButtonComponent, RonPipe, TableComponent, TableFrameComponent],
  template: `
    @if (loading()) {
      <p class="text-sm text-fg-muted" i18n="@@favourites.loading">Loading your favourite dishes.</p>
    } @else if (loadError()) {
      <p role="alert" class="text-sm font-semibold text-danger">{{ loadError() }}</p>
    } @else if (items().length === 0) {
      <p class="text-sm text-fg-muted" tabindex="-1" data-favourites-empty i18n="@@favourites.empty">No favourite dishes yet. Star a dish on the menu and it shows first there.</p>
    } @else {
      <cc-table-frame label="Favourite dishes" i18n-label="@@favourites.title">
        <table ccTable [stickyFirst]="true" data-favourites>
          <thead>
            <tr>
              <th scope="col" i18n="@@dishes.dish">Dish</th>
              <th scope="col" class="text-right" i18n="@@favourites.price">Price</th>
              <th scope="col" class="w-px"><span class="sr-only" i18n="@@orders.actions">Actions</span></th>
            </tr>
          </thead>
          <tbody>
            @for (dish of items(); track dish.menuItemId) {
              <tr [attr.data-favourite]="dish.menuItemId">
                <td>
                  <span class="block font-semibold text-fg">{{ dish.name }}</span>
                  <span class="block text-sm text-fg-muted">
                    {{ categoryLabel(dish.category) }}
                    @if (!dish.isActive) { &ngsp;<span class="ml-1 bg-sunken px-2 py-0.5 text-fg" data-not-offered i18n="@@favourites.notOffered">Not offered now</span> }
                  </span>
                </td>
                <td class="cc-num whitespace-nowrap font-display">{{ dish.price | ron }}</td>
                <td class="w-px">
                  <button ccButton size="sm" variant="quiet" type="button" class="whitespace-nowrap aria-disabled:text-fg-muted" [attr.aria-disabled]="busy() === dish.menuItemId || null"
                    [attr.aria-label]="labels.removeOf(dish.name)" (click)="remove(dish)" data-unstar i18n="@@action.remove">Remove</button>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </cc-table-frame>
    }
    <div aria-live="polite">
      @if (error()) { <p role="alert" class="mt-3 text-sm font-semibold text-danger" data-favourites-error>{{ error() }}</p> }
    </div>
  `,
  host: { class: 'block' }
})
export class FavouriteDishesComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly favourites = inject(FavouritesApiService);
  private readonly focus = focusWhenRendered();
  readonly labels = LABELS;
  readonly categoryLabel = categoryLabel;
  readonly items = signal<FavouriteDish[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal('');
  readonly error = signal('');
  /** The dish whose removal is on its way. */
  readonly busy = signal<Guid | null>(null);

  constructor() {
    this.favourites.getMine().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: favourites => {
        this.items.set(favourites.items);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(problemMessage(error, $localize`:@@favourites.loadFailed:Your favourite dishes could not be loaded. Try again.`));
      }
    });
  }

  /** Unstars the dish; its row goes, and the focus moves to the next row's *Remove*, the one before, or the empty note. */
  remove(dish: FavouriteDish): void {
    if (this.busy()) return;
    this.busy.set(dish.menuItemId);
    this.error.set('');
    this.favourites.unstar(dish.menuItemId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.busy.set(null);
        const list = this.items();
        const index = list.findIndex(item => item.menuItemId === dish.menuItemId);
        const rest = list.filter(item => item.menuItemId !== dish.menuItemId);
        const next = rest[Math.min(index, rest.length - 1)];
        this.items.set(rest);
        this.focus(next ? `[data-favourite="${next.menuItemId}"] [data-unstar]` : '[data-favourites-empty]');
      },
      error: (error: unknown) => {
        this.busy.set(null);
        this.error.set(problemMessage(error, $localize`:@@favourites.removeFailed:The dish could not be removed from your favourites. Try again.`));
      }
    });
  }
}
