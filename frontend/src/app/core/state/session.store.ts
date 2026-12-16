import { Injectable, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, of, switchMap, tap } from 'rxjs';
import { AuthApiService } from '../api/auth-api.service';
import { Account } from '../models/api.models';
import { AllergenFilterStore } from './allergen-filter.store';
import { CartStore } from './cart.store';
import { NotificationsStore } from './notifications.store';
import { WalletStore } from './wallet.store';

/**
 * Who is signed in, as the API last said (`GET /auth/me`, or the sign-in's answer). Held in memory only: the sign-in is
 * the HTTP-only cookie, which the UI never reads, so a reload asks the API again (D42).
 */
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly auth = inject(AuthApiService);
  private readonly cart = inject(CartStore);
  private readonly allergenFilter = inject(AllergenFilterStore);
  private readonly wallet = inject(WalletStore);
  private readonly notifications = inject(NotificationsStore);
  /** `undefined` until the API was asked; `null` when nobody is signed in. */
  private readonly state = signal<Account | null | undefined>(undefined);
  readonly account = this.state.asReadonly();

  /** The signed-in account, asked from the API the first time; `null` when nobody is signed in. */
  current(): Observable<Account | null> {
    const known = this.state();
    if (known !== undefined) return of(known);
    return this.auth.getMe().pipe(
      tap(account => this.state.set(account)),
      catchError((error: unknown) => {
        // Only a 401 says nobody is signed in; any other failure is not remembered, so the next navigation asks again.
        // A 401 also forgets the allergen filter: a student who left without signing out never shows the next person
        // on this browser which allergens they avoid (D49).
        if (error instanceof HttpErrorResponse && error.status === 401) {
          this.state.set(null);
          this.allergenFilter.clear();
        }
        return of(null);
      })
    );
  }

  /** After a successful sign-in: the API's answer. */
  signedIn(account: Account): void {
    this.state.set(account);
  }

  /** The account's new name, after the profile saved it (R36): the account card and the rail show it at once. */
  renamed(name: string): void {
    const account = this.state();
    if (account) this.state.set({ ...account, name });
  }

  /**
   * The API said the sign-in ended (a 401 on another route): the cart, the wallet's balance, the unread count and the allergen filter are
   * forgotten here; the API keeps the cart (D60).
   */
  ended(): void {
    this.state.set(null);
    this.cart.reset();
    this.wallet.reset();
    this.notifications.reset();
    this.allergenFilter.clear();
  }

  /**
   * Sends a cart change still waiting to be saved, signs out on the API (always 204), then forgets the account and the
   * cart here; the API keeps the cart for the next sign-in (D60).
   */
  signOut(): Observable<void> {
    return this.cart.saveNow().pipe(switchMap(() => this.auth.signOut()), tap(() => this.ended()));
  }
}
