import { Injectable, inject, signal } from '@angular/core';
import { WalletsApiService } from '../api/wallets-api.service';

/**
 * The signed-in student's wallet balance in RON as the API last said it (route 43, D66), for the ticket's *Pay with*
 * hint (R33: the API still decides). A page that shows the ticket calls `load()` when it opens, so the balance is the
 * one after the last order or top-up. `null` until it answers, and when it could not be read: the wallet option is then
 * not offered. Forgotten on sign-out (`reset`), so the next person on the browser never sees it.
 */
@Injectable({ providedIn: 'root' })
export class WalletStore {
  private readonly api = inject(WalletsApiService);
  private readonly balanceState = signal<number | null>(null);
  private readonly failedState = signal(false);
  /** Counts the reads, so only the last one sent may change the balance. */
  private reads = 0;

  readonly balance = this.balanceState.asReadonly();
  /** True when the last read failed. */
  readonly failed = this.failedState.asReadonly();

  load(): void {
    const read = ++this.reads;
    this.api.getMyWallet().subscribe({
      next: wallet => {
        if (read !== this.reads) return;
        this.balanceState.set(wallet.balance);
        this.failedState.set(false);
      },
      error: () => {
        if (read !== this.reads) return;
        this.balanceState.set(null);
        this.failedState.set(true);
      }
    });
  }

  reset(): void {
    this.reads++;
    this.balanceState.set(null);
    this.failedState.set(false);
  }
}
