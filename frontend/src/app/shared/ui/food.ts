/** The four food colours (D43). A category the canteen adds later has no colour of its own: it shows in steel. */
export type FoodTone = 'soup' | 'main' | 'side' | 'dessert' | 'none';

/** The food colour of a dish category, matched case-insensitively ("Soup", "soups", "Main course"...). */
export function foodTone(category: string): FoodTone {
  const name = category.trim().toLowerCase();
  if (name.startsWith('soup')) return 'soup';
  if (name.startsWith('main')) return 'main';
  if (name.startsWith('side')) return 'side';
  if (name.startsWith('dessert')) return 'dessert';
  return 'none';
}

/** The four categories the canteen starts with, named in the app's language (D57). */
const KNOWN_CATEGORIES: Readonly<Record<string, string>> = {
  soup: $localize`:@@category.soup:Soup`,
  main: $localize`:@@category.main:Main`,
  side: $localize`:@@category.side:Side`,
  dessert: $localize`:@@category.dessert:Dessert`
};

/**
 * A dish category as the UI shows it: exactly *Soup*, *Main*, *Side* or *Dessert* (case and surrounding spaces ignored)
 * in the app's language, any other category as the manager typed it. Display only: data, the API and the CSV exports
 * keep the typed value, and the colour still comes from `foodTone`.
 */
export function categoryLabel(category: string): string {
  return Object.hasOwn(KNOWN_CATEGORIES, category.trim().toLowerCase()) ? KNOWN_CATEGORIES[category.trim().toLowerCase()] : category;
}

/** The Tailwind fill class for a tone (spelled out, so Tailwind finds every class in the source). */
export const FOOD_FILL: Record<FoodTone, string> = {
  soup: 'bg-soup',
  main: 'bg-main',
  side: 'bg-side',
  dessert: 'bg-dessert',
  none: 'bg-rim-strong'
};
