import { TestBed } from '@angular/core/testing';
import { ThemeStore } from '../../../core/state/theme.store';
import { ChartThemeStore, chartTheme } from './chart-theme';

describe('chartTheme', () => {
  it('given the tokens, when read, then each colour comes from its token as rgb()', () => {
    const tokens: Record<string, string> = { fg: '27 32 38', 'chart-1': ' 30 63 102 ', 'chart-grid': '211 217 223', soup: '158 104 18' };

    const theme = chartTheme(name => tokens[name] ?? '');

    expect(theme.text).toBe('rgb(27, 32, 38)');
    expect(theme.series[0]).toBe('rgb(30, 63, 102)');
    expect(theme.grid).toBe('rgb(211, 217, 223)');
    expect(theme.food.soup).toBe('rgb(158, 104, 18)');
  });

  it('given the categorical tokens, when read, then the palette holds the eight in their order', () => {
    const theme = chartTheme(name => (name.startsWith('chart-cat-') ? `${name.slice(10)} 0 0` : ''));

    const palette = theme.categorical;

    expect(palette).toEqual([1, 2, 3, 4, 5, 6, 7, 8].map(slot => `rgb(${slot}, 0, 0)`));
  });

  it('given a token that is not defined, when read, then the colour is black instead of an invalid value', () => {
    const theme = chartTheme(() => '');

    expect(theme.series[1]).toBe('rgb(0, 0, 0)');
  });
});

describe('ChartThemeStore', () => {
  const root = document.documentElement;
  let style: HTMLStyleElement;

  beforeEach(() => {
    localStorage.clear();
    root.removeAttribute('data-theme');
    style = document.createElement('style');
    style.textContent = `:root { --chart-1: 30 63 102; } :root[data-theme='dark'] { --chart-1: 169 203 240; }`;
    document.head.append(style);
  });

  afterEach(() => {
    style.remove();
    root.removeAttribute('data-theme');
  });

  it('given the light theme, when created, then the chart theme holds the light tokens', () => {
    const store = TestBed.inject(ChartThemeStore);
    TestBed.tick();

    expect(store.theme().series[0]).toBe('rgb(30, 63, 102)');
  });

  it('given the light theme, when the person switches to dark, then the chart theme is read again from the dark tokens', () => {
    const store = TestBed.inject(ChartThemeStore);
    TestBed.tick();

    TestBed.inject(ThemeStore).choice.set('dark');
    TestBed.tick();

    expect(store.theme().series[0]).toBe('rgb(169, 203, 240)');
  });
});
