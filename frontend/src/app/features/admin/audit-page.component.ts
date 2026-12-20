import { Component, DestroyRef, LOCALE_ID, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { AuditApiService } from '../../core/api/audit-api.service';
import { problemMessage } from '../../core/api/api-error';
import { SAVE_FILE } from '../../core/export/csv';
import { AuditEntry, AuditLogPage } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { addDays, formatInstant } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { DELETED_ACCOUNT, auditText } from './audit-text';

/** How many canteen days the period covers when the page opens, today included. */
export const AUDIT_DEFAULT_DAYS = 30;

/**
 * The audit log for the administrator (R45, D78; routes 67 and 68): what staff did to dishes, menus, staff accounts,
 * students' accounts and wallets, newest first, one page of the API's at a time with *Newer* and *Older*. The period
 * starts as the last 30 days up to the API's today and is the API's to check; *Export CSV* saves the whole period through
 * `SAVE_FILE`. Two columns, the time under what happened, so the action stays in view on a phone.
 */
@Component({
  selector: 'cc-audit-page',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective, IconComponent, TableFrameComponent, TableComponent],
  template: `
    <main class="mx-auto max-w-[1100px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@nav.audit">Audit log</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted" i18n="@@audit.intro">What staff did to dishes, menus, staff accounts, students’ accounts and wallets. Nothing here is ever deleted or changed.</p>

      <!-- Show stays to be pressed again for another period: aria-disabled while its request runs, never disabled, which would drop the focus. -->
      <form (ngSubmit)="show()" novalidate class="mt-8 flex flex-wrap items-end gap-x-5 gap-y-4" data-audit-period>
        <cc-field label="From" i18n-label="@@field.from" class="w-52"><input ccInput type="date" name="from" [(ngModel)]="from"></cc-field>
        <cc-field label="To" i18n-label="@@field.to" class="w-52"><input ccInput type="date" name="to" [(ngModel)]="to"></cc-field>
        <button ccButton type="submit" class="aria-disabled:border-rim aria-disabled:bg-sunken aria-disabled:text-fg-muted" [disabled]="!complete()" [attr.aria-disabled]="loading() ? true : null" data-show>
          @if (loading()) { <ng-container i18n="@@reports.loading">Loading</ng-container> } @else { <ng-container i18n="@@audit.show">Show</ng-container> }
        </button>
        <button ccButton variant="secondary" type="button" (click)="download()" [disabled]="exporting() || !complete()" data-export>
          <cc-icon name="download" />@if (exporting()) { <ng-container i18n="@@forecastLog.downloading">Downloading</ng-container> } @else { <ng-container i18n="@@export.csv">Export CSV</ng-container> }
        </button>
      </form>

      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-6 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>

      <section aria-labelledby="audit-heading" class="mt-8">
        <h2 id="audit-heading" tabindex="-1" class="font-display text-2xl font-bold text-fg">
          <ng-container i18n="@@audit.heading">Staff actions</ng-container>
          @if (result(); as current) {&ngsp;<span class="font-normal text-fg-muted" data-audit-count>({{ count(current.totalCount) }})</span>}
        </h2>
        @if (!result() && loading()) {
          <p class="mt-4 text-sm text-fg-muted" i18n="@@audit.loading">Loading the audit log.</p>
        } @else if (result(); as current) {
          @if (!current.entries.length) {
            <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center" data-audit-empty>
              <p class="font-display text-xl font-bold text-fg" i18n="@@audit.none">No staff action in this period.</p>
              <p class="mt-1 text-sm text-fg-muted" i18n="@@audit.noneHint">Choose other days and press Show.</p>
            </div>
          } @else {
            <cc-table-frame class="mt-4" label="Staff actions" i18n-label="@@audit.heading">
              <table ccTable data-audit-entries>
                <thead>
                  <tr>
                    <th scope="col" i18n="@@wallet.what">What</th>
                    <th scope="col" i18n="@@audit.by">By</th>
                  </tr>
                </thead>
                <tbody>
                  @for (entry of current.entries; track entry.id) {
                    <tr [attr.data-entry]="entry.action">
                      <td class="min-w-[14rem]">
                        <span class="block font-semibold text-fg">{{ what(entry) }}</span>
                        <span class="block font-display text-fg-muted">{{ when(entry) }}</span>
                      </td>
                      <td>
                        <span class="block font-semibold text-fg">{{ entry.actor.name ?? deleted }}</span>
                        @if (entry.actor.email) { <span class="block whitespace-nowrap text-fg-muted">{{ entry.actor.email }}</span> }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </cc-table-frame>
            @if (pages() > 1) {
              <nav class="mt-4 flex flex-wrap items-center justify-between gap-3" aria-label="Audit log pages" i18n-aria-label="@@audit.pages">
                <button ccButton variant="secondary" type="button" (click)="open(current.page - 1)" [disabled]="loading() || current.page <= 1" data-newer i18n="@@wallet.newer">Newer</button>
                <p class="text-sm text-fg-muted" i18n="@@wallet.pageOf">Page {{ current.page }} of {{ pages() }}</p>
                <button ccButton variant="secondary" type="button" (click)="open(current.page + 1)" [disabled]="loading() || current.page >= pages()" data-older i18n="@@wallet.older">Older</button>
              </nav>
            }
          }
        }
      </section>
    </main>
  `
})
export class AuditPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly audit = inject(AuditApiService);
  private readonly clock = inject(CanteenClockStore);
  private readonly save = inject(SAVE_FILE);
  private readonly locale = inject(LOCALE_ID);
  private readonly focus = focusWhenRendered();
  readonly deleted = DELETED_ACCOUNT;

  /** The dates typed; the list shows the period of the last *Show*, which *Newer* and *Older* keep. */
  readonly from = signal('');
  readonly to = signal('');
  private shown = { from: '', to: '' };
  readonly result = signal<AuditLogPage | null>(null);
  readonly pages = computed(() => {
    const current = this.result();
    return current ? Math.max(1, Math.ceil(current.totalCount / current.pageSize)) : 1;
  });
  readonly complete = computed(() => this.from() !== '' && this.to() !== '');
  readonly loading = signal(false);
  readonly exporting = signal(false);
  readonly message = signal('');
  readonly error = signal('');

  constructor() {
    this.clock.load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      // Dates typed before the API answered stay (rule 8).
      next: settings => {
        if (!this.to()) this.to.set(settings.today);
        if (!this.from()) this.from.set(addDays(settings.today, 1 - AUDIT_DEFAULT_DAYS));
        this.show();
      },
      error: (error: unknown) => this.notify('', problemMessage(error, $localize`:@@audit.settingsFailed:The canteen settings could not be loaded. Choose both days and press Show.`))
    });
  }

  what(entry: AuditEntry): string {
    return auditText(entry, this.locale);
  }

  when(entry: AuditEntry): string {
    return formatInstant(entry.atUtc, this.clock.settings()?.timeZone ?? 'UTC');
  }

  count(total: number): string {
    return $localize`:@@students.count:${total}:count: in all`;
  }

  /** The typed period from its first page. A press while a read runs is ignored (the button is aria-disabled). */
  show(): void {
    if (this.loading() || !this.complete()) return;
    this.shown = { from: this.from(), to: this.to() };
    this.read(1);
  }

  /** Another page of the period shown; the focus goes to the list's heading, since the pressed button may be disabled now. */
  open(page: number): void {
    this.read(page, true);
  }

  download(): void {
    if (this.exporting() || !this.complete()) return;
    this.exporting.set(true);
    this.notify('');
    this.audit.export(this.from(), this.to()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: file => {
        this.exporting.set(false);
        this.save(file.fileName, file.blob);
        const name = file.fileName;
        this.notify($localize`:@@forecastLog.saved:Saved ${name}:name:.`);
      },
      error: (error: unknown) => {
        this.exporting.set(false);
        this.notify('', problemMessage(error, $localize`:@@audit.exportFailed:The audit log could not be exported. Try again.`));
      }
    });
  }

  /** One read at a time: Show ignores a press while one runs, and Newer and Older are disabled meanwhile. */
  private read(page: number, moveFocus = false): void {
    this.loading.set(true);
    this.audit.getLog(this.shown.from, this.shown.to, page).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: result => {
        this.loading.set(false);
        this.error.set('');
        this.result.set(result);
        if (moveFocus) this.focus('#audit-heading');
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.notify('', problemMessage(error, $localize`:@@audit.loadFailed:The audit log could not be loaded. Try again.`));
      }
    });
  }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.message.set(message);
    this.error.set(error);
  }
}
