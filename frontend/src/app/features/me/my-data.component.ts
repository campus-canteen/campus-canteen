import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemMessage } from '../../core/api/api-error';
import { SAVE_FILE } from '../../core/export/csv';
import { IconComponent } from '../../shared/icon.component';
import { ButtonComponent } from '../../shared/ui/button.component';

/**
 * *Download my data* (D68, route 51): everything the canteen stores about the student, as the API's JSON file. Fetched
 * with the sign-in cookie and saved through `SAVE_FILE`, never a bare link, so a refusal shows here (EX2).
 */
@Component({
  selector: 'cc-my-data',
  imports: [ButtonComponent, IconComponent],
  template: `
    <button ccButton variant="secondary" type="button" (click)="download()" [disabled]="busy()" data-download-data>
      <cc-icon name="download" />
      @if (busy()) { <ng-container i18n="@@me.data.preparing">Preparing the file</ng-container> } @else { <ng-container i18n="@@me.data.download">Download my data</ng-container> }
    </button>
    <div aria-live="polite">
      @if (message()) { <p role="status" class="mt-3 text-sm font-semibold text-ok">{{ message() }}</p> }
      @if (error()) { <p role="alert" class="mt-3 text-sm font-semibold text-danger">{{ error() }}</p> }
    </div>
  `,
  host: { class: 'block' }
})
export class MyDataComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly save = inject(SAVE_FILE);
  readonly busy = signal(false);
  readonly message = signal('');
  readonly error = signal('');

  download(): void {
    if (this.busy()) return;
    this.busy.set(true);
    this.message.set('');
    this.error.set('');
    this.accounts.getMyData().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: file => {
        this.busy.set(false);
        this.save(file.fileName, file.blob);
        this.message.set($localize`:@@me.data.saved:Your data is saved as ${file.fileName}:file:.`);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(problemMessage(error, $localize`:@@me.data.failed:Your data could not be downloaded. Try again.`));
      }
    });
  }
}
