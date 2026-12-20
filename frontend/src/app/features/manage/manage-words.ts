/**
 * The words the manager's pages share (Today, the day and period reports, the window chart, Forecast and its accuracy),
 * in the app's language (D57): the portions' states and the forecast's columns, as KPI
 * labels, table headers, export headers and chart series, each one id wherever it shows (a template marks the same id
 * with `i18n`). The `…Lower` forms go mid-sentence or in a chart's hole ("48 cooked").
 */
export const MANAGE_WORDS = {
  ordered: $localize`:@@manage.ordered:Ordered`,
  toCollect: $localize`:@@manage.toCollect:To collect`,
  pickedUp: $localize`:@@manage.pickedUp:Picked up`,
  noShow: $localize`:@@manage.noShow:No-show`,
  turnedAway: $localize`:@@manage.turnedAway:Turned away`,
  /** Sprint 9 item 2: portions cooked that no order took; with the no-shows', the wasted portions. */
  leftover: $localize`:@@manage.leftover:Leftover`,
  wasted: $localize`:@@manage.wasted:Wasted`,
  /** What the no-shows' portions were ordered at, in RON. */
  noShowValue: $localize`:@@manage.noShowValue:No-show value`,
  left: $localize`:@@manage.left:Left`,
  cooked: $localize`:@@manage.cooked:Cooked`,
  booked: $localize`:@@manage.booked:Booked`,
  window: $localize`:@@manage.window:Window`,
  dish: $localize`:@@dishes.dish:Dish`,
  places: $localize`:@@chart.places:Places`,
  portionsPerDish: $localize`:@@manage.portionsPerDish:Portions per dish`,
  cookedLower: $localize`:@@manage.cookedLower:cooked`,
  orderedLower: $localize`:@@manage.orderedLower:ordered`,
  soldOutLower: $localize`:@@manage.soldOutLower:sold out`,
  date: $localize`:@@menus.csv.date:Date`,
  day: $localize`:@@orders.day:Day`,
  portions: $localize`:@@manage.portions:Portions`,
  forecast: $localize`:@@manage.forecast:Forecast`,
  baseline: $localize`:@@manage.baseline:Baseline`,
  likelyRange: $localize`:@@chart.likelyRange:Likely range`,
  likelyLow: $localize`:@@manage.likelyLow:Likely low`,
  likelyHigh: $localize`:@@manage.likelyHigh:Likely high`,
  /** A dish the report names no more and the list does not hold. */
  unnamedDish: $localize`:@@manage.unnamedDish:Unnamed dish`
} as const;

/** A likely range in words: "12 to 18". */
export function rangeText(lower: number, upper: number): string {
  return $localize`:@@manage.range:${lower}:lower: to ${upper}:upper:`;
}

/** Two days a span runs between, already formatted: "Mon 5 Oct to Fri 30 Oct". */
export function dateSpan(from: string, to: string): string {
  return $localize`:@@manage.dateSpan:${from}:from: to ${to}:to:`;
}

/** A dish's chart label once it has sold out: "Tomato soup (sold out)". */
export function soldOutName(name: string): string {
  return $localize`:@@manage.soldOutNamed:${name}:name: (sold out)`;
}
