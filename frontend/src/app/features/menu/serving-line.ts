import { DailyMenu, MenuDish, Product } from '../../core/models/api.models';
import { foodTone } from '../../shared/ui/food';

/** How far ahead a student can see published menus (D11: any published menu, until its own cutoff). */
export const DAYS_AHEAD = 14;

/** The order of the serving line: the food categories first, any other after them by name. */
const LINE_ORDER = ['soup', 'main', 'side', 'dessert', 'none'];

/** A dish the serving line can place: its category and name are all it reads. */
export type LineDish = Pick<MenuDish, 'category' | 'name'>;

export interface DishGroup<T extends LineDish = MenuDish> { category: string; dishes: T[] }

/** A menu's dishes with the portions left and the share one order may hold (R29): each entry joined to its dish; an entry whose dish is not among `products` is left out. */
export function dishesOf(menu: DailyMenu, products: Product[]): MenuDish[] {
  const byId = new Map(products.map(product => [product.id, product]));
  return menu.entries.flatMap(entry => {
    const product = byId.get(entry.menuItemId);
    return product ? [{ ...product, portionsLeft: entry.portionsLeft, portionsTotal: entry.portionsTotal, maxPerOrder: entry.maxPerOrder }] : [];
  });
}

/** Dishes as the serving line (D43): one group per category in `LINE_ORDER`, each sorted by name (README §8.5, rule 6). */
export function servingLine<T extends LineDish>(dishes: T[]): DishGroup<T>[] {
  const groups = new Map<string, T[]>();
  for (const dish of dishes) groups.set(dish.category, [...(groups.get(dish.category) ?? []), dish]);
  return [...groups.entries()]
    .map(([category, list]) => ({ category, dishes: [...list].sort((a, b) => a.name.localeCompare(b.name)) }))
    .sort((a, b) => LINE_ORDER.indexOf(foodTone(a.category)) - LINE_ORDER.indexOf(foodTone(b.category)) || a.category.localeCompare(b.category));
}

/**
 * The starred dishes first within each group (R43), the rest after them, each part in the group's own order; the groups
 * keep theirs. A star is the student's, so this is the UI's order only.
 */
export function starredFirst<T extends LineDish & { id: string }>(groups: DishGroup<T>[], starred: ReadonlySet<string>): DishGroup<T>[] {
  return groups.map(group => ({
    category: group.category,
    dishes: [...group.dishes.filter(dish => starred.has(dish.id)), ...group.dishes.filter(dish => !starred.has(dish.id))]
  }));
}

/** One category's portions on a menu, for the menu's hero band (UI5). */
export interface CategoryPortions { category: string; left: number; total: number }

/** The portions left and cooked per category, in serving-line order (`groups` from `servingLine`); a sold-out dish counts 0 left. */
export function portionsByCategory(groups: DishGroup[]): CategoryPortions[] {
  return groups.map(group => ({
    category: group.category,
    left: group.dishes.reduce((sum, dish) => sum + Math.max(0, dish.portionsLeft), 0),
    total: group.dishes.reduce((sum, dish) => sum + dish.portionsTotal, 0)
  }));
}
