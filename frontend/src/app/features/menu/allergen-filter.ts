import { Allergen } from '../../core/models/api.models';

export { readAvoided } from '../../core/state/allergen-filter.store';

/**
 * Whether a dish listing `dishAllergens` is hidden when the student avoids `avoided` (D49, R22).
 * A dish with no allergens listed (`[]`) is never hidden: "no allergens listed" means the canteen entered none,
 * never that the dish is safe.
 */
export function hidesDish(dishAllergens: readonly Allergen[], avoided: readonly Allergen[]): boolean {
  if (!dishAllergens.length || !avoided.length) return false;
  return dishAllergens.some(allergen => avoided.includes(allergen));
}
