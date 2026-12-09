import { InjectionToken } from '@angular/core';
import { BarChart, CustomChart, LineChart, PieChart } from 'echarts/charts';
import type { BarSeriesOption, CustomSeriesOption, LineSeriesOption, PieSeriesOption } from 'echarts/charts';
import { AriaComponent, GridComponent, TooltipComponent } from 'echarts/components';
import type { AriaComponentOption, GridComponentOption, TooltipComponentOption } from 'echarts/components';
import { init, use } from 'echarts/core';
import type { ComposeOption } from 'echarts/core';
import { UniversalTransition } from 'echarts/features';
import { SVGRenderer } from 'echarts/renderers';

/**
 * The only file that loads ECharts (D51): Apache ECharts 6.1.0, tree-shaken to the series and components our option
 * builders use, drawn as SVG. A chart type or component not registered here does not draw. The legend is ours, in HTML
 * (`cc-chart`), so ECharts' legend component is not loaded. The pie series and the universal transition, which morphs
 * one form of a chart into another when the viewer switches it, came with D54 (about 12 kB transferred together).
 */
use([BarChart, LineChart, PieChart, CustomChart, GridComponent, TooltipComponent, AriaComponent, UniversalTransition, SVGRenderer]);

/** Every option an option builder may return: only the registered series and components. */
export type ChartOptions = ComposeOption<
  BarSeriesOption | LineSeriesOption | PieSeriesOption | CustomSeriesOption |
  GridComponentOption | TooltipComponentOption | AriaComponentOption
>;

/** What `cc-chart` needs of a chart: an ECharts instance, or a fake in a spec. */
export interface ChartHandle {
  setOption(options: ChartOptions, settings: { notMerge: boolean }): void;
  resize(): void;
  dispose(): void;
  /** Puts the tooltip away (Escape, WCAG 1.4.13). */
  dispatchAction(action: { type: 'hideTip' }): void;
  /** ECharts' `finished`: every animation of the last draw has ended (a pie's labels come in then, D54). */
  on(event: 'finished', handler: () => void): void;
  off(event: 'finished', handler: () => void): void;
}

export type ChartFactory = (element: HTMLElement) => ChartHandle;

/** Creates a chart in an element: ECharts with the SVG renderer. Specs provide a fake. */
export const CHART_FACTORY = new InjectionToken<ChartFactory>('CHART_FACTORY', {
  providedIn: 'root',
  factory: () => element => init(element, null, { renderer: 'svg' })
});
