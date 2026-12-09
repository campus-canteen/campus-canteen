// The automated accessibility check of the end-to-end tests (Sprint 7 item 5; DESIGN.md, Accessibility): axe-core run
// in the page a test has open, against WCAG 2.2 A and AA. A flow calls it where a page or an opened state (a dialog, an
// error, an editor) is on screen; accessibility.e2e.ts calls it on every route in the three languages.
// It finds what a tool can (names, roles, contrast as rendered, target size, ARIA that does not add up); keyboard use,
// focus order and what a screen reader says are checked by hand and recorded in DESIGN.md.
import AxeBuilder from '@axe-core/playwright';
import { expect, Page, test } from '@playwright/test';

/** WCAG 2.0, 2.1 and 2.2, levels A and AA, by axe's tags. */
const TAGS = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

/**
 * Scans the page (or only what `include` selects) and fails the test, softly, with one line per element at fault, so
 * one run lists every finding and the flow goes on to clean up after itself. `label` says where: it is the failure's
 * title and the name of the attached JSON with axe's full answer.
 * Animations are waited out first: a colour read in the middle of a fade is not the page's colour.
 * The page is scanned from its top: axe measures the page as it stands, and on a scrolled page the sticky bar lies over
 * part of a control (the menu's days, half under the top links), which axe then counts as a target under 24 px.
 * `label-content-name-mismatch` (WCAG 2.5.3) is still experimental in axe, so the tags leave it out; it is turned on
 * here because a name that hides its visible words is what a translation gets wrong first.
 */
export async function expectNoA11yViolations(page: Page, label: string, options: { include?: string } = {}): Promise<void> {
  await page.evaluate(() => Promise.all(
    document.getAnimations()
      .filter(animation => animation.effect?.getComputedTiming().iterations !== Infinity)
      .map(animation => animation.finished.catch(() => undefined))
  ).then(() => undefined));

  await page.evaluate(() => window.scrollTo(0, 0));

  let scan = new AxeBuilder({ page }).options({
    runOnly: { type: 'tag', values: TAGS },
    rules: { 'label-content-name-mismatch': { enabled: true } }
  });
  if (options.include) scan = scan.include(options.include);
  const { violations } = await scan.analyze();

  const found = violations.flatMap(violation => violation.nodes.map(node =>
    `${violation.id} (${node.impact ?? violation.impact}): ${violation.help} at ${node.target.join(' ')} ${node.html.slice(0, 160)}`));
  if (found.length) {
    await test.info().attach(`axe: ${label}`, { body: JSON.stringify(violations, null, 2), contentType: 'application/json' });
  }
  expect.soft(found, `accessibility of ${label}`).toEqual([]);
}
