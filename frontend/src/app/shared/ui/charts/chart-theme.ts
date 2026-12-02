import { DOCUMENT } from '@angular/common';
import { Injectable, effect, inject, signal } from '@angular/core';
import { ThemeStore } from '../../../core/state/theme.store';
import { FoodTone } from '../food';
import { PREFERS_DARK } from '../motion';

/**
 * The colours a chart draws with, read from the D43 tokens in styles.css (D51), so no colour is written in a chart and
 * both themes come out of the same tokens. Each is a CSS colour, `rgb(r, g, b)`.
 */
export interface ChartTheme {
  /** Text: values, labels and the legend (dataviz: text never wears a series colour). */
  text: string;
  muted: string;
  /** The panel a chart sits on: the gap between stacked segments and the ring around a dot. */
  surface: string;
  /** The grid's hairlines, and the track behind a column (a window's capacity). */
  grid: string;
  /** The axis line. */
  axis: string;
  /** Plain series: the strong step first, the light step second. */
  series: [string, string];
  /** A reference series (the baseline): neutral, drawn dashed. */
  reference: string;
  /** Eight hues for the parts of a whole that are not states (each dish's share), in their fixed order (D54). */
  categorical: string[];
  food: Record<Exclude<FoodTone, 'none'>, string>;
  state: { ok: string; danger: string; soldout: string; closed: string };
  /** The body face for labels; the display face (Archivo, tabular figures) for numbers. */
  font: string;
  displayFont: string;
}

/** Reads one token's "R G B" channels; '' when the token is not defined (a spec without styles.css). */
export type TokenReader = (name: string) => string;

export function chartTheme(read: TokenReader): ChartTheme {
  const color = (name: string) => {
    const channels = read(name).trim().split(/\s+/).filter(Boolean);
    return channels.length === 3 ? `rgb(${channels.join(', ')})` : 'rgb(0, 0, 0)';
  };
  return {
    text: color('fg'),
    muted: color('fg-muted'),
    surface: color('surface'),
    grid: color('chart-grid'),
    axis: color('rim-strong'),
    series: [color('chart-1'), color('chart-2')],
    reference: color('rim-strong'),
    categorical: [1, 2, 3, 4, 5, 6, 7, 8].map(slot => color(`chart-cat-${slot}`)),
    food: { soup: color('soup'), main: color('main'), side: color('side'), dessert: color('dessert') },
    state: { ok: color('ok'), danger: color('danger'), soldout: color('soldout'), closed: color('closed') },
    font: '"Public Sans Variable", ui-sans-serif, system-ui, sans-serif',
    displayFont: '"Archivo Variable", ui-sans-serif, system-ui, sans-serif'
  };
}

/**
 * The chart theme of the theme on screen now. It is read again when the person switches the theme (ThemeStore) or the
 * device switches between light and dark, so a page that builds its chart options from `theme()` redraws them.
 */
@Injectable({ providedIn: 'root' })
export class ChartThemeStore {
  private readonly root = inject(DOCUMENT).documentElement;
  // ThemeStore is injected first so its effect, which sets data-theme, runs before this one reads the tokens.
  private readonly themes = inject(ThemeStore);
  private readonly prefersDark = inject(PREFERS_DARK);
  private readonly current = signal(this.read());
  readonly theme = this.current.asReadonly();

  constructor() {
    effect(() => {
      this.themes.choice();
      this.prefersDark();
      this.current.set(this.read());
    });
  }

  private read(): ChartTheme {
    const style = getComputedStyle(this.root);
    return chartTheme(name => style.getPropertyValue(`--${name}`));
  }
}
