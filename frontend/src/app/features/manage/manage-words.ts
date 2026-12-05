/**
 * The words Today, the day report and the window chart share, in the app's language (D57): the portions' states, as KPI
 * labels, table headers, export headers and chart series, each one id wherever it shows (a template marks the same id
 * with `i18n`). The `…Lower` forms go mid-sentence or in a chart's hole ("48 cooked").
 */
export const MANAGE_WORDS = {
  ordered: $localize`:@@manage.ordered:Ordered`,
  toCollect: $localize`:@@manage.toCollect:To collect`,
  pickedUp: $localize`:@@manage.pickedUp:Picked up`,
  noShow: $localize`:@@manage.noShow:No-show`,
  turnedAway: $localize`:@@manage.turnedAway:Turned away`,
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
  /** A dish the report names no more and the list does not hold. */
  unnamedDish: $localize`:@@manage.unnamedDish:Unnamed dish`
} as const;

/** A dish's chart label once it has sold out: "Tomato soup (sold out)". */
export function soldOutName(name: string): string {
  return $localize`:@@manage.soldOutNamed:${name}:name: (sold out)`;
}
