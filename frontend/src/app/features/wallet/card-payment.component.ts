import { Component, DestroyRef, ElementRef, LOCALE_ID, afterNextRender, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { CardCheckout } from '../../core/models/api.models';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { formatRon } from '../../shared/ui/ron.pipe';
import { CardFields, OPEN_CARD_FIELDS } from './card-fields';

/**
 * Paying one checkout, in the top-up's dialog (R35, D81): Stripe's card fields and the email Stripe asks for, which the
 * person types and only Stripe is told. With Development's fake provider (no publishable key) there is no card, only the
 * button. `paid` says the payment went through, not that the wallet has it: that is the webhook's.
 */
@Component({
  selector: 'cc-card-payment',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <form class="mt-2 grid gap-4" (ngSubmit)="pay()">
      @if (checkout().publishableKey) {
        <p class="text-sm leading-6 text-fg-muted" i18n="@@card.safe">You type your card into Stripe’s own fields, so the canteen never sees it.</p>
        <cc-field label="Email" i18n-label="@@field.email" hint="Stripe asks for it. The canteen does not send yours." i18n-hint="@@card.emailHint">
          <input ccInput type="email" name="email" autocomplete="email" [ngModel]="email()" (ngModelChange)="email.set($event)">
        </cc-field>
        @if (state() === 'opening') { <p role="status" class="text-sm text-fg-muted" i18n="@@card.loading">Loading the card fields…</p> }
        <div #fields data-card-fields></div>
      } @else {
        <p class="text-sm leading-6 text-fg-muted" data-card-fake i18n="@@card.fake">Development: no card is asked for, and the payment always succeeds.</p>
      }
      <div aria-live="polite">
        @if (error()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-3 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>
      <button ccButton type="submit" size="lg" [disabled]="!ready()" data-card-confirm>
        @if (state() === 'paying') { <ng-container i18n="@@card.paying">Paying</ng-container> }
        @else { <ng-container i18n="@@card.payAmount">Pay {{ total() }}</ng-container> }
      </button>
    </form>
  `
})
export class CardPaymentComponent {
  private readonly api = inject(WalletsApiService);
  private readonly openFields = inject(OPEN_CARD_FIELDS);
  private readonly locale = inject(LOCALE_ID);
  private readonly host = viewChild<ElementRef<HTMLElement>>('fields');
  private cardFields: CardFields | null = null;
  private gone = false;
  readonly checkout = input.required<CardCheckout>();
  readonly amount = input.required<number>();
  readonly paid = output<void>();
  readonly email = signal('');
  readonly error = signal('');
  readonly state = signal<'opening' | 'ready' | 'paying' | 'failed'>('opening');
  readonly total = computed(() => formatRon(this.amount(), this.locale));
  readonly ready = computed(() => this.state() === 'ready' && (!this.checkout().publishableKey || this.email().trim() !== ''));

  constructor() {
    afterNextRender(() => void this.open());
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      this.cardFields?.destroy();
    });
  }

  async pay(): Promise<void> {
    if (!this.ready()) return;
    this.state.set('paying');
    this.error.set('');
    let refused: string | null;
    try {
      refused = await this.confirm();
    } catch {
      refused = $localize`:@@card.unsure:The payment could not be confirmed. Look at your balance before you try again.`;
    }
    if (this.gone) return;
    if (refused === null) {
      this.paid.emit();
      return;
    }
    this.error.set(refused);
    this.state.set('ready');
  }

  private async confirm(): Promise<string | null> {
    if (this.cardFields) return this.cardFields.confirm(this.email().trim());
    await firstValueFrom(this.api.payDevCheckout(this.checkout().clientSecret), { defaultValue: null });
    return null;
  }

  private async open(): Promise<void> {
    const host = this.host()?.nativeElement;
    if (!host) {
      this.state.set('ready');
      return;
    }
    try {
      const fields = await this.openFields(host, this.checkout());
      if (this.gone) {
        fields.destroy();
        return;
      }
      this.cardFields = fields;
      this.state.set('ready');
    } catch {
      this.state.set('failed');
      this.error.set($localize`:@@card.fieldsFailed:The card fields could not be loaded. Nothing was paid. Close this window and try again.`);
    }
  }
}
