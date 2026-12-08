import { readFileSync } from 'node:fs';

/**
 * The D43 colour tokens meet WCAG 2.2 AA in both themes (README §8.5): read from styles.css itself, so a colour changed
 * there is checked here. Text pairs need 4.5:1; fills, control rims and the focus ring 3:1 (WCAG 1.4.11).
 */
type Theme = Record<string, [number, number, number]>;

const css = readFileSync('src/styles.css', 'utf-8');

function theme(block: string): Theme {
  const values: Theme = {};
  for (const [, name, r, g, b] of block.matchAll(/--([a-z0-9-]+):\s*(\d+) (\d+) (\d+);/g)) values[name] = [+r, +g, +b];
  return values;
}

const light = theme(css.slice(css.indexOf(':root {'), css.indexOf('@media (prefers-color-scheme: dark)')));
const darkByDevice = theme(css.slice(css.indexOf("@media (prefers-color-scheme: dark)"), css.indexOf(":root[data-theme='dark']")));
const darkByChoice = theme(css.slice(css.indexOf(":root[data-theme='dark']"), css.indexOf("font-family: 'Public Sans")));

function luminance([r, g, b]: [number, number, number]): number {
  const channel = (value: number) => {
    const c = value / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * channel(r) + 0.7152 * channel(g) + 0.0722 * channel(b);
}

function contrast(a: [number, number, number], b: [number, number, number]): number {
  const [high, low] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (high + 0.05) / (low + 0.05);
}

const grounds = ['canvas', 'surface', 'sunken'];
const textPairs: [string, string][] = [
  ...grounds.flatMap(ground => [['fg', ground], ['fg-muted', ground]] as [string, string][]),
  ['on-action', 'action'], ['danger', 'danger-soft'], ['danger', 'surface'], ['ok', 'ok-soft'], ['closed', 'closed-soft'],
  ['soldout', 'soldout-soft'], ['soldout', 'surface']
];
const graphicPairs: [string, string][] = [
  ...grounds.map(ground => ['rim-strong', ground] as [string, string]),
  ...['soup', 'main', 'side', 'dessert'].flatMap(food => [[food, 'surface'], [food, 'sunken']] as [string, string][]),
  ['action', 'canvas'], ['action', 'surface'], ['fg', 'canvas'],
  // Chart series sit on a panel (surface). The grid (chart-grid) is a recessive hairline on purpose: it carries no data.
  ['chart-1', 'surface'], ['chart-2', 'surface'],
  // The categorical palette (D54): each slice of a donut against the panel.
  ...[1, 2, 3, 4, 5, 6, 7, 8].map(slot => [`chart-cat-${slot}`, 'surface'] as [string, string]),
  // The ticket's QR code (D64): its modules on its own light ground, in both themes.
  ['qr-ink', 'qr-paper']
];

describe('the colour tokens', () => {
  it('given the dark theme, when set by the device or by the user, then both blocks hold the same values', () => {
    const device = darkByDevice;

    const choice = darkByChoice;

    expect(Object.keys(device).length).toBeGreaterThan(20);
    expect(device).toEqual(choice);
  });

  for (const [name, values] of [['light', light], ['dark', darkByChoice]] as [string, Theme][]) {
    for (const [fg, bg] of textPairs) {
      it(`given the ${name} theme, when ${fg} text is on ${bg}, then the contrast is at least 4.5:1`, () => {
        const ratio = contrast(values[fg], values[bg]);

        expect(ratio).toBeGreaterThanOrEqual(4.5);
      });
    }
    for (const [fg, bg] of graphicPairs) {
      it(`given the ${name} theme, when ${fg} is drawn on ${bg}, then the contrast is at least 3:1`, () => {
        const ratio = contrast(values[fg], values[bg]);

        expect(ratio).toBeGreaterThanOrEqual(3);
      });
    }
  }
});
