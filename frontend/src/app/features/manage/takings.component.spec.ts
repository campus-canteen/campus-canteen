import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TakingsComponent } from './takings.component';
import { SAVE_FILE } from '../../core/export/csv';
import { CHART_FACTORY, ChartHandle } from '../../shared/ui/charts/echarts';
import { takings } from '../../../testing/api-fakes';
import { SavedFile, cellWords, csvLines, recordSaves } from '../../../testing/dom';

describe('TakingsComponent', () => {
  let fixture: ComponentFixture<TakingsComponent>;
  let saved: SavedFile[];
  const page = () => fixture.nativeElement as HTMLElement;
  const show = (money = takings({ takenWallet: 0.1, takenCounter: 0.2, refunded: 12.5, keptFromNoShows: 0.1 })) => {
    fixture.componentRef.setInput('takings', money);
    fixture.componentRef.setInput('chartId', 'test-takings');
    fixture.componentRef.setInput('headingId', 'test-heading');
    fixture.componentRef.setInput('what', 'test-takings');
    fixture.componentRef.setInput('from', '2026-11-02');
    fixture.detectChanges();
  };

  beforeEach(() => {
    localStorage.clear();
    saved = [];
    const chart = { setOption: () => undefined, resize: () => undefined, dispose: () => undefined } as unknown as ChartHandle;
    TestBed.configureTestingModule({
      providers: [{ provide: CHART_FACTORY, useValue: () => chart }, { provide: SAVE_FILE, useValue: recordSaves(saved) }]
    });
    fixture = TestBed.createComponent(TakingsComponent);
  });

  it('given money taken, when shown, then the sentence and the table say every figure, the total to the cent', () => {
    show();

    expect(page().querySelector('[data-takings-sentence]')!.textContent).toBe(
      '0.30 RON taken: 0.10 RON from wallets and 0.20 RON at the counter.');
    expect(Array.from(page().querySelectorAll('tbody tr')).map(row => cellWords(row))).toEqual([
      ['From wallets', '0.10 RON'], ['Of which kept from no-shows', '0.10 RON'], ['At the counter', '0.20 RON'],
      ['Taken in all', '0.30 RON'], ['Refunded to wallets', '12.50 RON']
    ]);
  });

  it('given money taken, when Donut is chosen, then the chart gives each part\'s share', () => {
    show(takings({ takenWallet: 75, takenCounter: 25 }));

    page().querySelector<HTMLButtonElement>('[data-form="donut"]')!.click();
    fixture.detectChanges();

    expect(page().querySelector('cc-chart [role="img"]')!.getAttribute('aria-label')).toBe(
      'Takings, 100 taken: From wallets 75 (75 %), At the counter 25 (25 %).');
  });

  it('given no money taken, when shown, then it says so without a chart and keeps the table', () => {
    show(takings());

    expect(page().textContent).toContain('No money was taken yet');
    expect(page().querySelector('cc-chart, cc-chart-choice')).toBeNull();
    expect(page().querySelector('table')).not.toBeNull();
  });

  it('given the level of the page, when shown, then the heading has it', () => {
    show();
    const section = page().querySelector('#test-heading')!.tagName;

    fixture.componentRef.setInput('level', 3);
    fixture.detectChanges();

    expect([section, page().querySelector('#test-heading')!.tagName]).toEqual(['H2', 'H3']);
  });

  it('given the takings, when exported, then the file is named for the day and holds plain numbers', async () => {
    show();

    page().querySelector<HTMLButtonElement>('cc-export-csv button')!.click();

    expect(saved[0].fileName).toBe('campuscanteen-test-takings-2026-11-02.csv');
    expect(await csvLines(saved[0])).toEqual([
      'What,Amount (RON)', 'From wallets,0.1', 'Of which kept from no-shows,0.1', 'At the counter,0.2', 'Taken in all,0.3', 'Refunded to wallets,12.5', ''
    ]);
  });
});
