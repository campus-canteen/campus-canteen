import { Component, DestroyRef, LOCALE_ID, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { problemMessage } from '../../core/api/api-error';
import { Wallet, WalletEntry, WalletEntryKind } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatInstant, formatMenuDate } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { RonPipe, formatRon } from '../../shared/ui/ron.pipe';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { focusWhenRendered } from '../../shared/ui/focus';

/** Each kind of entry in words (R33). */
export const ENTRY_KIND: Readonly<Record<WalletEntryKind, string>> = {
  TopUp: $localize`:@@wallet.kind.topUp:Top-up at the counter`,
  Charge: $localize`:@@wallet.kind.charge:Order paid`,
  Refund: $localize`:@@wallet.kind.refund:Refund`,
  Payout: $localize`:@@wallet.kind.payout:Paid out at the counter`
};

/**
 * The student's wallet at `/wallet` (UC-32, D66): the balance from the API and its history as a table, newest first,
 * one page of the API's (route 43) at a time with *Newer* and *Older*. A charge or refund links its order. Money comes in
 * at the counter (R34), so the page says so; a student with no wallet yet sees 0 and no entries, never an error.
 */
@Component({
  selector: 'cc-wallet-page',
  imports: [RouterLink, ButtonComponent, RonPipe, TableFrameComponent, TableComponent],
  template: `
    <main class="mx-auto max-w-[900px] px-4 py-6 md:px-8 md:py-10">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@wallet.title">Wallet</h1>
      <div aria-live="polite">
        @if (error()) { <div role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }
      </div>
      @if (wallet(); as current) {
        <section class="mt-8 rounded-lg border border-rim bg-surface p-6" aria-labelledby="balance-title" data-balance>
          <h2 id="balance-title" class="text-sm font-semibold text-fg-muted" i18n="@@wallet.balance">Balance</h2>
          <p class="mt-1 font-display text-5xl font-bold leading-none text-fg">{{ current.balance | ron }}</p>
          <p class="mt-4 max-w-prose text-sm leading-6 text-fg-muted" i18n="@@wallet.topUpHint">Top it up with cash at the counter: staff need your email. Choose <span class="font-semibold text-fg">My wallet</span> under <span class="font-semibold text-fg">Pay with</span> on your ticket to pay from it.</p>
        </section>

        <h2 class="mt-10 font-display text-2xl font-bold text-fg" id="history-title" tabindex="-1" i18n="@@wallet.history">History</h2>
        @if (current.entries.length) {
          <cc-table-frame class="mt-4" label="History" i18n-label="@@wallet.history">
            <!-- Two columns, the time under what happened: with one of its own, the amount was out of view on a phone. -->
            <table ccTable data-entries>
              <thead>
                <tr>
                  <th scope="col" i18n="@@wallet.what">What</th>
                  <th scope="col" class="text-right" i18n="@@wallet.amount">Amount</th>
                </tr>
              </thead>
              <tbody>
                @for (entry of current.entries; track entry.id) {
                  <tr [attr.data-entry]="entry.kind">
                    <td>
                      <span class="block font-semibold text-fg">{{ kind[entry.kind] }}</span>
                      <span class="block font-display text-fg-muted">{{ when(entry) }}</span>
                      @if (entry.orderId && entry.menuDate) {
                        <a [routerLink]="['/orders', entry.orderId]" class="inline-flex min-h-tap items-center whitespace-nowrap text-fg underline underline-offset-2" i18n="@@wallet.forOrder">Order for {{ day(entry.menuDate) }}</a>
                      }
                    </td>
                    <td class="cc-num whitespace-nowrap font-display font-bold" [class.text-ok]="entry.amount > 0">{{ signed(entry.amount) }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </cc-table-frame>
          @if (pages() > 1) {
            <nav class="mt-4 flex flex-wrap items-center justify-between gap-3" aria-label="History pages" i18n-aria-label="@@wallet.pages">
              <button ccButton variant="secondary" (click)="open(current.page - 1)" [disabled]="loading() || current.page <= 1" data-newer i18n="@@wallet.newer">Newer</button>
              <p class="text-sm text-fg-muted" i18n="@@wallet.pageOf">Page {{ current.page }} of {{ pages() }}</p>
              <button ccButton variant="secondary" (click)="open(current.page + 1)" [disabled]="loading() || current.page >= pages()" data-older i18n="@@wallet.older">Older</button>
            </nav>
          }
        } @else {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center">
            <p class="font-display text-xl font-bold text-fg" i18n="@@wallet.none">No money has moved yet.</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@wallet.noneHint">Top-ups, orders paid from the wallet and refunds show up here.</p>
          </div>
        }
        <a ccButton variant="secondary" routerLink="/" class="mt-8 no-underline" i18n="@@order.backToMenu">Back to menu</a>
      } @else if (loading()) {
        <div class="mt-8 rounded border border-rim bg-surface p-10 text-center text-sm text-fg-muted" role="status" i18n="@@wallet.loading">Loading your wallet…</div>
      }
    </main>
  `
})
export class WalletPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(WalletsApiService);
  private readonly clock = inject(CanteenClockStore);
  private readonly locale = inject(LOCALE_ID);
  private readonly focus = focusWhenRendered();
  readonly wallet = signal<Wallet | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly kind = ENTRY_KIND;
  readonly pages = computed(() => {
    const wallet = this.wallet();
    return wallet ? Math.max(1, Math.ceil(wallet.totalCount / wallet.pageSize)) : 1;
  });

  constructor() {
    this.read(1);
  }

  /** Another page of the history; the focus goes to the history's heading, since the pressed button may be disabled now. */
  open(page: number): void {
    this.read(page, true);
  }

  when(entry: WalletEntry): string {
    return formatInstant(entry.createdAtUtc, this.clock.settings()?.timeZone ?? 'UTC');
  }

  day(date: string): string {
    return formatMenuDate(date);
  }

  /** "+20,00 RON" for money in, "−12,50 RON" (a minus sign) for money out. */
  signed(amount: number): string {
    const ron = formatRon(Math.abs(amount), this.locale);
    return amount > 0 ? `+${ron}` : amount < 0 ? `−${ron}` : ron;
  }

  private read(page: number, moveFocus = false): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({ settings: this.clock.load(), wallet: this.api.getMyWallet(page) }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ wallet }) => {
        this.wallet.set(wallet);
        this.loading.set(false);
        if (moveFocus) this.focus('#history-title');
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.error.set(problemMessage(error, $localize`:@@wallet.loadFailed:Your wallet could not be loaded. Please try again.`));
      }
    });
  }
}
