import { Injectable, computed, signal } from '@angular/core';
import { CartItem, MenuDish } from '../models/api.models';

/** The student's cart for one menu day. It never holds more of a dish than the portions left (R4). */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly itemsState = signal<CartItem[]>([]);
  readonly items = this.itemsState.asReadonly();
  readonly count = computed(() => this.itemsState().reduce((sum, item) => sum + item.quantity, 0));
  readonly total = computed(() => this.itemsState().reduce((sum, item) => sum + item.product.price * item.quantity, 0));

  quantityOf(dishId: string): number {
    return this.itemsState().find(item => item.product.id === dishId)?.quantity ?? 0;
  }

  canAdd(dish: MenuDish): boolean {
    return this.quantityOf(dish.id) < dish.portionsLeft;
  }

  add(dish: MenuDish): void {
    if (!this.canAdd(dish)) return;
    this.itemsState.update(items => {
      const current = items.find(item => item.product.id === dish.id);
      return current
        ? items.map(item => item.product.id === dish.id ? { ...item, quantity: item.quantity + 1 } : item)
        : [...items, { product: dish, quantity: 1 }];
    });
  }

  decrement(dishId: string): void {
    this.itemsState.update(items => items
      .map(item => item.product.id === dishId ? { ...item, quantity: item.quantity - 1 } : item)
      .filter(item => item.quantity > 0));
  }

  clear(): void { this.itemsState.set([]); }
}
