import { DemandForecast } from '../../core/models/api.models';

/** Which forecaster answered, in words (in the app's language, D57), by the forecast's `mode`. */
export const MODE_LABELS: Readonly<Record<DemandForecast['mode'], string>> = {
  ml: $localize`:@@forecast.mode.ml:SSA model (ML.NET)`,
  baseline: $localize`:@@forecast.mode.baseline:Baseline: the same weekday last week`,
  fake: $localize`:@@forecast.mode.fake:Test forecaster`
};

/** The seasonal-naive baseline's `model` name (D44): the accuracy route compares every forecaster with it. */
export const BASELINE_MODEL = 'seasonal-naive';

/** Which forecaster answered, in words, by its `model` name (`ssa-w10`, `seasonal-naive`, `fake`); another name as is. */
export function forecasterLabel(model: string): string {
  if (model.startsWith('ssa')) return MODE_LABELS.ml;
  if (model === BASELINE_MODEL) return MODE_LABELS.baseline;
  if (model === 'fake') return MODE_LABELS.fake;
  return model;
}
