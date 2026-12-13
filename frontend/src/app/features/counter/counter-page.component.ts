import { Component, DestroyRef, ElementRef, Injector, afterNextRender, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DOCUMENT, NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Observable, catchError, forkJoin, of, throwError } from 'rxjs';
import { DailyMenusApiService } from '../../core/api/daily-menus-api.service';
import { OrdersApiService } from '../../core/api/orders-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { DailyMenu, DayOrder } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { formatMenuDate, windowText } from '../../core/time/canteen-time';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { IconComponent } from '../../shared/icon.component';
import { DialogComponent } from '../../shared/ui/dialog.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { REDUCED_MOTION } from '../../shared/ui/motion';
import { orderIdFromQr } from '../../shared/ui/qr';
import { QrScannerComponent } from './qr-scanner.component';
import { CounterWindow, STATUS_LABEL, UNKNOWN_DISH, UNKNOWN_STUDENT, counterWindows, matchesStudent, paymentLabel, takesCash } from './counter';
import { WalletDeskComponent, WalletDeskMode } from './wallet-desk.component';
import { RonPipe } from '../../shared/ui/ron.pipe';

/** How often the counter asks the API again while it is open and seen (D51: a live page refreshes itself, CR1). */
export const COUNTER_REFRESH_MS = 30_000;

/** The day's orders as the export holds them: one row per order, its dishes in one cell. */
const ORDER_CSV: readonly CsvColumn<DayOrder>[] = [
  { header: $localize`:@@counter.csv.window:Window`, value: order => windowText(order.pickupStart, order.pickupEnd) },
  { header: $localize`:@@counter.student:Student`, value: order => order.studentName ?? UNKNOWN_STUDENT },
  { header: $localize`:@@order.dishes:Dishes`, value: order => order.lines.map(line => `${line.quantity} × ${line.name ?? UNKNOWN_DISH}`).join('; ') },
  { header: $localize`:@@orders.status:Status`, value: order => STATUS_LABEL[order.status] },
  { header: $localize`:@@counter.payment:Payment`, value: order => paymentLabel(order) },
  { header: $localize`:@@counter.csv.total:Total (RON)`, value: order => order.total }
];

/** What the counter says after an action (`act`): `done`, or the error in words. */
interface ActionMessages {
  done: string;
  fallback: string;
  formatError?: (error: unknown) => string;
}

/**
 * The counter (README §8.5, UC-06, UC-07, UC-19): today's orders by pickup window, the window being served first, to
 * hand each one out or mark it a no-show. Today and the time come from the API (D31); the search filters in the
 * browser, since the API sends the whole day. *No-show* shows once a window has ended by the API's clock, a hint only:
 * the API decides (R6, R7) and its refusal is shown. After every action the list is read again, so two counters see
 * each other's work on their next refresh. Each window is a table of its orders (D51, UI4), with its progress (orders
 * done, of its orders) as a bar in its header; *Export CSV* saves the whole day's orders by window, whatever the search
 * shows, and says beside the button that the file holds students' names. Every 30 s, while the tab is seen, the page
 * reads the day again quietly (CR1), but never while an action or another read runs or while someone types in the
 * search; *Updated* says when the list was last read, by the API's clock. *Scan ticket* (D64) opens the camera in a
 * dialog; a read ticket's order is shown (its window opened, the search cleared), outlined, scrolled to and its first
 * button focused, *Mark picked up* for an order to collect. A scan never marks anything: staff still press the button.
 * A code that is not ours, or an order not on today's list (read once more first, in case it was placed since), says so.
 * Each row says how the order is paid (R32): paid from the wallet, or the total to take in cash. *Top up* and *Pay out*
 * (R34, D66) open the wallet desk in a dialog, a student found by email.
 */
@Component({
  selector: 'cc-counter-page',
  imports: [FormsModule, NgTemplateOutlet, ButtonComponent, FieldComponent, InputDirective, IconComponent, TableFrameComponent, TableComponent, ExportCsvComponent, DialogComponent, QrScannerComponent, WalletDeskComponent, RonPipe],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <div class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@nav.counter">Counter</h1>
          @if (clock.day(); as day) {
            <p class="mt-2 text-base text-fg-muted" i18n="@@counter.intro"><span class="font-display font-semibold text-fg">{{ format(day.today) }}</span>. Hand out each order in its pickup window.</p>
          }
        </div>
        <div class="flex flex-wrap items-center gap-3">
          @if (updatedAt()) { <p class="text-sm text-fg-muted" data-updated i18n="@@counter.updated">Updated <span class="font-display">{{ updatedAt() }}</span>, refreshes every 30 seconds</p> }
          <!-- Always offered: a ticket scanned on a day without orders still gets its answer (not today's). -->
          <button ccButton type="button" class="whitespace-nowrap" (click)="scanning.set(true)" aria-haspopup="dialog" data-scan>
            <cc-icon name="scan" /><ng-container i18n="@@counter.scan">Scan ticket</ng-container>
          </button>
          <button ccButton variant="secondary" type="button" class="whitespace-nowrap" (click)="desk.set('topUp')" aria-haspopup="dialog" data-top-up>
            <cc-icon name="wallet" /><ng-container i18n="@@desk.topUp">Top up</ng-container>
          </button>
          <button ccButton variant="secondary" type="button" class="whitespace-nowrap" (click)="desk.set('payOut')" aria-haspopup="dialog" data-pay-out i18n="@@desk.payOut">Pay out</button>
          <button ccButton variant="secondary" type="button" (click)="load()" [disabled]="loading()">@if (loading()) { <ng-container i18n="@@counter.refreshing">Refreshing</ng-container> } @else { <ng-container i18n="@@counter.refresh">Refresh</ng-container> }</button>
        </div>
      </div>

      <div aria-live="polite">
        @if (error()) { <p role="alert" class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
        @if (success()) { <p role="status" class="mt-6 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ success() }}</p> }
      </div>

      @if (noMenu()) {
        <div class="mt-8 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
          <p class="font-display text-xl font-bold text-fg" i18n="@@counter.noMenu">No menu is published for today.</p>
          <p class="mt-1 max-w-prose text-sm text-fg-muted" i18n="@@counter.noMenuHint">There are no orders to hand out. The canteen manager publishes the menus.</p>
        </div>
      } @else if (orders(); as all) {
        <!-- Read out whole when a number changes (the 30 s refresh brought an order, or took one away): never the clock beside Refresh. -->
        <p class="mt-6 text-base text-fg-muted" aria-live="polite" aria-atomic="true" data-counts i18n="@@counter.counts"><span class="font-display font-semibold text-fg">{{ count('Placed') }}</span> to collect, <span class="font-display font-semibold text-fg">{{ count('PickedUp') }}</span> picked up, <span class="font-display font-semibold text-fg">{{ count('NoShow') }}</span> no-show.</p>

        @if (!all.length) {
          <div class="mt-6 rounded-lg border border-dashed border-rim-strong bg-surface p-8">
            <p class="font-display text-xl font-bold text-fg" i18n="@@counter.noOrders">No orders for today yet.</p>
            <p class="mt-1 max-w-prose text-sm text-fg-muted">
              @if (clock.day()?.todayClosed) { <ng-container i18n="@@counter.noOrdersClosed">Ordering for today has closed, and nobody ordered.</ng-container> }
              @else { <ng-container i18n="@@counter.noOrdersOpen">Students can still order. New orders show here by themselves.</ng-container> }
            </p>
          </div>
        } @else {
          @if (!count('Placed')) {
            <p class="mt-4 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok" i18n="@@counter.allDone">Every order is handed out or marked a no-show.</p>
          }

          <div class="mt-6 flex flex-wrap items-end justify-between gap-4">
            <cc-field label="Find a student" i18n-label="@@counter.search" hint="Type part of a name." i18n-hint="@@counter.searchHint" class="block w-full max-w-md">
              <input ccInput type="search" name="search" autocomplete="off" [(ngModel)]="search" (focus)="typing.set(true)" (blur)="typing.set(false)" />
            </cc-field>
            <cc-export-csv [table]="csv()" note="Holds students’ names: keep it inside the canteen." i18n-note="@@counter.csvNote" />
          </div>

          @for (window of shown(); track window.start) {
            @if (window.state === 'ended' && !searching()) {
              <details class="group mt-6 rounded-lg border border-rim bg-surface" data-window [open]="holdsFound(window)">
                <summary class="flex min-h-tap cursor-pointer flex-wrap items-center gap-x-3 gap-y-1 px-4 py-2">
                  <span class="whitespace-nowrap font-display text-lg font-bold text-fg">{{ windowLabel(window) }}</span>
                  <span class="text-sm text-fg-muted">
                    @if (window.toCollect) { <ng-container i18n="@@counter.endedToCollect">Ended, <span class="font-display font-semibold text-fg">{{ window.toCollect }}</span> still to collect</ng-container> }
                    @else { <ng-container i18n="@@counter.endedNothing">Ended, nothing left to collect</ng-container> }
                  </span>
                  <cc-icon name="chevron" class="ml-auto text-fg transition-transform duration-quick ease-out group-open:rotate-180" />
                </summary>
                <div class="border-t border-rim p-4">
                  <ng-container *ngTemplateOutlet="list; context: { $implicit: window }" />
                </div>
              </details>
            } @else {
              <section class="mt-8" [attr.aria-labelledby]="'window-' + window.start" data-window>
                <div class="flex flex-wrap items-center gap-x-3 gap-y-2">
                  <h2 [id]="'window-' + window.start" class="font-display text-2xl font-bold text-fg">{{ windowLabel(window) }}</h2>
                  @if (window.state === 'now') { <span class="rounded bg-sunken px-2 py-0.5 text-sm font-semibold text-fg" i18n="@@counter.now">Now</span> }
                  @else if (window.state === 'ended') { <span class="rounded bg-sunken px-2 py-0.5 text-sm font-semibold text-fg-muted" i18n="@@counter.ended">Ended</span> }
                  <span class="text-sm text-fg-muted" i18n="@@counter.toCollect"><span class="font-display font-semibold text-fg">{{ window.toCollect }}</span> to collect</span>
                  @if (window.orders.length) {
                    <!-- The window's progress: orders handed out or marked a no-show, of its orders; the words say it too. -->
                    <span class="flex w-full items-center gap-3 sm:ml-auto sm:w-auto" data-progress>
                      <span class="block h-2 w-full bg-sunken sm:w-40" aria-hidden="true">
                        <span class="block h-full rounded-r-sm bg-ok" [style.width.%]="done(window) / window.orders.length * 100"></span>
                      </span>
                      <span class="shrink-0 whitespace-nowrap text-sm text-fg-muted" i18n="@@counter.done"><span class="font-display font-semibold text-fg">{{ done(window) }}</span> of <span class="font-display">{{ window.orders.length }}</span> done</span>
                    </span>
                  }
                </div>
                <div class="mt-3"><ng-container *ngTemplateOutlet="list; context: { $implicit: window }" /></div>
              </section>
            }
          } @empty {
            <p class="mt-6 text-sm text-fg-muted" i18n="@@counter.noMatch">No order today is for a student named “{{ search().trim() }}”.</p>
          }
        }
      } @else if (loading()) {
        <p class="mt-8 text-sm text-fg-muted" i18n="@@counter.loading">Loading today’s orders.</p>
      }

      <cc-dialog [open]="scanning()" heading="Scan a ticket" i18n-heading="@@counter.scan.heading" (closed)="scanning.set(false)">
        <!-- Inside @if: projected content is created by this page even while the dialog is closed, which started the camera. -->
        @if (scanning()) { <cc-qr-scanner (scanned)="scanned($event)" /> }
      </cc-dialog>

      <cc-dialog [open]="desk() !== null" [heading]="deskHeading()" (closed)="desk.set(null)">
        @if (desk(); as mode) { <cc-wallet-desk [mode]="mode" (closed)="desk.set(null)" /> }
      </cc-dialog>
    </main>

    <ng-template #list let-window>
      @if (visible(window).length) {
        <cc-table-frame [label]="ordersFrom(window)">
          <table ccTable [stickyFirst]="true" data-orders>
            <thead>
              <tr>
                <th scope="col" i18n="@@counter.student">Student</th>
                <th scope="col" i18n="@@order.dishes">Dishes</th>
                <th scope="col" i18n="@@orders.status">Status</th>
                <th scope="col" i18n="@@counter.payment">Payment</th>
                <th scope="col"><span class="sr-only" i18n="@@orders.actions">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              @for (order of visible(window); track order.id) {
                <tr data-order [attr.data-order-id]="order.id" [attr.data-found]="found() === order.id ? '' : null">
                  <td class="min-w-[9rem] font-display text-base font-bold text-fg">{{ order.studentName ?? unknownStudent }}</td>
                  <td class="min-w-[11rem] text-base">
                    <ul class="space-y-0.5">
                      @for (line of order.lines; track line.menuItemId) {
                        <li><span class="font-display font-semibold">{{ line.quantity }}</span>&ngsp;{{ line.name ?? unknownDish }}</li>
                      }
                    </ul>
                  </td>
                  <td class="whitespace-nowrap"><span class="rounded px-2 py-0.5 font-semibold" [class]="statusClassOf(order)" data-status>{{ statusLabel[order.status] }}</span></td>
                  <td class="whitespace-nowrap" [attr.data-payment]="order.payment">
                    <span class="block font-semibold" [class.text-fg-muted]="!takesCash(order)">{{ paymentLabel(order) }}</span>
                    <span class="font-display" [class]="takesCash(order) ? 'text-lg font-bold text-fg' : 'text-fg-muted'">{{ order.total | ron }}</span>
                  </td>
                  <td class="w-px">
                    @if (order.status === 'Placed') {
                      <div class="flex flex-nowrap justify-end gap-2">
                        <button ccButton type="button" class="whitespace-nowrap" data-pick-up (click)="pickUp(order)" [disabled]="busy() !== null">@if (busy() === order.id) { <ng-container i18n="@@counter.saving">Saving</ng-container> } @else { <ng-container i18n="@@counter.pickUp">Mark picked up</ng-container> }</button>
                        @if (window.state === 'ended') {
                          <button ccButton variant="secondary" type="button" class="whitespace-nowrap" (click)="noShow(order)" [disabled]="busy() !== null" i18n="@@counter.noShow">Mark no-show</button>
                        }
                      </div>
                    } @else if (order.status === 'PickedUp' || order.status === 'NoShow') {
                      <div class="flex flex-nowrap justify-end gap-2">
                        <button ccButton variant="secondary" type="button" class="whitespace-nowrap" (click)="undo(order)" [disabled]="busy() !== null" [attr.aria-label]="busy() === order.id ? null : undoLabel(order)">
                          @if (busy() === order.id) { <ng-container i18n="@@counter.saving">Saving</ng-container> } @else { <ng-container i18n="@@counter.undo">Undo</ng-container> }
                        </button>
                      </div>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </cc-table-frame>
      } @else {
        <p class="text-sm text-fg-muted" i18n="@@counter.emptyWindow">No orders in this window.</p>
      }
    </ng-template>
  `
})
export class CounterPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly ordersApi = inject(OrdersApiService);
  private readonly menus = inject(DailyMenusApiService);
  protected readonly clock = inject(CanteenClockStore);
  protected readonly format = formatMenuDate;
  protected readonly statusLabel = STATUS_LABEL;
  protected readonly statusClass: Record<DayOrder['status'], string> = {
    Placed: 'bg-sunken text-fg', PickedUp: 'bg-ok-soft text-ok', NoShow: 'bg-sunken text-fg-muted', Cancelled: 'bg-sunken text-fg-muted'
  };

  readonly menu = signal<DailyMenu | null>(null);
  readonly orders = signal<DayOrder[] | null>(null);
  readonly noMenu = signal(false);
  readonly loading = signal(false);
  /** The order an action is being sent for; every action waits while one runs. */
  readonly busy = signal<string | null>(null);
  readonly error = signal('');
  readonly success = signal('');
  /** The search box, bound with [(ngModel)]. */
  readonly search = signal('');
  readonly searching = computed(() => this.search().trim() !== '');
  /** The search box has focus: someone is typing a name, so the 30 s refresh waits. */
  readonly typing = signal(false);
  /** The wallet desk's dialog (R34): which of its two jobs it is open for, or null when closed. */
  readonly desk = signal<WalletDeskMode | null>(null);
  readonly deskHeading = computed(() => this.desk() === 'payOut'
    ? $localize`:@@desk.payOutHeading:Pay out a wallet`
    : $localize`:@@desk.topUpHeading:Top up a wallet`);
  protected readonly paymentLabel = paymentLabel;
  protected readonly takesCash = takesCash;
  /** The scanner's dialog is open (D64). */
  readonly scanning = signal(false);
  /**
   * The order the last scan found: its row stays outlined, and its ended window open, until the next scan (clearing it
   * after *Mark picked up* would fold that window away under the staff's hands).
   */
  readonly found = signal<string | null>(null);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  private readonly reducedMotion = inject(REDUCED_MOTION);
  private readonly focus = focusWhenRendered();
  /** When the list was last read, by the API's clock ("12:41"). */
  readonly updatedAt = signal('');
  private readonly document = inject(DOCUMENT);
  /** Reads sent and not yet answered; only the last one sent may change the list. */
  private reads = 0;
  private lastRead = 0;
  /** The message of a failed read, cleared by the next read that succeeds. */
  private readError = '';

  readonly windows = computed<CounterWindow[]>(() => counterWindows(this.menu()?.slots ?? [], this.orders() ?? [], this.clock.nowSeconds()));
  /** While searching, only the windows holding a match (ended ones open too). */
  readonly shown = computed(() => this.searching() ? this.windows().filter(window => this.visible(window).length) : this.windows());
  /** The day's orders by window start (the API's order kept within a window), dated with the API's today. */
  readonly csv = computed(() => {
    const orders = [...(this.orders() ?? [])].sort((a, b) => a.pickupStart.localeCompare(b.pickupStart));
    return csvTable(csvFileName('counter', this.clock.day()?.today), ORDER_CSV, orders);
  });

  constructor() {
    this.load();
    const timer = setInterval(() => this.refresh(), COUNTER_REFRESH_MS);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  /**
   * The 30 s refresh: a quiet read (the button keeps saying Refresh, the banners stay), skipped while the tab is
   * hidden, an action or another read runs, or the search box has focus.
   */
  refresh(): void {
    if (this.document.visibilityState === 'hidden' || this.reads > 0 || this.busy() !== null || this.typing()) return;
    this.read(() => undefined, false);
  }

  visible(window: CounterWindow): DayOrder[] {
    return window.orders.filter(order => matchesStudent(order, this.search()));
  }

  /**
   * A status label's colours. The found row sits on `sunken`, the ground of three of the labels, so there they take the
   * panel's `surface` instead and still read as a label (QR1's shots).
   */
  statusClassOf(order: DayOrder): string {
    const colours = this.statusClass[order.status];
    return this.found() === order.id ? colours.replace('bg-sunken', 'bg-surface') : colours;
  }

  /** An ended window opens when it holds the order a scan found. */
  holdsFound(window: CounterWindow): boolean {
    const found = this.found();
    return found !== null && window.orders.some(order => order.id === found);
  }

  /**
   * A ticket read by the scanner (D64): the scanner closes, and the order is shown, or the page says why not. An id not
   * on the list may be an order placed since the last read, so the day is read once more before saying so.
   */
  scanned(text: string): void {
    this.scanning.set(false);
    this.found.set(null);
    const id = orderIdFromQr(text);
    if (id === null) {
      this.notify('', $localize`:@@counter.scan.notOurs:This code is not a CampusCanteen ticket.`);
      return;
    }
    const order = this.orderOf(id);
    if (order) { this.show(order); return; }
    this.notify('');
    this.read(() => {
      const again = this.orderOf(id);
      if (again) this.show(again);
      else if (!this.error()) this.notify('', $localize`:@@counter.scan.notToday:This ticket is not one of today’s orders. Check the day on the student’s ticket.`);
    });
  }

  private orderOf(id: string): DayOrder | undefined {
    return (this.orders() ?? []).find(order => order.id.toLowerCase() === id);
  }

  /** Shows a scanned order: clears the search, outlines its row, scrolls to it and focuses its first button. */
  private show(order: DayOrder): void {
    const name = order.studentName ?? UNKNOWN_STUDENT;
    this.search.set('');
    this.found.set(order.id);
    switch (order.status) {
      case 'Placed': this.notify($localize`:@@counter.scan.found:${name}:name:: order found. Press Mark picked up.`); break;
      case 'PickedUp': this.notify('', $localize`:@@counter.scan.alreadyPickedUp:${name}:name:: this order is already picked up.`); break;
      case 'NoShow': this.notify('', $localize`:@@counter.scan.alreadyNoShow:${name}:name:: this order is marked a no-show.`); break;
      case 'Cancelled': this.notify('', $localize`:@@counter.scan.cancelled:${name}:name:: this order is cancelled.`); break;
    }
    afterNextRender(() => {
      const row = this.host.nativeElement.querySelector<HTMLElement>(`[data-order-id="${order.id}"]`);
      row?.scrollIntoView?.({ block: 'center', behavior: this.reducedMotion() ? 'auto' : 'smooth' });
      row?.querySelector<HTMLButtonElement>('button')?.focus({ preventScroll: true });
    }, { injector: this.injector });
  }

  /** A window's orders handed out or marked a no-show. */
  done(window: CounterWindow): number {
    return window.orders.length - window.toCollect;
  }

  count(status: DayOrder['status']): number {
    return (this.orders() ?? []).filter(order => order.status === status).length;
  }

  protected readonly unknownStudent = UNKNOWN_STUDENT;
  protected readonly unknownDish = UNKNOWN_DISH;

  /** The window as its heading says it ("12:00 to 12:15"). */
  windowLabel(window: CounterWindow): string { return windowText(window.start, window.end); }

  /** The name of a window's table, for a keyboard reaching its frame. */
  ordersFrom(window: CounterWindow): string {
    const start = window.start.slice(0, 5);
    return $localize`:@@counter.ordersFrom:Orders from ${start}:start:`;
  }

  /** Refresh: today from the API's clock, then today's menu (for its windows) and orders together. */
  load(): void {
    this.notify('');
    this.read();
  }

  pickUp(order: DayOrder): void {
    const name = order.studentName;
    this.act(order, this.ordersApi.markPickedUp(order.id), {
      done: name ? $localize`:@@counter.pickedUp:${name}:name:: picked up.` : $localize`:@@counter.pickedUpUnnamed:The order is picked up.`,
      fallback: $localize`:@@counter.pickUpFailed:The order could not be marked picked up.`
    });
  }

  noShow(order: DayOrder): void {
    const name = order.studentName;
    this.act(order, this.ordersApi.markNoShow(order.id), {
      done: name ? $localize`:@@counter.markedNoShow:${name}:name:: marked a no-show.` : $localize`:@@counter.markedNoShowUnnamed:The order is marked a no-show.`,
      fallback: $localize`:@@counter.noShowFailed:The order could not be marked a no-show.`
    });
  }

  undoLabel(order: DayOrder): string {
    const name = order.studentName;
    return name
      ? $localize`:@@counter.undoFor:Undo for ${name}:name:`
      : $localize`:@@counter.undoUnnamed:Undo mark`;
  }

  undo(order: DayOrder): void {
    const name = order.studentName;
    this.act(order, this.ordersApi.undoMark(order.id), {
      done: name ? $localize`:@@counter.undone:${name}:name:: back to waiting.` : $localize`:@@counter.undoneUnnamed:The order is back to waiting.`,
      fallback: $localize`:@@counter.undoFailed:The mark could not be undone.`,
      formatError: error => this.undoError(error)
    });
  }

  private undoError(error: unknown): string {
    const code = problemCode(error);
    if (code === 'Order.InvalidTransition') {
      return $localize`:@@counter.undoInvalidTransition:The mark could not be undone. The order is no longer marked picked up or a no-show.`;
    }
    if (code === 'Order.NotOnMenuDate') {
      return $localize`:@@counter.undoNotOnMenuDate:The mark could not be undone. A mark can only be undone on the order’s own day.`;
    }
    return problemMessage(error, $localize`:@@counter.undoFailed:The mark could not be undone.`);
  }

  /**
   * Sends one action, shows its result, then reads the list again whatever the answer: `done` on success, otherwise
   * `formatError`'s message, by default the API's with `fallback`.
   */
  private act(order: DayOrder, request: Observable<void>, messages: ActionMessages): void {
    const { done, fallback, formatError = (error: unknown) => problemMessage(error, fallback) } = messages;
    this.busy.set(order.id);
    // The pressed button is replaced by the row's next one (Mark picked up by Undo, and back): the focus stays in the row.
    const settle = () => { this.busy.set(null); this.focus(`[data-order-id="${order.id}"] button`, { ifLost: true }); };
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.notify(done); this.read(settle); },
      error: (error: unknown) => { this.notify('', formatError(error)); this.read(settle); }
    });
  }

  /**
   * Reads the day. `shown` (Refresh, an action, the first load) makes the button say it is refreshing; the 30 s read is
   * quiet. An answer to a read that a later one overtook changes nothing, so it never undoes what an action showed.
   */
  private read(after: () => void = () => undefined, shown = true): void {
    const id = ++this.lastRead;
    this.reads++;
    if (shown) this.loading.set(true);
    const finish = () => {
      this.reads--;
      if (this.reads === 0) this.loading.set(false);
      after();
    };
    this.clock.load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: settings => forkJoin([this.menuOf(settings.today), this.ordersApi.getDay(settings.today)]).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: ([menu, day]) => {
          if (id === this.lastRead) {
            this.menu.set(menu);
            this.noMenu.set(menu === null && !day.items.length);
            this.orders.set(day.items);
            this.updatedAt.set(settings.nowLocal.slice(0, 5));
            if (this.readError && this.error() === this.readError) this.error.set('');
            this.readError = '';
          }
          finish();
        },
        error: (error: unknown) => this.failed(id, error, $localize`:@@counter.loadFailed:Today’s orders could not be loaded. Try Refresh.`, finish)
      }),
      error: (error: unknown) => this.failed(id, error, $localize`:@@counter.settingsFailed:The canteen settings could not be loaded. Try Refresh.`, finish)
    });
  }

  /** Today's menu, or null when none is published (`DailyMenu.NotFound` is an empty state, not an error). */
  private menuOf(date: string): Observable<DailyMenu | null> {
    return this.menus.getByDate(date).pipe(
      catchError((error: unknown) => problemCode(error) === 'DailyMenu.NotFound' ? of(null) : throwError(() => error)));
  }

  /** A failed read keeps the list already shown, under the message. */
  private failed(id: number, error: unknown, fallback: string, finish: () => void): void {
    if (id === this.lastRead) {
      this.readError = problemMessage(error, fallback);
      this.notify('', this.readError);
    }
    finish();
  }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.success.set(message);
    this.error.set(error);
  }
}
