import { DemandForecast } from '../../core/models/api.models';
import { plural } from '../../core/state/plural';

/** Which forecaster answered, in words (in the app's language, D57), by the forecast's `mode`. */
export const MODE_LABELS: Readonly<Record<DemandForecast['mode'], string>> = {
  ml: $localize`:@@forecast.mode.ml:SSA model (ML.NET)`,
  baseline: $localize`:@@forecast.mode.baseline:Baseline: the same weekday last week`,
  fake: $localize`:@@forecast.mode.fake:Test forecaster`
};

/** The seasonal-naive baseline's `model` name (D44): the accuracy route compares every forecaster with it. */
export const BASELINE_MODEL = 'seasonal-naive';

/** The seasonal median's `model` name (D73): `seasonal-median-<weeks>`, the weeks it takes the median over. */
const MEDIAN_MODEL = /^seasonal-median-(\d+)$/;

/**
 * Which forecaster answered, in words, by its `model` name (`ssa-w10-s60-rauto`, `seasonal-naive`, `seasonal-median-3`,
 * `fake`); another name as is. The median is a candidate of the backtest only (D73), never served so far.
 */
export function forecasterLabel(model: string): string {
  if (model.startsWith('ssa')) return MODE_LABELS.ml;
  if (model === BASELINE_MODEL) return MODE_LABELS.baseline;
  if (model === 'fake') return MODE_LABELS.fake;
  const median = MEDIAN_MODEL.exec(model);
  if (median) return medianLabel(Number(median[1]));
  return model;
}

/** The seasonal median in words, by how many weeks it looks back. */
function medianLabel(weeks: number): string {
  return plural(weeks, {
    one: $localize`:@@forecast.mode.median.one:Median: the same weekday last week`,
    few: $localize`:@@forecast.mode.median.few:Median: the same weekday over the last ${weeks}:weeks: weeks`,
    other: $localize`:@@forecast.mode.median.other:Median: the same weekday over the last ${weeks}:weeks: weeks`
  });
}
