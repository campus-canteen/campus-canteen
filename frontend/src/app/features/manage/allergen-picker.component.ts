import { Component, input, model } from '@angular/core';
import { ALLERGENS, Allergen } from '../../core/models/api.models';
import { ChipComponent } from '../../shared/ui/chip.component';

/**
 * The EU's 14 allergens as toggle chips (D49, R22), in the list's order: the manager presses every allergen a dish
 * contains. `[(allergens)]` holds the chosen ones, always in the list's order, so what is sent matches what the API returns.
 * None chosen is allowed: students then read "No allergens listed", never that the dish has none.
 */
@Component({
  selector: 'cc-allergen-picker',
  imports: [ChipComponent],
  template: `
    <fieldset>
      <legend class="text-sm font-semibold text-fg">{{ legend() }}</legend>
      <p class="mt-1 text-sm text-fg-muted">Press every allergen the dish contains. With none pressed, students read “No allergens listed”.</p>
      <div class="mt-2 flex flex-wrap gap-2">
        @for (allergen of all; track allergen) {
          <button ccChip type="button" [pressed]="allergens().includes(allergen)" (click)="toggle(allergen)" [attr.data-allergen]="allergen">{{ allergen }}</button>
        }
      </div>
    </fieldset>
  `,
  host: { class: 'block' }
})
export class AllergenPickerComponent {
  readonly legend = input('Allergens');
  readonly allergens = model<Allergen[]>([]);
  readonly all = ALLERGENS;

  toggle(allergen: Allergen): void {
    const chosen = new Set(this.allergens());
    if (chosen.has(allergen)) chosen.delete(allergen);
    else chosen.add(allergen);
    this.allergens.set(ALLERGENS.filter(item => chosen.has(item)));
  }
}
