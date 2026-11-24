import { TestBed } from '@angular/core/testing';
import { THEME_KEY, ThemeStore } from './theme.store';

describe('ThemeStore', () => {
  const root = document.documentElement;

  beforeEach(() => {
    localStorage.clear();
    root.removeAttribute('data-theme');
  });

  afterEach(() => root.removeAttribute('data-theme'));

  it('given no stored choice, when created, then it follows the device and sets no theme', () => {
    const store = TestBed.inject(ThemeStore);
    TestBed.tick();

    expect(store.choice()).toBe('system');
    expect(root.hasAttribute('data-theme')).toBe(false);
  });

  it('given a stored dark choice, when created, then the page is dark', () => {
    localStorage.setItem(THEME_KEY, 'dark');

    const store = TestBed.inject(ThemeStore);
    TestBed.tick();

    expect(store.choice()).toBe('dark');
    expect(root.getAttribute('data-theme')).toBe('dark');
  });

  it('given a stored value that is not a theme, when created, then it follows the device', () => {
    localStorage.setItem(THEME_KEY, 'purple');

    const store = TestBed.inject(ThemeStore);
    TestBed.tick();

    expect(store.choice()).toBe('system');
  });

  it('given light chosen, when switching back to the device, then the attribute and the stored choice are removed', () => {
    const store = TestBed.inject(ThemeStore);
    store.choice.set('light');
    TestBed.tick();

    store.choice.set('system');
    TestBed.tick();

    expect(root.hasAttribute('data-theme')).toBe(false);
    expect(localStorage.getItem(THEME_KEY)).toBeNull();
  });

  it('given the device setting, when choosing light, then the page is light and the choice is stored', () => {
    const store = TestBed.inject(ThemeStore);

    store.choice.set('light');
    TestBed.tick();

    expect(root.getAttribute('data-theme')).toBe('light');
    expect(localStorage.getItem(THEME_KEY)).toBe('light');
  });
});
