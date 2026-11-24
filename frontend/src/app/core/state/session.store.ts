import { Injectable, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, of, tap } from 'rxjs';
import { AuthApiService } from '../api/auth-api.service';
import { Account } from '../models/api.models';
import { CartStore } from './cart.store';

/**
 * Who is signed in, as the API last said (`GET /auth/me`, or the sign-in's answer). Held in memory only: the sign-in is
 * the HTTP-only cookie, which the UI never reads, so a reload asks the API again (D42).
 */
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly auth = inject(AuthApiService);
  private readonly cart = inject(CartStore);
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
        if (error instanceof HttpErrorResponse && error.status === 401) this.state.set(null);
        return of(null);
      })
    );
  }

  /** After a successful sign-in: the API's answer. */
  signedIn(account: Account): void {
    this.state.set(account);
  }

  /** The API said the sign-in ended (a 401 on another route). */
  ended(): void {
    this.state.set(null);
    this.cart.clear();
  }

  /** Signs out on the API (always 204), then forgets the account and empties the cart. */
  signOut(): Observable<void> {
    return this.auth.signOut().pipe(tap(() => this.ended()));
  }
}
