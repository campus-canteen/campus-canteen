import { computed } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CHART_KEY_PREFIX, ChartChoiceStore, ChartForm } from './chart-choice.store';

describe('ChartChoiceStore', () => {
  const offered: ChartForm[] = ['bar', 'donut', 'pie'];

  beforeEach(() => localStorage.clear());

  afterEach(() => vi.restoreAllMocks());

  it('given nothing stored, when asked, then the chart takes its first form, its default', () => {
    const store = TestBed.inject(ChartChoiceStore);

    const form = store.form('today-split', offered);

    expect(form).toBe('bar');
  });

  it('given a form remembered before, when asked, then the chart takes it', () => {
    localStorage.setItem(`${CHART_KEY_PREFIX}today-split`, 'donut');

    const form = TestBed.inject(ChartChoiceStore).form('today-split', offered);

    expect(form).toBe('donut');
  });

  it('given a stored form the chart does not offer now, when asked, then the default, quietly, and the stored form is kept', () => {
    localStorage.setItem(`${CHART_KEY_PREFIX}today-dishes`, 'share');

    const form = TestBed.inject(ChartChoiceStore).form('today-dishes', ['stacked', 'side-by-side']);

    expect(form).toBe('stacked');
    expect(localStorage.getItem(`${CHART_KEY_PREFIX}today-dishes`)).toBe('share');
  });

  it('given a stored value that is no form, when asked, then the default', () => {
    localStorage.setItem(`${CHART_KEY_PREFIX}today-split`, 'radar');

    const form = TestBed.inject(ChartChoiceStore).form('today-split', offered);

    expect(form).toBe('bar');
  });

  it('given a choice, when made, then it is remembered under the chart\'s own key and other charts keep theirs', () => {
    const store = TestBed.inject(ChartChoiceStore);

    store.choose('today-split', offered, 'pie');

    expect(store.form('today-split', offered)).toBe('pie');
    expect(store.form('report-split', offered)).toBe('bar');
    expect(localStorage.getItem(`${CHART_KEY_PREFIX}today-split`)).toBe('pie');
  });

  it('given a form chosen before, when the default is chosen, then the key is removed', () => {
    const store = TestBed.inject(ChartChoiceStore);
    store.choose('today-split', offered, 'pie');

    store.choose('today-split', offered, 'bar');

    expect(store.form('today-split', offered)).toBe('bar');
    expect(localStorage.getItem(`${CHART_KEY_PREFIX}today-split`)).toBeNull();
  });

  it('given a choice, when made, then a computed that reads the form follows it', () => {
    const store = TestBed.inject(ChartChoiceStore);
    const form = computed(() => store.form('today-split', offered));
    expect(form()).toBe('bar');

    store.choose('today-split', offered, 'donut');

    expect(form()).toBe('donut');
  });

  it('given a localStorage that throws, when asked and chosen, then the default first, then the choice for the visit', () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('denied'); });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('denied'); });
    const store = TestBed.inject(ChartChoiceStore);
    expect(store.form('today-split', offered)).toBe('bar');

    store.choose('today-split', offered, 'donut');

    expect(store.form('today-split', offered)).toBe('donut');
  });
});
