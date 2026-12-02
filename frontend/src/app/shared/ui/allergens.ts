import { Allergen } from '../../core/models/api.models';

/** What a dish with no allergens entered shows: the manager entered none, which never means the dish has none (D49). */
export const NO_ALLERGENS = 'No allergens listed';

/** A dish's allergens as words for a sentence ("Gluten, Milk, Eggs"), or `NO_ALLERGENS` when none were entered. */
export function allergenWords(allergens: readonly Allergen[]): string {
  return allergens.length ? allergens.join(', ') : NO_ALLERGENS;
}
