import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { COUNTER_REFRESH_MS, CounterPageComponent } from './counter-page.component';
import { DayOrder } from '../../core/models/api.models';
import { SAVE_FILE } from '../../core/export/csv';
import { CAMERA, QR_DECODER, orderQrText } from '../../shared/ui/qr';
import { QrScannerComponent } from './qr-scanner.component';
import { dayOrder, menu, problem, settings, slot } from '../../../testing/api-fakes';
import { SavedFile, cellWords, csvLines, recordSaves, words } from '../../../testing/dom';

const TODAY = '2026-11-02';

// The counter: today's orders by pickup window, the window being served first, each window a table of its orders with
// its progress in its header (D51, UI4), Picked up and No-show from the API's answers, and the day's orders as CSV.
describe('CounterPageComponent', () => {
  let fixture: ComponentFixture<CounterPageComponent>;
  let http: HttpTestingController;
  const page = () => fixture.nativeElement as HTMLElement;
  const text = () => page().textContent!.replace(/\s+/g, ' ');
  const windows = () => Array.from(page().querySelectorAll('[data-window]'));
  const card = (name: string) => Array.from(page().querySelectorAll<HTMLElement>('[data-order]')).find(order => order.textContent!.includes(name))!;
  const button = (scope: HTMLElement, name: string) =>
    Array.from(scope.querySelectorAll<HTMLButtonElement>('button')).find(b => b.textContent!.trim() === name);
  const todayMenu = menu(TODAY, [], [slot('12:00'), slot('12:15'), slot('12:30')]);
  const ana = dayOrder({ studentName: 'Ana Pop (SYNTHETIC)', pickupStart: '12:00:00', pickupEnd: '12:15:00' });
  const bob = dayOrder({ studentName: 'Bob Rusu (SYNTHETIC)', pickupStart: '12:15:00', pickupEnd: '12:30:00', status: 'PickedUp' });
  const stefan = dayOrder({
    studentName: 'Ștefan Ionescu (SYNTHETIC)', pickupStart: '12:15:00', pickupEnd: '12:30:00',
    lines: [{ menuItemId: 'a', name: 'Pasta', quantity: 2, unitPrice: 10 }, { menuItemId: 'b', name: null, quantity: 1, unitPrice: 5 }], total: 25
  });

  /** Answers one load: the clock, then today's menu and orders together. */
  const answer = async (orders: DayOrder[], options: { now?: string; closed?: boolean; noMenu?: boolean } = {}) => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: TODAY, nowLocal: options.now ?? '12:20:00', todayOrdersClosed: options.closed ?? true }));
    const menuRequest = http.expectOne(`/api/v1/daily-menus/by-date/${TODAY}`);
    if (options.noMenu) { const p = problem('DailyMenu.NotFound', 404); menuRequest.flush(p.body, p.init); }
    else menuRequest.flush(todayMenu);
    const day = http.expectOne(r => r.url === '/api/v1/orders');
    expect(day.request.params.get('date')).toBe(TODAY);
    day.flush({ date: TODAY, items: orders });
    await fixture.whenStable();
  };
  const search = async (value: string) => {
    const input = page().querySelector<HTMLInputElement>('input[type=search]')!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };

  let saved: SavedFile[];
  /** How many times the page's scanner asked for the camera. */
  let cameraAsked: number;

  beforeEach(() => {
    saved = [];
    cameraAsked = 0;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(), provideHttpClientTesting(), { provide: SAVE_FILE, useValue: recordSaves(saved) },
        // The scanner's camera never starts here: a scan is the scanner's output, emitted by the spec (D64).
        { provide: CAMERA, useValue: () => { cameraAsked++; return new Promise<MediaStream>(() => undefined); } },
        { provide: QR_DECODER, useValue: () => new Promise(() => undefined) }
      ]
    });
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CounterPageComponent);
  });

  afterEach(() => {
    // The real timers first: if verify throws, the fake ones would leak into the worker's next specs.
    vi.useRealTimers();
    vi.restoreAllMocks();
    http.verify();
  });

  it('given today\'s orders at 12:20, when loaded, then the day is named and the window being served comes first, marked Now', async () => {
    await answer([ana, bob, stefan]);

    expect(text()).toContain('Mon 2 Nov');
    const heads = windows().map(window => words(window.firstElementChild!));
    expect(heads).toEqual([
      '12:15 to 12:30 Now 1 to collect 1 of 2 done',
      '12:30 to 12:45 0 to collect',
      '12:00 to 12:15 Ended, 1 still to collect'
    ]);
  });

  it('given an ended window, when loaded, then it is collapsed to what it still has to collect', async () => {
    await answer([ana, bob, stefan]);

    const ended = windows()[2];
    expect(ended.tagName).toBe('DETAILS');
    expect(words(ended.querySelector('summary')!)).toBe('12:00 to 12:15 Ended, 1 still to collect');
  });

  it('given orders in each status, when loaded, then the totals count them', async () => {
    await answer([ana, bob, stefan, dayOrder({ status: 'NoShow' })]);

    expect(text()).toContain('2 to collect, 1 picked up, 1 no-show.');
  });

  it('given the totals, when shown, then they are a polite region read whole, so a refresh that changes a number is heard', async () => {
    await answer([ana, bob]);

    const counts = page().querySelector('[data-counts]')!;
    expect(counts.getAttribute('aria-live')).toBe('polite');
    expect(counts.getAttribute('aria-atomic')).toBe('true');
    expect(words(counts)).toBe('1 to collect, 1 picked up, 0 no-show.');
    expect(page().querySelector('[data-updated]')!.closest('[aria-live]')).toBeNull();
  });

  it('given an order marked, when the day is read again, then the focus is on the row’s new button, not lost with the old one', async () => {
    await answer([stefan]);
    const mark = button(card('Ștefan'), 'Mark picked up')!;
    mark.focus();

    mark.click();
    http.expectOne(`/api/v1/orders/${stefan.id}/pickup`).flush(null);
    await answer([{ ...stefan, status: 'PickedUp' }]);

    expect(document.activeElement).toBe(button(card('Ștefan'), 'Undo'));
  });

  it('given the focus moved elsewhere while an order was saved, when the day is read again, then it is not pulled back', async () => {
    await answer([stefan]);
    const input = page().querySelector<HTMLInputElement>('input[type=search]')!;

    button(card('Ștefan'), 'Mark picked up')!.click();
    input.focus();
    http.expectOne(`/api/v1/orders/${stefan.id}/pickup`).flush(null);
    await answer([{ ...stefan, status: 'PickedUp' }]);

    expect(document.activeElement).toBe(input);
  });

  it('given an Undo being saved, when shown, then its name is the Saving it shows, not Undo for the student', async () => {
    await answer([bob]);

    card('Bob').querySelector('button')!.click();
    await fixture.whenStable();

    const saving = card('Bob').querySelector('button')!;
    expect(saving.textContent?.trim()).toBe('Saving');
    expect(saving.hasAttribute('aria-label')).toBe(false);
    http.expectOne(`/api/v1/orders/${bob.id}/undo-mark`).flush(null);
    await answer([{ ...bob, status: 'Placed' }]);
  });

  it('given an action answered, when its message shows, then it is a status inside a polite region already in the page', async () => {
    await answer([stefan]);
    const region = page().querySelector('[aria-live="polite"]:not([data-counts])')!;

    button(card('Ștefan'), 'Mark picked up')!.click();
    http.expectOne(`/api/v1/orders/${stefan.id}/pickup`).flush(null);
    await answer([{ ...stefan, status: 'PickedUp' }]);

    expect(region.querySelector('[role="status"]')!.textContent).toContain('picked up.');
  });

  it('given an order, when shown, then it has the student, the dishes with quantities and its status in words', async () => {
    await answer([stefan, bob]);

    expect(cellWords(card('Ștefan')).slice(0, 3)).toEqual(['Ștefan Ionescu (SYNTHETIC)', '2 Pasta 1 A dish no longer on the list', 'To collect']);
    expect(card('Bob').textContent).toContain('Picked up');
  });

  it('given a window with orders, when shown, then its table names the columns, the actions for a screen reader only', async () => {
    await answer([stefan, bob]);

    expect(cellWords(windows()[0].querySelector('thead tr')!, 'th')).toEqual(['Student', 'Dishes', 'Status', 'Payment', 'Actions']);
  });

  it('given a window with one order of two done, when shown, then its progress bar is half full and says so', async () => {
    await answer([stefan, bob]);

    const progress = windows()[0].querySelector('[data-progress]')!;
    expect((progress.querySelector('[aria-hidden="true"] > span') as HTMLElement).style.width).toBe('50%');
    expect(words(progress)).toBe('1 of 2 done');
  });

  it('given a window without orders, when shown, then it has no progress bar and says it has no orders', async () => {
    await answer([stefan, bob]);

    expect(windows()[1].querySelector('[data-progress]')).toBeNull();
    expect(windows()[1].textContent).toContain('No orders in this window.');
  });

  it('given the day\'s orders, when Export CSV is clicked, then it saves every order by window, named for today, its note beside the button', async () => {
    await answer([stefan, ana, bob]);
    await search('bob');

    (Array.from(page().querySelectorAll('button')).find(b => words(b) === 'Export CSV') as HTMLButtonElement).click();

    expect(page().textContent).toContain('Holds students’ names: keep it inside the canteen.');
    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-counter-2026-11-02.csv']);
    expect(await csvLines(saved[0])).toEqual([
      'Window,Student,Dishes,Status,Payment,Total (RON)',
      '12:00 to 12:15,Ana Pop (SYNTHETIC),1 × Tomato soup,To collect,Pay at counter,12.5',
      '12:15 to 12:30,Ștefan Ionescu (SYNTHETIC),2 × Pasta; 1 × A dish no longer on the list,To collect,Pay at counter,25',
      '12:15 to 12:30,Bob Rusu (SYNTHETIC),1 × Tomato soup,Picked up,Paid in cash,12.5',
      ''
    ]);
  });

  it('given an order whose student has no name, when exported, then its row says Unknown student', async () => {
    await answer([dayOrder({ studentName: null })]);

    (Array.from(page().querySelectorAll('button')).find(b => words(b) === 'Export CSV') as HTMLButtonElement).click();

    expect((await csvLines(saved[0]))[1]).toBe('12:00 to 12:15,Unknown student,1 × Tomato soup,To collect,Pay at counter,12.5');
  });

  it('given an order to pay at the counter and one paid from the wallet, when shown, then each row says so with its total', async () => {
    await answer([ana, { ...stefan, payment: 'Wallet' }]);

    const payment = (name: string) => words(card(name).querySelector('[data-payment]')!);
    expect(payment('Ana Pop')).toBe('Pay at counter 12.50\u00a0RON');
    expect(payment('Ștefan')).toBe('Paid from wallet 25.00\u00a0RON');
  });

  for (const [control, heading, mode] of [['data-top-up', 'Top up a wallet', 'topUp'], ['data-pay-out', 'Pay out a wallet', 'payOut']]) {
    it(`given the counter, when ${heading} is opened and closed, then the desk shows in a dialog and goes`, async () => {
      await answer([]);

      page().querySelector<HTMLButtonElement>(`[${control}]`)!.click();
      await fixture.whenStable();
      const dialog = page().querySelector(`[data-wallet-desk="${mode}"]`)!.closest('dialog')!;
      const opened = [dialog.hasAttribute('open'), dialog.querySelector('h2')!.textContent!.trim()];
      button(dialog, 'Close')!.click();
      await fixture.whenStable();

      expect(opened).toEqual([true, heading]);
      expect(page().querySelector('[data-wallet-desk]')).toBeNull();
    });
  }

  it('given a placed order in the window being served, when shown, then it offers Mark picked up but not Mark no-show', async () => {
    await answer([stefan]);

    expect(button(card('Ștefan'), 'Mark picked up')).toBeTruthy();
    expect(button(card('Ștefan'), 'Mark no-show')).toBeUndefined();
  });

  it('given a placed order whose window has ended, when shown, then it offers Mark picked up and Mark no-show', async () => {
    await answer([ana]);

    expect(button(card('Ana'), 'Mark picked up')).toBeTruthy();
    expect(button(card('Ana'), 'Mark no-show')).toBeTruthy();
  });

  it('given an order already picked up or marked a no-show, when shown, then it offers Undo and no other action', async () => {
    const noShow = dayOrder({ id: 'o4', studentName: 'Dina Rus (SYNTHETIC)', pickupStart: '12:00:00', pickupEnd: '12:15:00', status: 'NoShow' });
    await answer([bob, noShow, stefan]);

    const bobUndo = card('Bob').querySelector('button')!;
    expect(bobUndo.textContent?.trim()).toBe('Undo');
    expect(bobUndo.getAttribute('aria-label')).toBe('Undo for Bob Rusu (SYNTHETIC)');
    expect(card('Bob').querySelectorAll('button').length).toBe(1);

    const dinaUndo = card('Dina').querySelector('button')!;
    expect(dinaUndo.textContent?.trim()).toBe('Undo');
    expect(dinaUndo.getAttribute('aria-label')).toBe('Undo for Dina Rus (SYNTHETIC)');
    expect(card('Ștefan').textContent).not.toContain('Undo');
  });

  it('given a search without diacritics, when typed, then only that student\'s order shows, ended windows open', async () => {
    await answer([ana, bob, stefan]);

    await search('stefan');

    expect(page().querySelectorAll('[data-order]').length).toBe(1);
    expect(card('Ștefan')).toBeTruthy();
    expect(page().querySelector('details')).toBeNull();
  });

  it('given a search that matches nobody, when typed, then it says so', async () => {
    await answer([ana]);

    await search('Zoe');

    expect(text()).toContain('No order today is for a student named “Zoe”.');
  });

  it('given a placed order, when Mark picked up is clicked, then it POSTs the pickup, says so and reads the day again', async () => {
    await answer([stefan]);

    button(card('Ștefan'), 'Mark picked up')!.click();
    http.expectOne(`/api/v1/orders/${stefan.id}/pickup`).flush(null);
    await answer([{ ...stefan, status: 'PickedUp' }]);

    expect(text()).toContain('Ștefan Ionescu (SYNTHETIC): picked up.');
    expect(card('Ștefan').textContent).toContain('Picked up');
    expect(text()).toContain('Every order is handed out or marked a no-show.');
  });

  it('given an ended window, when Mark no-show is clicked, then it POSTs the no-show and says so', async () => {
    await answer([ana]);

    button(card('Ana'), 'Mark no-show')!.click();
    http.expectOne(`/api/v1/orders/${ana.id}/no-show`).flush(null);
    await answer([{ ...ana, status: 'NoShow' }]);

    expect(text()).toContain('Ana Pop (SYNTHETIC): marked a no-show.');
    expect(card('Ana').textContent).toContain('No-show');
  });

  it('given an order whose student the API cannot name, when it is picked up, then the message speaks of the order', async () => {
    const unnamed = { ...stefan, studentName: null };
    await answer([unnamed]);

    button(card('Unknown student'), 'Mark picked up')!.click();
    http.expectOne(`/api/v1/orders/${unnamed.id}/pickup`).flush(null);
    await answer([{ ...unnamed, status: 'PickedUp' }]);

    expect(text()).toContain('The order is picked up.');
  });

  it('given an order whose student the API cannot name, when it is marked a no-show, then the message speaks of the order', async () => {
    const unnamed = { ...ana, studentName: null };
    await answer([unnamed]);

    button(card('Unknown student'), 'Mark no-show')!.click();
    http.expectOne(`/api/v1/orders/${unnamed.id}/no-show`).flush(null);
    await answer([{ ...unnamed, status: 'NoShow' }]);

    expect(text()).toContain('The order is marked a no-show.');
  });

  it('given a picked-up order, when Undo is clicked, then it POSTs undo-mark, restores To collect and says so', async () => {
    await answer([bob]);

    button(card('Bob'), 'Undo')!.click();
    http.expectOne(`/api/v1/orders/${bob.id}/undo-mark`).flush(null);
    await answer([{ ...bob, status: 'Placed' }]);

    expect(text()).toContain('Bob Rusu (SYNTHETIC): back to waiting.');
    expect(card('Bob').textContent).toContain('To collect');
  });

  it('given an unnamed no-show order, when Undo is clicked, then the aria-label and message speak of the order', async () => {
    const unnamed = { ...ana, studentName: null, status: 'NoShow' as const };
    await answer([unnamed]);

    const undoButton = button(card('Unknown student'), 'Undo')!;
    expect(undoButton.getAttribute('aria-label')).toBe('Undo mark');
    undoButton.click();
    http.expectOne(`/api/v1/orders/${unnamed.id}/undo-mark`).flush(null);
    await answer([{ ...unnamed, status: 'Placed' }]);

    expect(text()).toContain('The order is back to waiting.');
  });

  it('given an action running, when shown, then every action waits', async () => {
    await answer([ana, bob, stefan]);

    button(card('Ana'), 'Mark picked up')!.click();
    await fixture.whenStable();

    expect(button(card('Ana'), 'Saving')!.disabled).toBe(true);
    expect(button(card('Bob'), 'Undo')!.disabled).toBe(true);
    expect(button(card('Ștefan'), 'Mark picked up')!.disabled).toBe(true);
    http.expectOne(`/api/v1/orders/${ana.id}/pickup`).flush(null);
    await answer([ana, bob, stefan]);
  });

  const undoRefusals: [string, number, string][] = [
    ['Order.InvalidTransition', 409, 'The mark could not be undone. The order is no longer marked picked up or a no-show.'],
    ['Order.NotOnMenuDate', 422, 'The mark could not be undone. A mark can only be undone on the order’s own day.'],
    ['Concurrency.Conflict', 409, 'Someone else changed this at the same moment. Please try again.']
  ];
  for (const [code, status, message] of undoRefusals) {
    it(`given the API refuses Undo with ${code}, when clicked, then the counter's message shows and the row stays`, async () => {
      await answer([bob]);

      button(card('Bob'), 'Undo')!.click();
      const refusal = problem(code, status);
      http.expectOne(`/api/v1/orders/${bob.id}/undo-mark`).flush(refusal.body, refusal.init);
      await answer([bob]);

      expect(page().querySelector('[role=alert]')!.textContent).toContain(message);
      expect(card('Bob').textContent).toContain('Picked up');
    });
  }

  const refusals: [string, number, string][] = [
    ['Order.TooEarlyForNoShow', 422, 'This order’s pickup window has not ended yet. Mark it a no-show once the window is over.'],
    ['Order.InvalidTransition', 409, 'This order is no longer open, so it cannot be changed.'],
    ['Order.NotOnMenuDate', 422, 'This order is for another day. It can only be handed out on its own day.'],
    ['Concurrency.Conflict', 409, 'Someone else changed this at the same moment. Please try again.']
  ];
  for (const [code, status, message] of refusals) {
    it(`given the API refuses with ${code}, when an action is sent, then its message shows and the day is read again`, async () => {
      await answer([ana]);

      button(card('Ana'), 'Mark no-show')!.click();
      const refusal = problem(code, status);
      http.expectOne(`/api/v1/orders/${ana.id}/no-show`).flush(refusal.body, refusal.init);
      await answer([ana]);

      expect(page().querySelector('[role=alert]')!.textContent).toContain(message);
    });
  }

  it('given no menu today, when loaded, then it says so instead of the windows', async () => {
    await answer([], { noMenu: true });

    expect(text()).toContain('No menu is published for today.');
    expect(windows().length).toBe(0);
  });

  it('given a menu and no orders while ordering is open, when loaded, then it says students can still order', async () => {
    await answer([], { now: '09:30:00', closed: false });

    expect(text()).toContain('No orders for today yet.');
    expect(text()).toContain('Students can still order. New orders show here by themselves.');
  });

  it('given a menu and no orders after ordering closed, when loaded, then it says nobody ordered', async () => {
    await answer([]);

    expect(text()).toContain('Ordering for today has closed, and nobody ordered.');
  });

  it('given the orders cannot be read, when loaded, then the API\'s message shows', async () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: TODAY }));
    http.expectOne(`/api/v1/daily-menus/by-date/${TODAY}`).flush(todayMenu);
    const refusal = problem('Auth.Forbidden', 403);
    http.expectOne(r => r.url === '/api/v1/orders').flush(refusal.body, refusal.init);
    await fixture.whenStable();

    expect(page().querySelector('[role=alert]')!.textContent).toContain('Your account cannot do this.');
  });

  it('given the canteen settings fail, when loaded, then the banner says so, nothing else is asked and Refresh stays usable', async () => {
    const failed = problem('X', 500, '');
    http.expectOne('/api/v1/canteen/settings').flush(failed.body, failed.init);
    await fixture.whenStable();

    expect(page().querySelector('[role=alert]')!.textContent).toContain('The canteen settings could not be loaded. Try Refresh.');
    expect(button(page(), 'Refresh')!.disabled).toBe(false);
  });

  it('given today\'s menu fails with an error other than no menu, when loaded, then it is not taken for an empty day', async () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: TODAY }));
    const failed = problem('X', 500, '');
    http.expectOne(`/api/v1/daily-menus/by-date/${TODAY}`).flush(failed.body, failed.init);
    // Both load together; the menu's failure ends the pair, so the orders request is cancelled unanswered.
    expect(http.expectOne(r => r.url === '/api/v1/orders').cancelled).toBe(true);
    await fixture.whenStable();

    expect(page().querySelector('[role=alert]')!.textContent).toContain('Today’s orders could not be loaded. Try Refresh.');
    expect(text()).not.toContain('No menu');
    expect(button(page(), 'Refresh')!.disabled).toBe(false);
  });

  // CR1: the page reads the day again every 30 s while it is seen, never in the way of an action, a read or a search.
  const halfMinute = () => vi.advanceTimersByTime(COUNTER_REFRESH_MS);

  it('given the day read, when shown, then it says when, by the API\'s clock, and how often it refreshes', async () => {
    await answer([ana], { now: '12:20:41' });

    expect(words(page().querySelector('[data-updated]')!)).toBe('Updated 12:20 , refreshes every 30 seconds');
  });

  it('given the page seen, when 30 s pass, then it reads the day again quietly and keeps the last action\'s message', async () => {
    await answer([stefan]);
    button(card('Ștefan'), 'Mark picked up')!.click();
    http.expectOne(`/api/v1/orders/${stefan.id}/pickup`).flush(null);
    await answer([{ ...stefan, status: 'PickedUp' }]);

    halfMinute();
    fixture.detectChanges();
    expect(button(page(), 'Refresh')!.disabled).toBe(false);
    await answer([{ ...stefan, status: 'PickedUp' }, ana], { now: '12:21:10' });

    expect(card('Ana').textContent).toContain('To collect');
    expect(text()).toContain('Ștefan Ionescu (SYNTHETIC): picked up.');
    expect(words(page().querySelector('[data-updated]')!)).toBe('Updated 12:21 , refreshes every 30 seconds');
  });

  it('given the tab hidden, when 30 s pass, then it asks nothing', async () => {
    await answer([ana]);
    vi.spyOn(document, 'visibilityState', 'get').mockReturnValue('hidden');

    halfMinute();

    http.expectNone('/api/v1/canteen/settings');
  });

  it('given an action running, when 30 s pass, then it asks nothing until the action has read the day itself', async () => {
    await answer([ana, stefan]);
    button(card('Ana'), 'Mark picked up')!.click();

    halfMinute();

    http.expectNone('/api/v1/canteen/settings');
    http.expectOne(`/api/v1/orders/${ana.id}/pickup`).flush(null);
    await answer([{ ...ana, status: 'PickedUp' }, stefan]);
  });

  it('given Refresh still running, when 30 s pass, then no second read starts', async () => {
    await answer([ana]);
    button(page(), 'Refresh')!.click();

    halfMinute();

    await answer([ana]);
  });

  it('given the search box focused, when 30 s pass, then it asks nothing; once it loses focus, the next 30 s read again', async () => {
    await answer([ana]);
    const input = page().querySelector<HTMLInputElement>('input[type=search]')!;
    input.dispatchEvent(new Event('focus'));

    halfMinute();
    http.expectNone('/api/v1/canteen/settings');
    input.dispatchEvent(new Event('blur'));
    halfMinute();

    await answer([ana]);
  });

  it('given a quiet read overtaken by an action, when its old answer comes last, then the list keeps what the action read', async () => {
    await answer([stefan]);
    halfMinute();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: TODAY, nowLocal: '12:20:00' }));
    http.expectOne(`/api/v1/daily-menus/by-date/${TODAY}`).flush(todayMenu);
    const [quiet] = http.match(r => r.url === '/api/v1/orders');

    button(card('Ștefan'), 'Mark picked up')!.click();
    http.expectOne(`/api/v1/orders/${stefan.id}/pickup`).flush(null);
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: TODAY, nowLocal: '12:20:30' }));
    http.expectOne(`/api/v1/daily-menus/by-date/${TODAY}`).flush(todayMenu);
    http.expectOne(r => r.url === '/api/v1/orders').flush({ date: TODAY, items: [{ ...stefan, status: 'PickedUp' }] });
    quiet.flush({ date: TODAY, items: [stefan] });
    await fixture.whenStable();

    expect(card('Ștefan').textContent).toContain('Picked up');
    expect(button(page(), 'Refresh')!.disabled).toBe(false);
  });

  it('given a quiet read overtaken by Refresh, when its old answer fails last, then no message shows', async () => {
    await answer([ana]);
    halfMinute();
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: TODAY, nowLocal: '12:20:00' }));
    http.expectOne(`/api/v1/daily-menus/by-date/${TODAY}`).flush(todayMenu);
    const [quiet] = http.match(r => r.url === '/api/v1/orders');

    button(page(), 'Refresh')!.click();
    await answer([ana]);
    const failed = problem('X', 500, '');
    quiet.flush(failed.body, failed.init);
    await fixture.whenStable();

    expect(page().querySelector('[role=alert]')).toBeNull();
    expect(button(page(), 'Refresh')!.disabled).toBe(false);
  });

  it('given a quiet read fails, when shown, then the list stays under the message, and the next read that succeeds clears it', async () => {
    await answer([ana]);
    halfMinute();
    const failed = problem('X', 500, '');
    http.expectOne('/api/v1/canteen/settings').flush(failed.body, failed.init);
    await fixture.whenStable();
    expect(page().querySelector('[role=alert]')!.textContent).toContain('The canteen settings could not be loaded. Try Refresh.');
    expect(card('Ana')).toBeDefined();

    halfMinute();
    await answer([ana]);

    expect(page().querySelector('[role=alert]')).toBeNull();
  });

  it('given an action refused, when the next quiet read succeeds, then the refusal stays shown', async () => {
    await answer([ana]);
    button(card('Ana'), 'Mark no-show')!.click();
    const refusal = problem('Order.InvalidTransition', 409);
    http.expectOne(`/api/v1/orders/${ana.id}/no-show`).flush(refusal.body, refusal.init);
    await answer([ana]);

    halfMinute();
    await answer([ana]);

    expect(page().querySelector('[role=alert]')!.textContent).toContain('This order is no longer open, so it cannot be changed.');
  });

  it('given the page closed, when 30 s pass, then it asks nothing more', async () => {
    await answer([ana]);

    fixture.destroy();
    halfMinute();

    http.expectNone('/api/v1/canteen/settings');
  });
  describe('Scan ticket (D64)', () => {
    const dialog = () => page().querySelector('dialog')!;
    const scanButton = () => page().querySelector<HTMLButtonElement>('[data-scan]')!;
    /** Opens the scanner and has it read a code. */
    const scan = async (code: string) => {
      scanButton().click();
      await fixture.whenStable();
      fixture.debugElement.query(By.directive(QrScannerComponent)).componentInstance.scanned.emit(code);
      await fixture.whenStable();
    };
    const found = () => page().querySelector<HTMLElement>('[data-found]');
    const success = () => page().querySelector('[role=status].bg-ok-soft');

    it('given the page open, when shown, then Scan ticket says it opens a dialog', async () => {
      await answer([ana, bob]);

      expect(scanButton().getAttribute('aria-haspopup')).toBe('dialog');
    });

    it('given the page open, when nothing is clicked, then the camera is not asked for; Scan ticket asks once', async () => {
      await answer([ana, bob]);

      expect(cameraAsked).toBe(0);
      scanButton().click();
      await fixture.whenStable();

      expect(cameraAsked).toBe(1);
    });

    it('given today\'s orders, when Scan ticket is clicked, then the scanner opens in a dialog named Scan a ticket', async () => {
      await answer([ana, bob]);

      scanButton().click();
      await fixture.whenStable();

      expect(dialog().hasAttribute('open')).toBe(true);
      expect(words(dialog().querySelector('h2')!)).toBe('Scan a ticket');
      expect(dialog().querySelector('cc-qr-scanner')).not.toBeNull();
    });

    it('given an order to collect in an ended window, when its ticket is scanned, then the dialog closes, its window opens and its row is outlined with Mark picked up focused', async () => {
      await answer([ana, bob]);

      await scan(orderQrText(ana.id));

      expect(dialog().hasAttribute('open')).toBe(false);
      expect((windows()[2] as HTMLDetailsElement).open).toBe(true);
      expect(found()!.getAttribute('data-order-id')).toBe(ana.id);
      expect(document.activeElement?.textContent?.trim()).toBe('Mark picked up');
      expect(found()!.contains(document.activeElement)).toBe(true);
      expect(words(success()!)).toBe('Ana Pop (SYNTHETIC): order found. Press Mark picked up.');
    });

    it('given a scanned order, when shown, then its status label takes the panel ground, since the row takes the ground of the label', async () => {
      await answer([ana, { ...bob, status: 'NoShow' }]);

      await scan(orderQrText(ana.id));

      expect(found()!.querySelector('[data-status]')!.className).toContain('bg-surface');
      expect(card('Bob').querySelector('[data-status]')!.className).toContain('bg-sunken');
    });

    it('given a search that hides the order, when its ticket is scanned, then the search is cleared and the row shows', async () => {
      await answer([ana, bob]);
      await search('bob');

      await scan(orderQrText(ana.id));

      expect(page().querySelector<HTMLInputElement>('input[type=search]')!.value).toBe('');
      expect(found()!.textContent).toContain('Ana Pop');
    });

    it('given a scanned order, when it is marked picked up, then its row stays outlined and its window stays open', async () => {
      await answer([ana, bob]);
      await scan(orderQrText(ana.id));

      button(found()!, 'Mark picked up')!.click();
      http.expectOne(`/api/v1/orders/${ana.id}/pickup`).flush(null);
      await answer([{ ...ana, status: 'PickedUp' }, bob]);

      expect(found()!.getAttribute('data-order-id')).toBe(ana.id);
      expect((windows()[2] as HTMLDetailsElement).open).toBe(true);
    });

    const done: [string, DayOrder['status'], string][] = [
      ['picked up', 'PickedUp', 'Bob Rusu (SYNTHETIC): this order is already picked up.'],
      ['marked a no-show', 'NoShow', 'Bob Rusu (SYNTHETIC): this order is marked a no-show.'],
      ['cancelled', 'Cancelled', 'Bob Rusu (SYNTHETIC): this order is cancelled.']
    ];
    for (const [what, status, message] of done) {
      it(`given an order already ${what}, when its ticket is scanned, then its row is outlined and the alert says so`, async () => {
        await answer([ana, { ...bob, status }]);

        await scan(orderQrText(bob.id));

        expect(found()!.textContent).toContain('Bob Rusu');
        expect(page().querySelector('[role=alert]')!.textContent).toContain(message);
      });
    }

    it('given an order whose student has no name, when its ticket is scanned, then the message says Unknown student', async () => {
      const nameless = dayOrder({ studentName: null, pickupStart: '12:15:00', pickupEnd: '12:30:00' });
      await answer([nameless]);

      await scan(orderQrText(nameless.id));

      expect(words(success()!)).toBe('Unknown student: order found. Press Mark picked up.');
    });

    it('given a code that is not our ticket, when scanned, then the alert says so, nothing is outlined and nothing is asked', async () => {
      await answer([ana, bob]);

      await scan('https://example.com/');

      expect(page().querySelector('[role=alert]')!.textContent).toContain('This code is not a CampusCanteen ticket.');
      expect(found()).toBeNull();
    });

    it('given a ticket not on the list, when scanned, then the day is read again, and an order placed since is shown', async () => {
      await answer([bob]);
      const late = dayOrder({ studentName: 'Late Student (SYNTHETIC)', pickupStart: '12:15:00', pickupEnd: '12:30:00' });

      await scan(orderQrText(late.id));
      await answer([bob, late]);

      expect(found()!.textContent).toContain('Late Student');
      expect(words(success()!)).toBe('Late Student (SYNTHETIC): order found. Press Mark picked up.');
    });

    it('given a ticket of another day, when scanned, then after reading the day again the alert says it is not one of today\'s orders', async () => {
      await answer([ana, bob]);

      await scan(orderQrText('0195b000-0000-7000-8000-999999999999'));
      await answer([ana, bob]);

      expect(page().querySelector('[role=alert]')!.textContent).toContain('This ticket is not one of today’s orders.');
      expect(found()).toBeNull();
    });

    it('given a ticket not on the list, when reading the day again fails, then only the failure shows', async () => {
      await answer([ana, bob]);

      await scan(orderQrText('0195b000-0000-7000-8000-999999999999'));
      const p = problem('Server.Error', 500);
      http.expectOne('/api/v1/canteen/settings').flush(p.body, p.init);
      await fixture.whenStable();

      const alert = page().querySelector('[role=alert]')!.textContent!;
      expect(alert).toContain('Server.Error (detail from the API)');
      expect(alert).not.toContain('not one of today’s orders');
    });

    it('given the scanner open, when it is closed, then the dialog closes and nothing is outlined', async () => {
      await answer([ana, bob]);
      scanButton().click();
      await fixture.whenStable();

      page().querySelector<HTMLButtonElement>('[data-dialog-close]')!.click();
      await fixture.whenStable();

      expect(dialog().hasAttribute('open')).toBe(false);
      expect(found()).toBeNull();
    });
  });
});
