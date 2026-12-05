import { Allergen } from '../../core/models/api.models';

/**
 * Each of the EU's 14 allergens in the app's language (D57). The API's values (`Gluten`, `Milk`...) stay the keys the
 * UI sends and receives; only what a person reads is translated.
 */
export const ALLERGEN_NAMES: Record<Allergen, string> = {
  Gluten: $localize`:@@allergen.Gluten:Gluten`,
  Crustaceans: $localize`:@@allergen.Crustaceans:Crustaceans`,
  Eggs: $localize`:@@allergen.Eggs:Eggs`,
  Fish: $localize`:@@allergen.Fish:Fish`,
  Peanuts: $localize`:@@allergen.Peanuts:Peanuts`,
  Soybeans: $localize`:@@allergen.Soybeans:Soybeans`,
  Milk: $localize`:@@allergen.Milk:Milk`,
  Nuts: $localize`:@@allergen.Nuts:Nuts`,
  Celery: $localize`:@@allergen.Celery:Celery`,
  Mustard: $localize`:@@allergen.Mustard:Mustard`,
  Sesame: $localize`:@@allergen.Sesame:Sesame`,
  Sulphites: $localize`:@@allergen.Sulphites:Sulphites`,
  Lupin: $localize`:@@allergen.Lupin:Lupin`,
  Molluscs: $localize`:@@allergen.Molluscs:Molluscs`
};

/** What a dish with no allergens entered shows: the manager entered none, which never means the dish has none (D49). */
export const NO_ALLERGENS = $localize`:@@allergen.none:No allergens listed`;

/** A dish's allergens as words for a sentence ("Gluten, Milk, Eggs"), or `NO_ALLERGENS` when none were entered. */
export function allergenWords(allergens: readonly Allergen[]): string {
  return allergens.length ? allergens.map(allergen => ALLERGEN_NAMES[allergen]).join(', ') : NO_ALLERGENS;
}
