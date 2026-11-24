import { DishWeight, Guid } from '../../core/models/api.models';

/** A chosen dish's part of a date's forecast total, for the Menus page (D45). */
export interface DishShare {
  menuItemId: Guid;
  name: string;
  portions: number;
  /** True when the dish has no history (`daysServed` 0): it gets an average dish's share, a guess. */
  isNew: boolean;
}

/**
 * The forecast's total for a date split over the dishes being chosen, by the weights the API returned (D45), the way the
 * API splits a published menu: each part rounded down, then the portions left one each to the largest remainders (the
 * first on a tie), so the parts add up to the total; equal parts when every weight is 0. A dish the API sent no weight
 * for is an average dish (1.0). Display only: it never fills in a form (R10).
 */
export function splitForecast(total: number, dishes: readonly { id: Guid; name: string }[], weights: readonly DishWeight[]): DishShare[] {
  const byId = new Map(weights.map(weight => [weight.menuItemId, weight]));
  const ordered = [...dishes].sort((a, b) => a.name.localeCompare(b.name));
  const values = ordered.map(dish => byId.get(dish.id)?.weight ?? 1);
  const sum = values.reduce((a, b) => a + b, 0);
  const exact = values.map(value => (sum > 0 ? (total * value) / sum : total / values.length));
  const parts = exact.map(Math.floor);
  const left = total - parts.reduce((a, b) => a + b, 0);
  exact
    .map((value, i) => ({ i, remainder: value - parts[i] }))
    .sort((a, b) => b.remainder - a.remainder || a.i - b.i)
    .slice(0, left)
    .forEach(({ i }) => parts[i]++);
  return ordered.map((dish, i) => ({ menuItemId: dish.id, name: dish.name, portions: parts[i], isNew: (byId.get(dish.id)?.daysServed ?? 0) === 0 }));
}
