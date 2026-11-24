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

/** The Tailwind fill class for a tone (spelled out, so Tailwind finds every class in the source). */
export const FOOD_FILL: Record<FoodTone, string> = {
  soup: 'bg-soup',
  main: 'bg-main',
  side: 'bg-side',
  dessert: 'bg-dessert',
  none: 'bg-rim-strong'
};
