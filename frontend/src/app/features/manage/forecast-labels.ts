import { DemandForecast } from '../../core/models/api.models';

/** Which forecaster answered, in words, by the forecast's `mode`. */
export const MODE_LABELS: Readonly<Record<DemandForecast['mode'], string>> = {
  ml: 'SSA model (ML.NET)',
  baseline: 'Baseline: the same weekday last week',
  fake: 'Test forecaster'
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
