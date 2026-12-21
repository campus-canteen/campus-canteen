import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BACKTEST_FORMS, ForecastBacktestComponent } from './forecast-backtest.component';
import { ChartChoiceStore } from '../../core/state/chart-choice.store';
import { ForecastBacktest } from '../../core/models/api.models';
import { SAVE_FILE } from '../../core/export/csv';
import { CHART_FACTORY, ChartHandle, ChartOptions } from '../../shared/ui/charts/echarts';
import { forecastBacktest } from '../../../testing/api-fakes';
import { SavedFile, csvLines, recordSaves, words } from '../../../testing/dom';

/** SSA served (`Ai:Provider = MlNet`) and missing more than the median, which missed least. */
const SSA_SERVED = forecastBacktest({
  served: 'ssa-w10-s60-rauto',
  models: [
    { model: 'ssa-w10-s60-rauto', mae: 36.71 },
    { model: 'seasonal-median-3', mae: 22.04 },
    { model: 'seasonal-naive', mae: 24.66 }
  ]
});

// The forecasters compared on past weeks (route 69, D73, Sprint 9 item 3): each one's error as a tile, which missed
// least in words, the weekly errors as lines or columns, and each week as a table exported as CSV.
describe('ForecastBacktestComponent', () => {
  let fixture: ComponentFixture<ForecastBacktestComponent>;
  let saved: SavedFile[];
  let drawn: ChartOptions[];
  const all = (selector: string) => Array.from(fixture.nativeElement.querySelectorAll(selector) as NodeListOf<HTMLElement>);
  const rows = () => all('table[data-backtest-weeks] tbody tr').map(words);
  const headers = () => all('table[data-backtest-weeks] thead th').map(words);
  const kpis = () => all('cc-kpi').map(kpi => `${kpi.querySelector('p')!.textContent!.trim()} ${kpi.querySelector('[data-kpi-value]')!.textContent!.trim()}`);
  const sentence = () => (fixture.nativeElement.querySelector('[data-backtest-summary]') as HTMLElement).textContent!.trim();
  const summary = () => fixture.nativeElement.querySelector(':scope > cc-chart [role="img"]').getAttribute('aria-label') as string;
  const series = () => (drawn.at(-1)!['series'] as { type: string; name: string; lineStyle?: { type: string } }[]);
  const show = (backtest: ForecastBacktest = forecastBacktest()) => {
    fixture.componentRef.setInput('backtest', backtest);
    fixture.detectChanges();
  };

  beforeEach(() => {
    saved = [];
    drawn = [];
    localStorage.clear();
    const fake = { setOption: (options: ChartOptions) => drawn.push(options), resize: () => {}, dispose: () => {} } as unknown as ChartHandle;
    TestBed.configureTestingModule({
      providers: [{ provide: CHART_FACTORY, useValue: () => fake }, { provide: SAVE_FILE, useValue: recordSaves(saved) }]
    });
    fixture = TestBed.createComponent(ForecastBacktestComponent);
  });

  it('given the baseline served, when shown, then a tile per forecaster gives its error to one decimal, the served one first', () => {
    show();

    expect(kpis()).toEqual([
      'Baseline: the same weekday last week 24.7',
      'SSA model (ML.NET) 36.7',
      'Median: the same weekday over the last 3 weeks 31.2'
    ]);
    expect(all('[data-backtest-model][data-served] cc-kpi p:first-child').map(words)).toEqual(['Baseline: the same weekday last week']);
  });

  it('given the served forecaster missed least, when shown, then the sentence says so and names it as served', () => {
    show();

    expect(sentence()).toBe('The forecaster served now missed least over these weeks.');
    expect(fixture.nativeElement.querySelector('[data-backtest-served]').textContent).toBe('Baseline: the same weekday last week');
  });

  it('given another forecaster missed least, when shown, then the sentence names it and says these weeks alone do not change the served one', () => {
    show(SSA_SERVED);

    expect(sentence()).toBe('Median: the same weekday over the last 3 weeks missed least over these weeks, by 22 portions a day. The forecaster served changes only when another beats the baseline over the longer evaluation, so these weeks alone do not change it.');
    expect(fixture.nativeElement.querySelector('[data-backtest-served]').textContent).toBe('SSA model (ML.NET)');
  });

  it('given two forecasters missed equally, when shown, then the served one, which is first, counts as missing least', () => {
    show(forecastBacktest({ models: [{ model: 'seasonal-naive', mae: 20 }, { model: 'seasonal-median-3', mae: 20 }] }));

    expect(sentence()).toBe('The forecaster served now missed least over these weeks.');
  });

  it('given weeks out of order, when shown, then the table lists them oldest first with each forecaster\'s error to one decimal', () => {
    const backtest = forecastBacktest();
    show({ ...backtest, weeks: [...backtest.weeks].reverse() });

    expect(headers()).toEqual(['Week of', 'Days', 'Baseline: the same weekday last week', 'SSA model (ML.NET)', 'Median: the same weekday over the last 3 weeks']);
    expect(rows()).toEqual(['Mon 19 Oct 5 20 30.4 25.3', 'Mon 26 Oct 4 30 44 38.5']);
    expect(words(fixture.nativeElement.querySelector('dl'))).toContain('Mon 19 Oct to Mon 26 Oct');
  });

  it('given a week without one forecaster\'s error, when shown, then its cell reads 0, never a gap', () => {
    show(forecastBacktest({ weeks: [{ weekOf: '2026-10-19', days: 5, errors: [{ model: 'seasonal-naive', mae: 20 }] }] }));

    expect(rows()).toEqual(['Mon 19 Oct 5 20 0 0']);
  });

  it('given the backtest, when drawn, then each forecaster is a line in words, the baseline dashed as the reference', () => {
    show();

    expect(summary()).toContain('Portions a day each forecaster missed by, week by week');
    expect(series().map(line => line.name)).toEqual(['Baseline: the same weekday last week', 'SSA model (ML.NET)', 'Median: the same weekday over the last 3 weeks']);
    expect(series().map(line => line.lineStyle?.type)).toEqual(['dashed', 'solid', 'solid']);
  });

  it('given Columns chosen, when drawn, then each forecaster is a bar series side by side', () => {
    TestBed.inject(ChartChoiceStore).choose('forecast-backtest', BACKTEST_FORMS, 'columns');

    show();

    expect(series().map(bar => bar.type)).toEqual(['bar', 'bar', 'bar']);
  });

  it('given four forecasters besides the baseline, when drawn, then the third and fourth repeat the hues dashed', () => {
    show(forecastBacktest({
      served: 'fake',
      models: [{ model: 'fake', mae: 1 }, { model: 'ssa-w10', mae: 2 }, { model: 'seasonal-median-3', mae: 3 }, { model: 'seasonal-median-5', mae: 4 }]
    }));

    expect(series().map(line => line.lineStyle?.type)).toEqual(['solid', 'solid', 'dashed', 'dashed']);
  });

  it('given the backtest, when Export CSV is pressed, then the file holds each week with the forecasters\' errors', async () => {
    show();

    (fixture.nativeElement.querySelector('cc-export-csv button') as HTMLButtonElement).click();

    expect(saved[0].fileName).toBe('campuscanteen-forecast-backtest-2026-10-19-2026-10-26.csv');
    expect(await csvLines(saved[0])).toEqual([
      'Week of,Days,Baseline: the same weekday last week,SSA model (ML.NET),Median: the same weekday over the last 3 weeks',
      '2026-10-19,5,20,30.4,25.3',
      '2026-10-26,4,30,44,38.5',
      ''
    ]);
  });
});
