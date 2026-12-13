import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { PayOutWalletRequest, TopUpWalletRequest, Wallet, WalletMove } from '../models/api.models';

/** The wallet (D66): the student's own balance and history, and the counter's cash in and out (R34). */
@Injectable({ providedIn: 'root' })
export class WalletsApiService {
  private readonly http = inject(HttpClient);

  /** The signed-in student's balance and one page of entries, newest first (route 43; D42: the student is the cookie's). */
  getMyWallet(page = 1): Observable<Wallet> {
    return this.http.get<Wallet>('/api/v1/me/wallet', { params: { page } });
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
