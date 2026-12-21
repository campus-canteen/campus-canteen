import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ACCURACY_FORMS, ForecastAccuracyComponent, difference, oneDecimal } from './forecast-accuracy.component';
import { ChartChoiceStore, ChartForm } from '../../core/state/chart-choice.store';
import { ChartOptions } from '../../shared/ui/charts/echarts';
import { forecasterLabel } from './forecast-labels';
import { ForecastAccuracy } from '../../core/models/api.models';
import { SAVE_FILE } from '../../core/export/csv';
import { CHART_FACTORY, ChartHandle } from '../../shared/ui/charts/echarts';
import { forecastAccuracy } from '../../../testing/api-fakes';
import { SavedFile, csvLines, recordSaves, words } from '../../../testing/dom';

/** SSA answered and did better than the baseline on two days. */
const SSA = forecastAccuracy({
  model: 'ssa-w10', forecastMae: 4.5, forecastMape: 2.96875, baselineMae: 8.04, baselineMape: 5.3,
  days: [
    { date: '2026-10-30', ordered: 140, forecast: 143, baseline: 150 },
    { date: '2026-10-29', ordered: 160, forecast: 154, baseline: 151 }
  ]
});

// How accurate the forecast has been (route 31, D52, step FA2): the errors as tiles and in words, ordered against the
// forecast as a line chart and a table, exported as CSV; the baseline drawn and counted only when another forecaster
// answered, since otherwise its numbers are the forecast's (D44).
describe('ForecastAccuracyComponent', () => {
  let fixture: ComponentFixture<ForecastAccuracyComponent>;
  let saved: SavedFile[];
  let drawn: ChartOptions[];
  const all = (selector: string) => Array.from(fixture.nativeElement.querySelectorAll(selector) as NodeListOf<HTMLElement>);
  const rows = () => all('table[data-accuracy-days] tbody tr').map(words);
  const headers = () => all('table[data-accuracy-days] thead th').map(words);
  const kpis = () => all('cc-kpi').map(kpi => `${kpi.querySelector('p')!.textContent!.trim()} ${kpi.querySelector('[data-kpi-value]')!.textContent!.trim()}`);
  const sentence = () => (fixture.nativeElement.querySelector('[data-accuracy-summary]') as HTMLElement).textContent!.trim();
  const summary = () => fixture.nativeElement.querySelector(':scope > cc-chart [role="img"]').getAttribute('aria-label') as string;
  const show = (accuracy: ForecastAccuracy = forecastAccuracy()) => {
    fixture.componentRef.setInput('accuracy', accuracy);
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
    fixture = TestBed.createComponent(ForecastAccuracyComponent);
  });

  it('given the baseline answered, when shown, then three tiles give the days checked and the forecast\'s errors to one decimal', () => {
    show();

    expect(kpis()).toEqual(['Days checked 3', 'Off by, portions a day 6.3', 'Off by, % of ordered 4.3']);
  });

  it('given the baseline answered, when shown, then the sentence says the forecast is the baseline and names it', () => {
    show();

    expect(sentence()).toBe('One working day ahead, the forecast was off by 6.3 portions a day on average, 4.3\u00a0% of the portions ordered. The baseline answered, so the forecast and the baseline are the same here.');
    expect(fixture.nativeElement.querySelector('[data-accuracy-forecaster]').textContent).toBe('Baseline: the same weekday last week');
    expect(words(fixture.nativeElement.querySelector('dl'))).toContain('Days checked Wed 28 Oct to Fri 30 Oct');
  });

  it('given the baseline answered, when shown, then the chart and the table have no second, identical baseline', () => {
    show();

    expect(summary()).toBe('Portions ordered and forecast one working day ahead: Wed 28 Oct: ordered 150, forecast 140; Thu 29 Oct: ordered 160, forecast 163; Fri 30 Oct: ordered 140, forecast 146.');
    expect(headers()).toEqual(['Day', 'Ordered', 'Forecast', 'Difference']);
    expect(rows()).toEqual(['Wed 28 Oct 150 140 −10', 'Thu 29 Oct 160 163 +3', 'Fri 30 Oct 140 146 +6']);
  });

  it('given SSA answered, when shown, then the baseline\'s errors are two more tiles and the sentence compares them', () => {
    show(SSA);

    expect(kpis()).toEqual(['Days checked 2', 'Off by, portions a day 4.5', 'Off by, % of ordered 3', 'Baseline off by, portions 8', 'Baseline off by, % 5.3']);
    expect(sentence()).toBe('One working day ahead, the forecast was off by 4.5 portions a day on average, 3\u00a0% of the portions ordered; the baseline by 8, 5.3\u00a0%. The forecast did better than the baseline.');
    expect(fixture.nativeElement.querySelector('[data-accuracy-forecaster]').textContent).toBe('SSA model (ML.NET)');
  });

  it('given SSA answered, when shown, then the chart and the table add the baseline, the days oldest first', () => {
    show(SSA);

    expect(summary()).toBe('Portions ordered and forecast one working day ahead: Thu 29 Oct: ordered 160, forecast 154, baseline 151; Fri 30 Oct: ordered 140, forecast 143, baseline 150.');
    expect(headers()).toEqual(['Day', 'Ordered', 'Forecast', 'Difference', 'Baseline', 'Baseline difference']);
    expect(rows()).toEqual(['Thu 29 Oct 160 154 −6 151 −9', 'Fri 30 Oct 140 143 +3 150 +10']);
  });

  const verdicts: [string, number, string][] = [
    ['the baseline\'s error is smaller', 3.2, 'The baseline did better than the forecast.'],
    ['both round to the same error', 4.54, 'Both did as well.']
  ];
  for (const [when, baselineMae, verdict] of verdicts) {
    it(`given SSA answered and ${when}, when shown, then the sentence says so`, () => {
      show({ ...SSA, baselineMae });

      expect(sentence()).toContain(verdict);
    });
  }

  it('given the days, when Export CSV is pressed, then the file of the days checked holds each with the forecast and the baseline', async () => {
    show(SSA);

    (fixture.nativeElement.querySelector('cc-export-csv button') as HTMLButtonElement).click();

    expect(saved[0].fileName).toBe('campuscanteen-forecast-accuracy-2026-10-29-2026-10-30.csv');
    expect(await csvLines(saved[0])).toEqual(['Date,Ordered,Forecast,Baseline', '2026-10-29,160,154,151', '2026-10-30,140,143,150', '']);
  });

  describe('the chart\'s form, the viewer\'s (D54, CH3; Show as is in the page\'s heading)', () => {
    const chosen = (form: ChartForm) => TestBed.inject(ChartChoiceStore).choose('forecast-accuracy', ACCURACY_FORMS, form);
    const drawnSeries = () => (drawn.at(-1)!['series'] as { type: string; name: string }[]).map(series => `${series.type} ${series.name}`);

    it('given Difference is chosen, when shown, then each day is the forecast less the portions ordered, above or below zero', () => {
      chosen('difference');

      show();

      expect(summary()).toBe('Forecast less the portions ordered, one working day ahead: Wed 28 Oct \u221210 (forecast fewer), Thu 29 Oct +3 (forecast more), Fri 30 Oct +6 (forecast more).');
      expect(rows()).toEqual(['Wed 28 Oct 150 140 \u221210', 'Thu 29 Oct 160 163 +3', 'Fri 30 Oct 140 146 +6']);
    });

    it('given Columns is chosen and SSA answered, when shown, then ordered, forecast and baseline are columns side by side', () => {
      chosen('columns');

      show(SSA);

      expect(drawnSeries()).toEqual(['bar Ordered', 'bar Forecast', 'bar Baseline']);
      expect(summary()).toBe('Portions ordered and forecast one working day ahead: Thu 29 Oct: ordered 160, forecast 154, baseline 151; Fri 30 Oct: ordered 140, forecast 143, baseline 150.');
    });

    it('given Columns is chosen and the baseline answered, when shown, then there is no second, identical baseline column', () => {
      chosen('columns');

      show();

      expect(drawnSeries()).toEqual(['bar Ordered', 'bar Forecast']);
    });
  });
});

describe('difference', () => {
  const cases: [number, number, string][] = [[143, 140, '+3'], [154, 160, '−6'], [150, 150, '0']];
  for (const [forecast, ordered, shown] of cases) {
    it(`given ${forecast} forecast and ${ordered} ordered, when shown, then it reads ${shown}`, () => {
      expect(difference(forecast, ordered)).toBe(shown);
    });
  }
});

describe('oneDecimal', () => {
  it('given the API\'s unrounded error, when shown, then it keeps one decimal', () => {
    expect(oneDecimal(6.34647732223855)).toBe(6.3);
  });
});

describe('forecasterLabel', () => {
  const cases: [string, string][] = [
    ['ssa-w10', 'SSA model (ML.NET)'],
    ['seasonal-naive', 'Baseline: the same weekday last week'],
    ['fake', 'Test forecaster'],
    ['seasonal-median-3', 'Median: the same weekday over the last 3 weeks'],
    ['seasonal-median-1', 'Median: the same weekday last week'],
    ['seasonal-median-x', 'seasonal-median-x'],
    ['holt-winters', 'holt-winters']
  ];
  for (const [model, label] of cases) {
    it(`given the model ${model}, when named, then it reads ${label}`, () => {
      expect(forecasterLabel(model)).toBe(label);
    });
  }
});
