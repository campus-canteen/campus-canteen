import { Location } from '@angular/common';
import { Component, DestroyRef, LOCALE_ID, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EMPTY, catchError, forkJoin, switchMap, take, takeWhile, timer } from 'rxjs';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { problemMessage } from '../../core/api/api-error';
import { Wallet, WalletEntry, WalletEntryKind } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatInstant, formatMenuDate } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { RonPipe, formatRon } from '../../shared/ui/ron.pipe';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { CardTopUpComponent } from './card-top-up.component';

/** Each kind of entry in words (R33). */
export const ENTRY_KIND: Readonly<Record<WalletEntryKind, string>> = {
  TopUp: $localize`:@@wallet.kind.topUp:Top-up at the counter`,
  Charge: $localize`:@@wallet.kind.charge:Order paid`,
  Refund: $localize`:@@wallet.kind.refund:Refund`,
  Payout: $localize`:@@wallet.kind.payout:Paid out at the counter`
};
const BY_CARD = $localize`:@@wallet.kind.card:Top-up by card`;

/** After a card payment: how often the balance is read again, and how many times, while the credit is on its way. */
const READ_AGAIN_MS = 2000;
const READ_AGAIN_TIMES = 5;

/**
 * The student's wallet at `/wallet` (UC-32, D66): the balance from the API and its history as a table, newest first,
 * one page of the API's (route 43) at a time with *Newer* and *Older*. A charge or refund links its order. Beside the
 * balance, a link to Spending (`/spending`, UC-40). Money comes in
 * at the counter (R34) or by card (R35, `cc-card-top-up`); a student with no wallet yet sees 0 and no entries, never an
 * error. A card is paid in the top-up's dialog (D81); only a bank's check that takes the whole page comes back with
 * `?topUp=done`, which is taken off the address, so a reload does not say it again. The credit comes from the API's
 * webhook, not from this page, so after a payment the balance is read again for a few seconds until it moves.
 */
@Component({
  selector: 'cc-wallet-page',
  imports: [RouterLink, ButtonComponent, CardTopUpComponent, RonPipe, TableFrameComponent, TableComponent],
  template: `
    <main class="mx-auto max-w-[900px] px-4 py-6 md:px-8 md:py-8">
      <h1 class="font-display text-page font-bold text-fg" i18n="@@wallet.title">Wallet</h1>
      <div aria-live="polite">
        @if (error()) { <div role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</div> }
        @if (paid()) { <div role="status" class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" data-paid i18n="@@wallet.cardDone">Payment done. Your balance shows it within seconds.</div> }
      </div>
      @if (wallet(); as current) {
        <!-- One frame (D80): what the wallet holds, and beside it from md what adds to it. -->
        <div class="mt-6 grid divide-y divide-rim rounded-lg border border-rim bg-surface md:grid-cols-2 md:divide-x md:divide-y-0">
        <section class="p-4 md:p-6" aria-labelledby="balance-title" data-balance>
          <h2 id="balance-title" class="text-sm font-semibold text-fg-muted" i18n="@@wallet.balance">Balance</h2>
          <!-- The link beside the balance wraps under it on a phone; its name never says the page's own name. -->
          <div class="mt-1 flex flex-wrap items-end justify-between gap-x-6 gap-y-1">
            <p class="font-display text-figure font-bold text-fg">{{ current.balance | ron }}</p>
            <a routerLink="/spending" class="flex min-h-tap items-center text-sm font-semibold text-fg underline underline-offset-2" data-spending-link i18n="@@wallet.spendingLink">See what you spent</a>
          </div>
          <p class="mt-4 max-w-prose text-sm leading-6 text-fg-muted" i18n="@@wallet.topUpHint">Top it up with cash at the counter: staff need your email. Choose <span class="font-semibold text-fg">My wallet</span> under <span class="font-semibold text-fg">Pay with</span> on your ticket to pay from it.</p>
        </section>
        <cc-card-top-up class="p-4 md:p-6" (started)="paid.set(false)" (closed)="toppedUp($event)" />
        </div>

        <h2 class="mt-10 font-display text-section font-bold text-fg" id="history-title" tabindex="-1" i18n="@@wallet.history">History</h2>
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
                      <span class="block font-semibold text-fg">{{ what(entry) }}</span>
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
  /** A card payment went through; the credit may still be on its way. */
  readonly paid = signal(inject(ActivatedRoute).snapshot.queryParamMap.get('topUp') === 'done');
  readonly pages = computed(() => {
    const wallet = this.wallet();
    return wallet ? Math.max(1, Math.ceil(wallet.totalCount / wallet.pageSize)) : 1;
  });

  constructor() {
    if (this.paid()) inject(Location).replaceState('/wallet');
    this.read(1);
  }

  /** Another page of the history; the focus goes to the history's heading, since the pressed button may be disabled now. */
  open(page: number): void {
    this.read(page, true);
  }

  /** The dialog closed: after a payment, or one that may have gone through, the balance is followed. */
  toppedUp(outcome: 'paid' | 'unsure' | 'left'): void {
    this.paid.set(outcome === 'paid');
    if (outcome !== 'left') this.readUntilCredited(this.wallet()?.balance ?? 0);
  }

  what(entry: WalletEntry): string {
    return entry.byCard ? BY_CARD : ENTRY_KIND[entry.kind];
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

  /** A failed read is left out: the page already shows a wallet. Another page of the history stays as it is. */
  private readUntilCredited(before: number): void {
    timer(READ_AGAIN_MS, READ_AGAIN_MS).pipe(
      take(READ_AGAIN_TIMES),
      switchMap(() => this.api.getMyWallet().pipe(catchError(() => EMPTY))),
      takeWhile(wallet => wallet.balance === before, true),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(wallet => {
      if (this.wallet()?.page === 1 && !this.loading()) this.wallet.set(wallet);
    });
  }

  private read(page: number, moveFocus = false): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({ settings: this.clock.load(), wallet: this.api.getMyWallet(page) }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ wallet }) => {
        this.wallet.set(wallet);
        this.loading.set(false);
        if (moveFocus) this.focus('#history-title');
        else if (this.paid()) this.readUntilCredited(wallet.balance);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.error.set(problemMessage(error, $localize`:@@wallet.loadFailed:Your wallet could not be loaded. Please try again.`));
      }
    });
  }
}
