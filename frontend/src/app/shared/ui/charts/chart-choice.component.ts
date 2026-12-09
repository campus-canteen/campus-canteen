import { Component, ElementRef, computed, inject, input } from '@angular/core';
import { ChartChoiceStore, ChartForm } from '../../../core/state/chart-choice.store';
import { IconComponent } from '../../icon.component';

/** What the control says for each form, and its drawn icon (`cc-icon`). */
export const CHART_FORMS: Record<ChartForm, { label: string; icon: string }> = {
  bar: { label: $localize`:@@chart.form.bar:Bar`, icon: 'form-bar' },
  donut: { label: $localize`:@@chart.form.donut:Donut`, icon: 'form-donut' },
  pie: { label: $localize`:@@chart.form.pie:Pie`, icon: 'form-pie' },
  stacked: { label: $localize`:@@chart.form.stacked:Stacked`, icon: 'form-stacked' },
  'side-by-side': { label: $localize`:@@chart.form.sideBySide:Side by side`, icon: 'form-side-by-side' },
  percent: { label: $localize`:@@chart.form.percent:100 %`, icon: 'form-percent' },
  share: { label: $localize`:@@chart.form.share:Share`, icon: 'form-share' },
  columns: { label: $localize`:@@chart.form.columns:Columns`, icon: 'form-columns' },
  line: { label: $localize`:@@chart.form.line:Line`, icon: 'form-line' },
  lines: { label: $localize`:@@chart.form.lines:Lines`, icon: 'form-lines' },
  fill: { label: $localize`:@@chart.form.fill:Fill`, icon: 'form-fill' },
  difference: { label: $localize`:@@chart.form.difference:Difference`, icon: 'form-difference' }
};

let nextId = 0;

/**
 * *Show as* (item 12, D54): the forms a chart offers as a segmented control in its header, a `radiogroup` whose radios
 * are buttons with an icon and the form's name. The chosen one is the action fill; in a heading row under 30 rem (a
 * phone, a narrow card) only it keeps its name in view (the others' names, `.cc-form-name` in `styles.css`, stay for
 * screen readers and as a tip), so four forms fit in 360 px. Arrow keys move and
 * choose, as a radio group's do, and only the chosen radio is in the tab order. The choice goes to `ChartChoiceStore`
 * (remembered per browser); the page reads the form from there. Not shown when a chart offers one form.
 */
@Component({
  selector: 'cc-chart-choice',
  imports: [IconComponent],
  template: `
    @if (forms().length > 1) {
      <div class="flex flex-wrap items-center gap-x-2 gap-y-1">
        <span class="whitespace-nowrap text-sm text-fg-muted" [id]="labelId" i18n="@@chart.showAs">Show as</span>
        <!-- The frame does not clip (the segments' ends are rounded instead): the focus ring is drawn outside its segment. -->
        <div class="inline-flex rounded border border-rim-strong" role="radiogroup" [attr.aria-labelledby]="labelId"
             (keydown)="onKey($event)">
          @for (form of forms(); track form; let first = $first, last = $last) {
            <button type="button" role="radio" [attr.aria-checked]="form === current()" [tabindex]="form === current() ? 0 : -1"
                    [attr.title]="formLabel(form)" [attr.data-form]="form" (click)="choose(form)"
                    [class]="'relative inline-flex h-tap items-center gap-2 px-3 text-sm font-semibold transition-colors duration-quick ease-out focus-visible:z-10 ' +
                      (first ? 'rounded-l-[3px] ' : 'border-l border-rim-strong ') + (last ? 'rounded-r-[3px] ' : '') +
                      (form === current() ? 'bg-action text-on-action' : 'bg-surface text-fg hover:bg-sunken')">
              <cc-icon [name]="icon(form)" />
              <span [class]="form === current() ? '' : 'cc-form-name'">{{ formLabel(form) }}</span>
            </button>
          }
        </div>
      </div>
    }
  `,
  host: { class: 'block' }
})
export class ChartChoiceComponent {
  /** The chart's key in the store (`today-split`): what the choice is remembered under. */
  readonly chartId = input.required<string>();
  /** The forms this chart offers now, its default first. */
  readonly forms = input.required<readonly ChartForm[]>();

  private readonly store = inject(ChartChoiceStore);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly labelId = `cc-chart-choice-${++nextId}`;
  readonly current = computed(() => this.store.form(this.chartId(), this.forms()));

  formLabel(form: ChartForm): string {
    return CHART_FORMS[form].label;
  }

  icon(form: ChartForm): string {
    return CHART_FORMS[form].icon;
  }

  choose(form: ChartForm): void {
    this.store.choose(this.chartId(), this.forms(), form);
  }

  /** Arrow keys choose the next or previous form (wrapping round), Home and End the first and last; focus follows. */
  onKey(event: KeyboardEvent): void {
    const forms = this.forms();
    const at = forms.indexOf(this.current());
    const moves: Record<string, number> = {
      ArrowRight: (at + 1) % forms.length, ArrowDown: (at + 1) % forms.length,
      ArrowLeft: (at - 1 + forms.length) % forms.length, ArrowUp: (at - 1 + forms.length) % forms.length,
      Home: 0, End: forms.length - 1
    };
    if (!(event.key in moves)) return;
    event.preventDefault();
    const form = forms[moves[event.key]];
    this.choose(form);
    this.host.nativeElement.querySelector<HTMLElement>(`[data-form="${form}"]`)?.focus();
  }
}
