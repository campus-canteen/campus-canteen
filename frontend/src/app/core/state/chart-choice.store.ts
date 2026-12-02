import { Injectable, signal } from '@angular/core';

/** Every form a chart can be shown in (D54); each chart offers the ones that fit its data, its default first. */
export type ChartForm =
  | 'bar' | 'donut' | 'pie' | 'stacked' | 'side-by-side' | 'percent' | 'share'
  | 'columns' | 'line' | 'lines' | 'fill' | 'difference';

/** Where a chart's chosen form is kept: `cc.chart.<chartId>`. */
export const CHART_KEY_PREFIX = 'cc.chart.';

/**
 * The form the viewer chose for each chart (item 12, D54), remembered per browser and per chart in localStorage, as the
 * rail's state is. Choosing a chart's default removes its key, so a browser that never chose keeps nothing. Where
 * storage is unavailable the choice lasts for the visit. A remembered form a chart no longer offers (fewer dishes than
 * *Share* needs, a period too long for *Columns*) gives the default, quietly; the remembered value stays for when it
 * fits again.
 */
@Injectable({ providedIn: 'root' })
export class ChartChoiceStore {
  /** This visit's choices, so a choice holds even when storage refused it, and reading it is a signal. */
  private readonly chosen = signal<Readonly<Record<string, string | null>>>({});

  /** The form to draw `chartId` in: the remembered one if `offered` holds it, else the first offered. Reads a signal. */
  form<T extends ChartForm>(chartId: string, offered: readonly T[]): T {
    const visit = this.chosen();
    const remembered = chartId in visit ? visit[chartId] : readStored(chartId);
    return offered.find(form => form === remembered) ?? offered[0];
  }

  /** Remembers `form` for `chartId`; the default (`offered[0]`) is remembered by removing the key. */
  choose(chartId: string, offered: readonly ChartForm[], form: ChartForm): void {
    const isDefault = form === offered[0];
    this.chosen.update(visit => ({ ...visit, [chartId]: isDefault ? null : form }));
    try {
      if (isDefault) localStorage.removeItem(CHART_KEY_PREFIX + chartId);
      else localStorage.setItem(CHART_KEY_PREFIX + chartId, form);
    } catch { /* storage unavailable: the choice lasts for this visit */ }
  }
}

function readStored(chartId: string): string | null {
  try {
    return localStorage.getItem(CHART_KEY_PREFIX + chartId);
  } catch {
    return null;
  }
}
