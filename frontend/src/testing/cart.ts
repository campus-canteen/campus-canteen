import { HttpTestingController } from '@angular/common/http/testing';
import { CartLine, IsoDate, IsoTime, MenuDish } from '../app/core/models/api.models';
import { CartStore } from '../app/core/state/cart.store';

/**
 * Answers the cart's `GET /api/v1/cart?date=` (route 35, D60) with the saved `lines` and window; no lines is no cart.
 * Returns the request, to assert on.
 */
export function answerCart(http: HttpTestingController, date: IsoDate, lines: CartLine[] = [], pickupStart: IsoTime | null = null) {
  const request = http.expectOne(r => r.url === '/api/v1/cart' && r.params.get('date') === date);
  request.flush({ date, pickupStart, lines });
  return request;
}

/**
 * Makes `cart` the one for `date` holding `items` (each dish with its quantity) as the API saved them, without a change
 * of the student's, so no save is waiting afterwards. The dishes are also the day's menu.
 */
export function loadCart(
  cart: CartStore, http: HttpTestingController, date: IsoDate, items: [MenuDish, number][] = [], pickupStart: IsoTime | null = null
): void {
  cart.forDate(date, items.map(([dish]) => dish));
  answerCart(http, date, items.map(([dish, quantity]) => ({ menuItemId: dish.id, quantity })), pickupStart);
}
