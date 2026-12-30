import { Component, input, signal } from '@angular/core';
import { ButtonComponent, ButtonSize, ButtonVariant } from '../../shared/ui/button.component';
import { DialogComponent } from '../../shared/ui/dialog.component';
import { ChangePasswordComponent } from './change-password.component';

/**
 * *Change password* and the dialog it opens (R26, PW3): in the student's Me, on the staff profile and in the staff
 * rail's account card. The form is made each time the dialog opens, so nothing typed stays behind when it closes.
 */
@Component({
  selector: 'cc-change-password-button',
  imports: [ButtonComponent, DialogComponent, ChangePasswordComponent],
  template: `
    <button ccButton [size]="size()" [variant]="variant()" type="button" class="whitespace-nowrap" (click)="open.set(true)" aria-haspopup="dialog" data-open-change-password i18n="@@password.change">Change password</button>
    <cc-dialog heading="Change password" i18n-heading="@@password.change" [open]="open()" (closed)="open.set(false)">
      @if (open()) { <cc-change-password class="mt-4" /> }
    </cc-dialog>
  `,
  host: { class: 'block' }
})
export class ChangePasswordButtonComponent {
  readonly size = input<ButtonSize>('md');
  readonly variant = input<ButtonVariant>('secondary');
  readonly open = signal(false);
}
