import { DailyReportSlot } from '../../core/models/api.models';
import { ChartForm } from '../../core/state/chart-choice.store';
import { ChartSpec, columnChart, fillColumns, lineChart } from '../../shared/ui/charts/chart-options';
import { ChartTheme } from '../../shared/ui/charts/chart-theme';

/** The forms the pickup windows' chart offers on Today and Reports (D54): columns over places first, the default. */
export const WINDOW_FORMS: readonly ChartForm[] = ['columns', 'line', 'fill'];

const TITLE = 'Orders booked per pickup window';

/**
 * The pickup windows' chart in the chosen form, the same on Today and on a day's report: *Columns* (bookings over the
 * places as a track), *Line* (booked and places as two lines) or *Fill* (booked as a share of the places, *Full* in
 * words). `now` is the window the API's clock is in (Today only), marked in every form: the strong step in the columns
 * and the fill, "(now)" on its axis label in the line, which has no column to mark. `windows` are in start order.
 */
export function windowChart(form: ChartForm, windows: DailyReportSlot[], theme: ChartTheme, now = -1): ChartSpec {
  const starts = windows.map(window => window.start.slice(0, 5));
  const booked = windows.map(window => window.booked);
  const places = windows.map(window => window.capacity);
  const marked = now >= 0 ? { highlight: now, highlightName: 'Window now' } : {};
  switch (form) {
    case 'line':
      return lineChart({
        title: TITLE,
        categories: starts.map((start, index) => (index === now ? `${start} (now)` : start)),
        series: [
          { name: 'Booked', values: booked, tone: 'series-1' },
          { name: 'Places', values: places, tone: 'reference', dashed: true }
        ],
        theme
      });
    case 'fill':
      return fillColumns({ title: TITLE, valueName: 'Booked', categories: starts, booked, places, theme, ...marked });
    default:
      return columnChart({ title: TITLE, valueName: 'Booked', categories: starts, values: booked, capacity: places, theme, ...marked });
  }
}
