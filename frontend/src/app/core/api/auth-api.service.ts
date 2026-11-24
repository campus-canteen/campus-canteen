import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Account, SignInRequest } from '../models/api.models';

/** Signing in and out and who is signed in (D42). The sign-in cookie is HTTP-only: the browser sends it, the UI never reads it. */
@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);

  /**
   * Sets the cookie; 401 `Account.InvalidCredentials` for any wrong part, and for the administrator with the right
   * password 401 `Account.CodeRequired` when its code is missing or wrong (R17).
   */
  signIn(request: SignInRequest): Observable<Account> {
    return this.http.post<Account>('/api/v1/auth/sign-in', request);
  }

  /** Clears the cookie; always 204. */
  signOut(): Observable<void> {
    return this.http.post<void>('/api/v1/auth/sign-out', null);
  }

  /** The signed-in account; 401 `Auth.SignInRequired` without a valid cookie. */
  getMe(): Observable<Account> {
    return this.http.get<Account>('/api/v1/auth/me');
  }
}
