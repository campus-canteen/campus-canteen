import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CHART_KEY_PREFIX, ChartChoiceStore, ChartForm } from '../../../core/state/chart-choice.store';
import { CHART_FORMS, ChartChoiceComponent } from './chart-choice.component';

describe('ChartChoiceComponent', () => {
  let fixture: ComponentFixture<ChartChoiceComponent>;
  const forms: ChartForm[] = ['stacked', 'side-by-side', 'percent', 'share'];
  const radios = () => Array.from(fixture.nativeElement.querySelectorAll('[role="radio"]')) as HTMLButtonElement[];
  const checked = () => radios().filter(radio => radio.getAttribute('aria-checked') === 'true').map(radio => radio.dataset['form']);
  const press = (key: string) => {
    const event = new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true });
    radios().find(radio => radio.getAttribute('aria-checked') === 'true')!.dispatchEvent(event);
    fixture.detectChanges();
    return event;
  };

  beforeEach(() => {
    localStorage.clear();
    fixture = TestBed.createComponent(ChartChoiceComponent);
    fixture.componentRef.setInput('chartId', 'report-dishes');
    fixture.componentRef.setInput('forms', forms);
  });

  it('given four forms, when shown, then a radio group labelled Show as holds a radio per form, named, the default checked', () => {
    fixture.detectChanges();

    const group: HTMLElement = fixture.nativeElement.querySelector('[role="radiogroup"]');
    const label = fixture.nativeElement.querySelector(`#${group.getAttribute('aria-labelledby')}`) as HTMLElement;
    expect(label.textContent!.trim()).toBe('Show as');
    expect(radios().map(radio => radio.textContent!.trim())).toEqual(['Stacked', 'Side by side', '100 %', 'Share']);
    expect(radios().every(radio => radio.type === 'button')).toBe(true);
    expect(checked()).toEqual(['stacked']);
  });

  it('given the default checked, when shown, then only the checked radio is in the tab order', () => {
    fixture.detectChanges();

    const tabs = radios().map(radio => radio.tabIndex);

    expect(tabs).toEqual([0, -1, -1, -1]);
  });

  it('given a form remembered for the chart, when shown, then it is checked', () => {
    localStorage.setItem(`${CHART_KEY_PREFIX}report-dishes`, 'percent');

    fixture.detectChanges();

    expect(checked()).toEqual(['percent']);
  });

  it('given a click on a form, when chosen, then it is checked and remembered for this chart', () => {
    fixture.detectChanges();

    radios()[3].click();
    fixture.detectChanges();

    expect(checked()).toEqual(['share']);
    expect(TestBed.inject(ChartChoiceStore).form('report-dishes', forms)).toBe('share');
    expect(localStorage.getItem(`${CHART_KEY_PREFIX}report-dishes`)).toBe('share');
  });

  const keys: [string, ChartForm][] = [['ArrowRight', 'side-by-side'], ['ArrowDown', 'side-by-side'], ['ArrowLeft', 'share'], ['ArrowUp', 'share'], ['Home', 'stacked'], ['End', 'share']];
  for (const [key, form] of keys) {
    it(`given the first form checked, when ${key} is pressed, then ${form} is checked and has the focus`, () => {
      fixture.detectChanges();

      const event = press(key);

      expect(checked()).toEqual([form]);
      expect((document.activeElement as HTMLElement | null)?.dataset['form']).toBe(form);
      expect(event.defaultPrevented).toBe(true);
    });
  }

  it('given the last form checked, when ArrowRight is pressed, then it wraps round to the first', () => {
    fixture.detectChanges();
    radios()[3].click();
    fixture.detectChanges();

    press('ArrowRight');

    expect(checked()).toEqual(['stacked']);
  });

  it('given another key, when pressed, then nothing changes and the key keeps its own meaning', () => {
    fixture.detectChanges();

    const event = press('Tab');

    expect(checked()).toEqual(['stacked']);
    expect(event.defaultPrevented).toBe(false);
  });

  it('given a narrow row, when shown, then the unchecked forms keep their names for screen readers only and the checked one in view', () => {
    fixture.detectChanges();

    const names = radios().map(radio => radio.querySelector('span')!.className);

    expect(names[0]).toBe('');
    expect(names.slice(1).every(name => name === 'cc-form-name')).toBe(true);
    expect(radios()[1].title).toBe('Side by side');
  });

  it('given one form, when shown, then there is no control', () => {
    fixture.componentRef.setInput('forms', ['lines']);

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="radiogroup"]')).toBeNull();
  });

  it('given every form, when looked up, then each has a name and its own icon', () => {
    const entries = Object.values(CHART_FORMS);

    expect(new Set(entries.map(entry => entry.icon)).size).toBe(entries.length);
    expect(entries.every(entry => entry.label.length > 0)).toBe(true);
  });
});
