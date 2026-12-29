import { Component, input, output } from '@angular/core';
import { ALLERGENS, Allergen } from '../../core/models/api.models';
import { ALLERGEN_NAMES } from '../../shared/ui/allergens';
import { IconComponent } from '../../shared/icon.component';

/**
 * The EU's 14 allergens as real checkboxes styled as chips, for the student's menu filter (D49, Sprint 7 item 4).
 * Kept separate from the manager's `AllergenPickerComponent`, which uses toggle buttons and dish-entry copy.
 * Checking an allergen hides dishes that list it; dishes with no allergens listed are never hidden.
 */
@Component({
  selector: 'cc-allergen-filter',
  imports: [IconComponent],
  template: `
    <div [class]="framed() ? 'rounded-lg border border-rim bg-surface p-4' : ''">
      <fieldset>
        <legend class="text-sm font-semibold text-fg" i18n="@@menu.filter.legend">Hide dishes that list these allergens</legend>
        <p class="mt-1 text-sm text-fg-muted" i18n="@@menu.filter.hint">Dishes with no allergens listed stay shown.</p>
        <div class="mt-3 flex flex-wrap gap-2">
          @for (allergen of all; track allergen) {
            <label class="relative inline-flex min-h-tap cursor-pointer select-none items-center gap-2 rounded border px-3 text-sm font-semibold transition-colors duration-quick ease-out has-[:focus-visible]:outline has-[:focus-visible]:outline-2 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-fg"
              [class]="isAvoided(allergen) ? 'border-action bg-action text-on-action' : 'border-rim-strong/60 bg-surface text-fg hover:bg-sunken'"
              [attr.data-allergen]="allergen">
              <input type="checkbox" class="absolute inset-0 m-0 h-full w-full cursor-pointer appearance-none opacity-0 focus-visible:outline-none"
                [checked]="isAvoided(allergen)" (change)="toggleAllergen.emit(allergen)">
              @if (isAvoided(allergen)) { <cc-icon name="check" class="pointer-events-none shrink-0" /> }
              <span class="pointer-events-none">{{ names[allergen] }}</span>
            </label>
          }
        </div>
      </fieldset>
    </div>
  `,
  host: { class: 'block' }
})
export class AllergenFilterComponent {
  readonly avoided = input<readonly Allergen[]>([]);
  /** Its own panel (over the menu); false inside a page's section, which already has one (Me). */
  readonly framed = input(true);
  readonly toggleAllergen = output<Allergen>();
  readonly all = ALLERGENS;
  readonly names = ALLERGEN_NAMES;

  isAvoided(allergen: Allergen): boolean {
    return this.avoided().includes(allergen);
  }
}
