import { Component, inject, input } from '@angular/core';
import { CsvTable, SAVE_FILE, csvBlob } from '../../core/export/csv';
import { IconComponent } from '../icon.component';
import { ButtonComponent } from './button.component';

/**
 * *Export CSV* (D51), in a table's toolbar on a staff page: saves what the table shows (`csvTable(...)` from the
 * page's rows). Disabled while there is nothing to export. `note` says what the file holds when it matters, beside the
 * button (the Counter's: it holds student names).
 */
@Component({
  selector: 'cc-export-csv',
  imports: [ButtonComponent, IconComponent],
  template: `
    <div class="flex flex-wrap items-center gap-x-3 gap-y-1">
      @if (note()) { <p class="text-sm text-fg-muted">{{ note() }}</p> }
      <button ccButton variant="secondary" type="button" [disabled]="!table().rows.length" (click)="export()">
        <cc-icon name="download" /><ng-container i18n="@@export.csv">Export CSV</ng-container>
      </button>
    </div>
  `,
  host: { class: 'block' }
})
export class ExportCsvComponent {
  readonly table = input.required<CsvTable>();
  readonly note = input('');
  private readonly save = inject(SAVE_FILE);

  export(): void {
    const table = this.table();
    this.save(table.fileName, csvBlob(table));
  }
}
