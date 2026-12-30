import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CardCheckout, PayOutWalletRequest, StartCardTopUpRequest, TopUpWalletRequest, Wallet, WalletMove } from '../models/api.models';

/** The wallet (D66): the student's own balance and history, and the counter's cash in and out (R34). */
@Injectable({ providedIn: 'root' })
export class WalletsApiService {
  private readonly http = inject(HttpClient);

  /** The signed-in student's balance and one page of entries, newest first (route 43; D42: the student is the cookie's). */
  getMyWallet(page = 1): Observable<Wallet> {
    return this.http.get<Wallet>('/api/v1/me/wallet', { params: { page } });
  }

  /** Opens a checkout for the signed-in student to pay a top-up by card in (route 46, R35); nothing is credited yet. */
  startCardTopUp(request: StartCardTopUpRequest): Observable<CardCheckout> {
    return this.http.post<CardCheckout>('/api/v1/me/wallet/card-top-ups', request);
  }

  /** Pays the fake provider's checkout, which has no card (route 48, Development only). */
  payDevCheckout(id: string): Observable<void> {
    return this.http.post<void>(`/api/v1/dev/checkout/${id}`, null);
  }

  /** Counter staff credit cash to a student's wallet, found by email (route 44, R34). */
  topUp(request: TopUpWalletRequest): Observable<WalletMove> {
    return this.http.post<WalletMove>('/api/v1/wallets/top-ups', request);
  }

  /** Counter staff hand a student's whole balance over in cash (route 45, R34). */
  payOut(request: PayOutWalletRequest): Observable<WalletMove> {
    return this.http.post<WalletMove>('/api/v1/wallets/payouts', request);
  }
}
