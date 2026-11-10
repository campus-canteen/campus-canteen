import { Injectable, computed, signal } from '@angular/core';
import { CartItem, Product } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly itemsState = signal<CartItem[]>([]);
  readonly items = this.itemsState.asReadonly();
  readonly count = computed(() => this.itemsState().reduce((sum, item) => sum + item.quantity, 0));
  readonly total = computed(() => this.itemsState().reduce((sum, item) => sum + item.product.price * item.quantity, 0));

  add(product: Product): void {
    this.itemsState.update(items => {
      const current = items.find(item => item.product.id === product.id);
      return current
        ? items.map(item => item.product.id === product.id ? { ...item, quantity: item.quantity + 1 } : item)
        : [...items, { product, quantity: 1 }];
    });
  }

  decrement(productId: string): void {
    this.itemsState.update(items => items
      .map(item => item.product.id === productId ? { ...item, quantity: item.quantity - 1 } : item)
      .filter(item => item.quantity > 0));
  }

  clear(): void { this.itemsState.set([]); }
}
