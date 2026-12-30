import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { StudentMenuPageComponent } from './student-menu-page.component';
import { CanteenSettings, CartLine, DailyMenu, Product } from '../../core/models/api.models';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { CART_SAVE_DELAY_MS, CartStore } from '../../core/state/cart.store';
import { words } from '../../../testing/dom';
import { entry, menu, placedOrder, problem, product, settings, slot, studentOrder, wallet } from '../../../testing/api-fakes';
import { WalletsApiService } from '../../core/api/wallets-api.service';
import { of } from 'rxjs';

/** The wallet's balance for the ticket's *Pay with* (D66), answered at once: the specs count every other request. */
const walletsApi = { getMyWallet: vi.fn(() => of(wallet({ balance: 20 }))) };

describe('StudentMenuPageComponent', () => {
  let fixture: ComponentFixture<StudentMenuPageComponent>;
  let http: HttpTestingController;
  const soup = product({ name: 'Tomato soup', category: 'Soup' });
  const pasta = product({ name: 'Pasta', category: 'Main' });
  const today = menu('2026-11-02', [entry(soup.id)]);
  const tomorrow = menu('2026-11-03', [entry(soup.id, { portionsLeft: 2 }), entry(pasta.id)], [slot('12:00', { capacity: 1, booked: 1 }), slot('12:15')]);

  const text = () => fixture.nativeElement.textContent as string;
  const buttons = () => Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[];
  const buttonWith = (label: string) => buttons().find(b => b.textContent!.includes(label))!;

  /**
   * Answers the cart's reads of a day's saved cart (route 35, D60) sent so far: `lines` for every day asked, and returns
   * the days asked.
   */
  function answerCarts(lines: CartLine[] = []): string[] {
    return http.match(r => r.url === '/api/v1/cart' && r.method === 'GET').map(request => {
      const date = request.request.params.get('date')!;
      request.flush({ date, pickupStart: null, lines });
      return date;
    });
  }

  /** Answers the page's three loads: the canteen settings, then the menus and the active dishes; then the chosen day's cart. */
  function answerLoad(canteen: CanteenSettings, menus: DailyMenu[], products: Product[], lines: CartLine[] = []): void {
    http.expectOne('/api/v1/canteen/settings').flush(canteen);
    http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: menus });
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: products });
    answerCarts(lines);
    fixture.detectChanges();
  }

  beforeEach(() => {
    localStorage.clear();
    // The cart saves CART_SAVE_DELAY_MS after a change (D60): the clock moves only when a spec moves it.
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: WalletsApiService, useValue: walletsApi }] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(StudentMenuPageComponent);
    fixture.detectChanges();
  });

  /** Answers the shown day's waitlist reads (route 58, D70) sent so far: `ids` are the dishes the student waits for. */
  function answerWaitlists(ids: string[] = []): void {
    http.match(r => r.url === '/api/v1/me/waitlist' && r.method === 'GET')
      .filter(request => !request.cancelled)
      .forEach(request => request.flush({ menuDate: request.request.params.get('date'), menuItemIds: ids }));
  }

  /** Answers the student's stars (route 61, R43) still asked: `ids` are the starred dishes. */
  function answerFavourites(ids: string[] = []): void {
    http.match(r => r.url === '/api/v1/me/favourites' && r.method === 'GET')
      .filter(request => !request.cancelled)
      .forEach(request => request.flush({ items: ids.map(menuItemId => ({ menuItemId, name: 'Dish', category: 'Soup', price: 10, isActive: true, starredAtUtc: '2026-11-01T08:00:00Z' })) }));
  }

  afterEach(() => {
    vi.useRealTimers();
    answerWaitlists();
    answerFavourites();
    http.verify();
  });

  it('given the API settings, when loading, then it asks for the menus from the API\'s today to 14 days later', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-30' }));

    const range = http.expectOne(r => r.url === '/api/v1/daily-menus').request.params;
    expect(range.get('from')).toBe('2026-11-30');
    expect(range.get('to')).toBe('2026-12-14');
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [] });
  });

  it('given today closed and a menu tomorrow, when loaded, then tomorrow is chosen and today is marked closed', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('Menu for Tue 3 Nov');
    expect(buttonWith('Today, Mon 2 Nov').textContent).toContain('closed');
    expect(text()).toContain('2 left');
  });

  it('given a menu and a search, when loaded, then the hero band counts the portions left across the whole menu and its sold-out dishes', () => {
    const lean = menu('2026-11-03', [entry(soup.id, { portionsLeft: 0 }), entry(pasta.id, { portionsLeft: 7 })]);
    answerLoad(settings({ todayOrdersClosed: true }), [today, lean], [soup, pasta]);

    fixture.componentInstance.search.set('pasta');
    fixture.detectChanges();

    const hero = fixture.nativeElement.querySelector('[data-hero-portions]') as HTMLElement;
    expect(words(hero)).toContain('7 of 20 portions left on this menu');
    expect(words(hero)).toContain('Soup 0 Main 7');
    expect(hero.textContent).toContain('1 dish sold out');
  });

  it('given today open, when loaded, then the heading names today\'s menu', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    expect(fixture.nativeElement.querySelector('h1').textContent).toContain('Today’s menu, Mon 2 Nov');
  });

  it('given the API\'s cutoff, when loaded, then it shows that cutoff', () => {
    answerLoad(settings({ orderCutoffLocal: '23:59:00' }), [today], [soup]);

    expect(text()).toContain('23:59');
  });

  it('given today closed, when choosing today, then the closed notice shows and Add to cart is disabled', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    buttonWith('Today, Mon 2 Nov').click();
    answerCarts();
    fixture.detectChanges();

    expect(text()).toContain('Ordering closed at 10:00. You can still look, or pick a later day.');
    expect(buttonWith('Ordering closed').disabled).toBe(true);
  });

  it('given no menu published, when loaded, then it says so, without the allergen note', () => {
    answerLoad(settings(), [], [soup]);

    expect(text()).toContain('No menu published yet');
    expect(fixture.nativeElement.querySelector('[data-allergen-note]')).toBeNull();
  });

  it('given a menu of several dishes, when loaded, then the allergen note shows once and each pan shows its allergens (D49)', () => {
    const milky = product({ ...pasta, allergens: ['Gluten', 'Milk'] });
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, milky]);

    const notes = Array.from(fixture.nativeElement.querySelectorAll('[data-allergen-note]')) as HTMLElement[];
    const allergens = Array.from(fixture.nativeElement.querySelectorAll('[data-pan-allergens]')).map(item => words(item as HTMLElement));
    expect(notes.map(note => note.textContent!.trim())).toEqual(['Allergens are entered by the canteen. If you have an allergy, check at the counter.']);
    expect(allergens).toEqual(['No allergens listed', 'Allergens: Gluten, Milk']);
  });

  it('given the settings cannot be loaded, when loading, then the API\'s message shows', () => {
    const error = problem('Server.Unexpected', 500, 'Something broke on the server.');

    http.expectOne('/api/v1/canteen/settings').flush(error.body, error.init);
    fixture.detectChanges();

    expect(text()).toContain('Something broke on the server.');
  });

  it('given dishes in the cart, when placing the order, then it sends the day, the first free window, the lines and the language and opens the order', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();
    fixture.detectChanges();

    buttonWith('Place pre-order').click();

    const request = http.expectOne('/api/v1/orders');
    expect(request.request.body).toEqual({
      menuDate: '2026-11-03',
      pickupStart: '12:15:00',
      lines: [{ menuItemId: soup.id, quantity: 1 }],
      language: 'en', payment: 'AtCounter'
    });
    const order = placedOrder();
    request.flush(order);
    expect(navigate).toHaveBeenCalledWith(['/orders', order.id], { queryParams: { placed: 1 } });
    expect(TestBed.inject(CartStore).count()).toBe(0);
  });

  it('given dishes in the cart for a later day, when the page is shown again, then that day and its dishes are kept', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);
    buttonWith('Tue 3 Nov').click();
    answerCarts();
    fixture.detectChanges();
    buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();

    fixture = TestBed.createComponent(StudentMenuPageComponent);
    fixture.detectChanges();
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('Menu for Tue 3 Nov');
    expect(TestBed.inject(CartStore).count()).toBe(1);
  });

  it('given a menu with dishes of several categories, when loaded, then they show as the serving line: soup, main, side, dessert, each by name', () => {
    const dessert = product({ id: 'd', name: 'Papanasi', category: 'Dessert' });
    const side = product({ id: 's', name: 'Rice', category: 'Side' });
    const beans = product({ id: 'b', name: 'Beans', category: 'Main' });
    answerLoad(settings(), [menu('2026-11-02', [entry(dessert.id), entry(pasta.id), entry(side.id), entry(soup.id), entry(beans.id)])], [soup, pasta, side, dessert, beans]);

    const headings = Array.from(fixture.nativeElement.querySelectorAll('h2') as NodeListOf<HTMLElement>).map(h => h.textContent!.replace(/\s+/g, ' ').trim());
    const names = Array.from(fixture.nativeElement.querySelectorAll('cc-product-card h3') as NodeListOf<HTMLElement>).map(h => h.textContent!.trim());
    expect(headings.filter(h => h !== 'Your ticket')).toEqual(['Soup 1', 'Main 2', 'Side 1', 'Dessert 1']);
    expect(names).toEqual(['Tomato soup', 'Beans', 'Pasta', 'Rice', 'Papanasi']);
  });

  it('given groups of one, two and three dishes, when loaded, then each takes only the columns it fills, and the category is in its heading alone', () => {
    const dishes = [soup, pasta, product({ name: 'Beans', category: 'Main' }), ...['Cake', 'Pie', 'Tart'].map(name => product({ name, category: 'Dessert' }))];
    answerLoad(settings(), [menu('2026-11-02', dishes.map(each => entry(each.id)))], dishes);

    const groups = Array.from(fixture.nativeElement.querySelectorAll('section[aria-label]')) as HTMLElement[];
    expect(groups.map(group => [group.getAttribute('aria-label'), /col-span-\S+/.exec(group.className)?.[0] ?? 'one', group.className.includes('xl:col-span-3')]))
      .toEqual([['Soup', 'one', false], ['Main', 'col-span-2', false], ['Dessert', 'col-span-2', true]]);
    expect(groups[0].querySelector('cc-pan')!.textContent).not.toContain('Soup 1');
    expect(groups[0].querySelector('cc-pan p')!.textContent).toContain('RON');
  });

  it('given today open, when loaded, then the cutoff line counts down from the API\'s time', () => {
    answerLoad(settings({ nowLocal: '08:55:00' }), [today], [soup]);

    expect(text()).toContain('Orders close in 1 h 5 min, at 10:00.');
  });

  it('given a later day chosen, when shown, then the cutoff line names that day\'s cutoff', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    buttonWith('Tue 3 Nov').click();
    answerCarts();
    fixture.detectChanges();

    expect(text()).toContain('Orders close at 10:00 on Tue 3 Nov.');
  });

  it('given ?day= from the week page, when loaded, then that day is chosen even though an earlier one is open', () => {
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);
    fixture = TestBed.createComponent(StudentMenuPageComponent);

    fixture.componentRef.setInput('day', '2026-11-03');
    fixture.detectChanges();
    answerLoad(settings(), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('Menu for Tue 3 Nov');
  });

  it('given the menus still loading, when shown, then it says so', () => {
    expect(text()).toContain('Loading the menus…');

    answerLoad(settings(), [today], [soup]);
  });

  it('given an empty cart, when loaded, then no ticket bar shows; given a dish added, then the bar links to the ticket with the count and total', () => {
    answerLoad(settings(), [today], [soup]);
    expect(fixture.nativeElement.querySelector('a[href="/ticket"]')).toBeNull();

    buttonWith('Add to cart').click();
    fixture.detectChanges();

    const bar: HTMLAnchorElement = fixture.nativeElement.querySelector('a[href="/ticket"]');
    expect(bar.textContent!.replace(/\s+/g, ' ')).toContain('Ticket, 1 dish12.50 RON');
  });

  it('given a search that matches nothing, when typing, then it says no dish matches', () => {
    answerLoad(settings(), [today], [soup]);

    fixture.componentInstance.search.set('zzz');
    fixture.detectChanges();

    expect(text()).toContain('No dish on this menu matches “zzz”.');
  });

  it('given a search, when typing a dish name, then only the matching dishes show', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    fixture.componentInstance.search.set('pas');
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelectorAll('cc-product-card').length).toBe(1);
    expect(text()).toContain('Pasta');
  });

  it('given the API refuses the order, when placing it, then its message shows and the menus reload', () => {
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);
    buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();
    fixture.detectChanges();
    const refusal = problem('Order.AlreadyExists', 409);

    buttonWith('Place pre-order').click();
    http.expectOne('/api/v1/orders').flush(refusal.body, refusal.init);
    const save = http.expectOne({ method: 'PUT', url: '/api/v1/cart' });
    save.flush(null);
    answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

    expect(text()).toContain('You already have an order for this day.');
    expect(text()).toContain('Menu for Tue 3 Nov');
    expect(save.request.body.lines).toEqual([{ menuItemId: soup.id, quantity: 1 }]);
  });

  describe('the saved cart (D60)', () => {
    it('given a saved cart for the day chosen, when loaded, then it is read for that day and the ticket holds it', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);
      fixture = TestBed.createComponent(StudentMenuPageComponent);
      TestBed.inject(CartStore).reset();
      fixture.detectChanges();

      http.expectOne('/api/v1/canteen/settings').flush(settings({ todayOrdersClosed: true }));
      http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: [today, tomorrow] });
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup, pasta] });
      const days = answerCarts([{ menuItemId: pasta.id, quantity: 2 }]);
      fixture.detectChanges();

      expect(days).toEqual(['2026-11-03']);
      expect(TestBed.inject(CartStore).quantityOf(pasta.id)).toBe(2);
      expect(fixture.nativeElement.querySelector('a[href="/ticket"]').textContent).toContain('Ticket, 2 dishes');
    });

    it('given another day chosen, when it opens, then that day’s saved cart is read', () => {
      answerLoad(settings(), [today, tomorrow], [soup, pasta]);

      buttonWith('Tue 3 Nov').click();
      const days = answerCarts([{ menuItemId: soup.id, quantity: 1 }]);
      fixture.detectChanges();

      expect(days).toEqual(['2026-11-03']);
      expect(TestBed.inject(CartStore).quantityOf(soup.id)).toBe(1);
    });

    it('given a dish added, when the delay has passed, then the day’s whole cart is saved with the window shown', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

      buttons().filter(b => b.textContent!.includes('Add to cart'))[1].click();
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      const save = http.expectOne({ method: 'PUT', url: '/api/v1/cart' });
      expect(save.request.body).toEqual({ date: '2026-11-03', pickupStart: '12:15:00', lines: [{ menuItemId: pasta.id, quantity: 1 }] });
      save.flush(null);
    });
  });

  describe('?change= (R20)', () => {
    const order = studentOrder({ menuDate: '2026-11-03', pickupStart: '12:00:00', lines: [{ menuItemId: soup.id, name: 'Tomato soup', quantity: 2, liked: null, unitPrice: 12.5 }] });

    /** Answers the first load, then opens `?day=` and `?change=` and answers the load they start, with the orders. */
    function openChange(orders: ReturnType<typeof studentOrder>[], products: Product[] = [soup, pasta]): void {
      answerLoad(settings(), [today, tomorrow], [soup, pasta]);
      fixture.componentRef.setInput('day', '2026-11-03');
      fixture.componentRef.setInput('change', order.id);
      fixture.detectChanges();
      http.expectOne('/api/v1/canteen/settings').flush(settings());
      http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: [today, tomorrow] });
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: products });
      http.expectOne(r => r.url === '/api/v1/me/orders').flush({ items: orders, page: 1, pageSize: 20, totalCount: orders.length });
      answerCarts([{ menuItemId: pasta.id, quantity: 3 }]);
      fixture.detectChanges();
    }

    it('given the load failing, when opened to change an order, then only the load\'s message shows, not that the order cannot change', () => {
      answerLoad(settings(), [today, tomorrow], [soup, pasta]);
      fixture.componentRef.setInput('day', '2026-11-03');
      fixture.componentRef.setInput('change', order.id);
      fixture.detectChanges();
      http.expectOne('/api/v1/canteen/settings').flush(settings());
      http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: [today, tomorrow] });
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup, pasta] });

      http.expectOne(r => r.url === '/api/v1/me/orders').flush(null, { status: 500, statusText: 'Server Error' });
      fixture.detectChanges();

      expect(text()).toContain('The menus could not be loaded. Please try again.');
      expect(text()).not.toContain('This order can no longer be changed');
      expect(TestBed.inject(CartStore).changing()).toBeNull();
    });

    it('given a placed order, when opened to change it, then the ticket holds its dishes and window and saves instead of placing', () => {
      openChange([order]);

      expect(text()).toContain('Changing order #' + order.id.slice(-6).toUpperCase());
      expect(TestBed.inject(CartStore).quantityOf(soup.id)).toBe(2);
      expect(TestBed.inject(CartStore).pickupStart()).toBe('12:00:00');
      expect(buttonWith('Save changes').disabled).toBe(false);
    });

    it('given a change, when saving it, then it sends PUT with the new lines and opens the order as changed', () => {
      openChange([order]);
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
      // The order's 2 soups are the soup's share (R29), so pasta's is the only Add to cart.
      buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();
      fixture.detectChanges();

      buttonWith('Save changes').click();

      const request = http.expectOne(`/api/v1/orders/${order.id}`);
      expect(request.request.method).toBe('PUT');
      expect(request.request.body).toEqual({
        pickupStart: '12:00:00',
        lines: [{ menuItemId: soup.id, quantity: 2 }, { menuItemId: pasta.id, quantity: 1 }]
      });
      request.flush(placedOrder({ id: order.id }));
      expect(navigate).toHaveBeenCalledWith(['/orders', order.id], { queryParams: { changed: 1 } });
    });

    it('given a change the API refuses, when saving it, then the refusal shows and the change stays in the ticket', () => {
      openChange([order]);
      const full = problem('PickupSlot.Full', 409);

      buttonWith('Save changes').click();
      http.expectOne(`/api/v1/orders/${order.id}`).flush(full.body, full.init);
      http.expectOne('/api/v1/canteen/settings').flush(settings());
      http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: [today, tomorrow] });
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup, pasta] });
      fixture.detectChanges();

      expect(text()).toContain('That pickup window just filled up. Choose another one.');
      expect(TestBed.inject(CartStore).changing()?.orderId).toBe(order.id);
    });

    it('given an order no longer placed, when opened to change it, then the page says so and the ticket is not started', () => {
      openChange([{ ...order, status: 'Cancelled' }]);

      expect(text()).toContain('This order can no longer be changed.');
      expect(TestBed.inject(CartStore).changing()).toBeNull();
    });

    it('given a dish of the order no longer offered, when opened to change it, then the page says saving drops it', () => {
      openChange([order], [pasta]);

      expect(text()).toContain('A dish of this order is no longer offered');
      expect(TestBed.inject(CartStore).changing()?.orderId).toBe(order.id);
    });
  });

  describe('?again= (Sprint 9 item 1)', () => {
    const cake = product({ name: 'Cake', category: 'Dessert' });
    const past = studentOrder({
      id: 'past-order', menuDate: '2026-10-27', status: 'PickedUp',
      lines: [
        { menuItemId: soup.id, name: 'Tomato soup', quantity: 1, liked: null, unitPrice: 12.5 },
        { menuItemId: pasta.id, name: 'Pasta', quantity: 1, liked: null, unitPrice: 20 }
      ]
    });
    const notice = () => (fixture.nativeElement.querySelector('[data-again-notice]') as HTMLElement | null)?.textContent?.trim() ?? '';

    /** Answers the first load, then opens `?again=` and answers the load it starts, with `orders`, and the day's saved cart. */
    function openAgain(orders: ReturnType<typeof studentOrder>[], canteen = settings(), id = past.id): void {
      answerLoad(canteen, [today, tomorrow], [soup, pasta, cake]);
      fixture.componentRef.setInput('again', id);
      fixture.detectChanges();
      http.expectOne('/api/v1/canteen/settings').flush(canteen);
      http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: [today, tomorrow] });
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup, pasta, cake] });
      http.expectOne(r => r.url === '/api/v1/me/orders').flush({ items: orders, page: 1, pageSize: 20, totalCount: orders.length });
      answerCarts();
      fixture.detectChanges();
    }

    it('given a past order and today open, when opened to order it again, then today\'s ticket holds the dishes on today\'s menu and says so', () => {
      openAgain([past]);

      const cart = TestBed.inject(CartStore);
      expect(fixture.componentInstance.menuDate()).toBe('2026-11-02');
      expect(cart.quantityOf(soup.id)).toBe(1);
      expect(cart.quantityOf(pasta.id)).toBe(0);
      expect(notice()).toBe('The dishes of your order of Tue 27 Oct are on your ticket for Mon 2 Nov – check them and choose a pickup window. Left out, not on this menu or none left: Pasta.');
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      const save = http.expectOne(r => r.url === '/api/v1/cart' && r.method === 'PUT');
      expect(save.request.body.lines).toEqual([{ menuItemId: soup.id, quantity: 1 }]);
      save.flush(null);
    });

    it('given an order placed for today, when ordering again, then tomorrow is filled, capped at what one order may take', () => {
      const placedToday = studentOrder({ id: 'today-order', menuDate: '2026-11-02', status: 'Placed' });
      const big = { ...past, lines: [{ ...past.lines[0], quantity: 3 }, past.lines[1], { menuItemId: cake.id, name: 'Cake', quantity: 1, liked: null, unitPrice: 6 }] };

      openAgain([placedToday, big]);

      const cart = TestBed.inject(CartStore);
      expect(fixture.componentInstance.menuDate()).toBe('2026-11-03');
      expect(cart.quantityOf(soup.id)).toBe(2);
      expect(cart.quantityOf(pasta.id)).toBe(1);
      expect(notice()).toContain('on your ticket for Tue 3 Nov');
      expect(notice()).toContain('Left out, not on this menu or none left: Cake.');
      expect(notice()).toContain('Fewer portions than last time, as many as one order can take now: Tomato soup.');
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      http.expectOne(r => r.url === '/api/v1/cart' && r.method === 'PUT').flush(null);
    });

    it('given today closed and an order placed for tomorrow, when ordering again, then nothing is added and the page says why', () => {
      const placedTomorrow = studentOrder({ id: 'tomorrow-order', menuDate: '2026-11-03', status: 'Placed' });

      openAgain([placedTomorrow, past], settings({ todayOrdersClosed: true }));
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(notice()).toContain('No menu day is open for orders without an order of yours');
      expect(TestBed.inject(CartStore).count()).toBe(0);
    });

    it('given no dish of the order on the day\'s menu, when ordering again, then the page says none could be ordered', () => {
      const cakeOnly = { ...past, lines: [{ menuItemId: cake.id, name: 'Cake', quantity: 1, liked: null, unitPrice: 6 }] };

      openAgain([cakeOnly]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);

      expect(notice()).toBe('None of the dishes of your order of Tue 27 Oct can be ordered for Mon 2 Nov: they are not on its menu or none are left.');
      expect(TestBed.inject(CartStore).count()).toBe(0);
    });

    it('given the load failing, when opened to order again, then only the load\'s message shows, not that the order was not found', () => {
      answerLoad(settings(), [today, tomorrow], [soup, pasta, cake]);
      fixture.componentRef.setInput('again', past.id);
      fixture.detectChanges();
      http.expectOne('/api/v1/canteen/settings').flush(settings());
      http.expectOne(r => r.url === '/api/v1/daily-menus').flush({ items: [today, tomorrow] });
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup, pasta, cake] });

      http.expectOne(r => r.url === '/api/v1/me/orders').flush(null, { status: 500, statusText: 'Server Error' });
      fixture.detectChanges();

      expect(text()).toContain('The menus could not be loaded. Please try again.');
      expect(notice()).toBe('');
      expect(TestBed.inject(CartStore).count()).toBe(0);
    });

    it('given an order the API does not list, when ordering it again, then the page says it could not be found', () => {
      openAgain([past], settings(), 'unknown-order');

      expect(notice()).toContain('This order could not be found.');
      expect(TestBed.inject(CartStore).count()).toBe(0);
    });

    it('given a change of an order in progress, when ordering again, then the change is dropped for a new order', () => {
      TestBed.inject(CartStore).startChange(studentOrder({ menuDate: '2026-11-03' }), []);

      openAgain([past]);

      expect(TestBed.inject(CartStore).changing()).toBeNull();
      expect(TestBed.inject(CartStore).quantityOf(soup.id)).toBe(1);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      http.expectOne(r => r.url === '/api/v1/cart' && r.method === 'PUT').flush(null);
    });

    it('given the notice shown, when another day is chosen, then it goes', () => {
      openAgain([past]);
      vi.advanceTimersByTime(CART_SAVE_DELAY_MS);
      http.expectOne(r => r.url === '/api/v1/cart' && r.method === 'PUT').flush(null);

      buttonWith('Tue 3 Nov').click();
      answerCarts();
      fixture.detectChanges();

      expect(notice()).toBe('');
    });
  });

  describe('allergen filter (D49)', () => {
    const milkPasta = product({ ...pasta, allergens: ['Gluten', 'Milk'] });
    const eggCake = product({ id: 'cake', name: 'Egg cake', category: 'Dessert', allergens: ['Eggs', 'Milk'] });

    const toggleButton = () => fixture.nativeElement.querySelector('[data-allergen-toggle]') as HTMLButtonElement;
    const checkbox = (allergen: string) =>
      fixture.nativeElement.querySelector(`label[data-allergen="${allergen}"] input[type="checkbox"]`) as HTMLInputElement;
    const dishNames = () =>
      Array.from(fixture.nativeElement.querySelectorAll('cc-product-card h3') as NodeListOf<HTMLElement>).map(h => h.textContent!.trim());

    it('given Milk chosen, when filtering, then the dish listing Milk is hidden and the dish with none listed stays with No allergens listed', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, milkPasta]);

      toggleButton().click();
      fixture.detectChanges();
      checkbox('Milk').click();
      fixture.detectChanges();

      expect(dishNames()).toEqual(['Tomato soup']);
      const allergens = fixture.nativeElement.querySelector('[data-pan-allergens]') as HTMLElement;
      expect(words(allergens)).toBe('No allergens listed');
      expect(fixture.nativeElement.querySelector('[data-filter-status]').textContent).toContain('1 dish hidden');
    });

    it('given allergens chosen, when the disclosure is closed, then the button shows how many are chosen and Show all clears them', () => {
      const three = menu('2026-11-03', [entry(soup.id), entry(milkPasta.id), entry(eggCake.id)]);
      answerLoad(settings({ todayOrdersClosed: true }), [today, three], [soup, milkPasta, eggCake]);

      toggleButton().click();
      fixture.detectChanges();
      checkbox('Milk').click();
      checkbox('Eggs').click();
      toggleButton().click();
      fixture.detectChanges();

      expect(toggleButton().getAttribute('aria-expanded')).toBe('false');
      expect(fixture.nativeElement.querySelector('[data-filter-count]').textContent!.trim()).toBe('2');
      expect(fixture.nativeElement.querySelector('[data-filter-status]').textContent).toContain('2 dishes hidden');

      buttonWith('Show all').click();
      fixture.detectChanges();

      expect(dishNames()).toEqual(['Tomato soup', 'Pasta', 'Egg cake']);
      expect(fixture.nativeElement.querySelector('[data-filter-count]')).toBeNull();
      expect(fixture.nativeElement.querySelector('[data-filter-status]')).toBeNull();
      expect(TestBed.inject(AllergenFilterStore).avoided()).toEqual([]);
    });

    it('given an allergen filter and a search, when both are set, then only dishes passing both show', () => {
      const rice = product({ id: 'rice', name: 'Tomato rice', category: 'Side', allergens: [] });
      const rich = menu('2026-11-03', [entry(soup.id), entry(milkPasta.id), entry(rice.id)]);
      answerLoad(settings({ todayOrdersClosed: true }), [today, rich], [soup, milkPasta, rice]);

      TestBed.inject(AllergenFilterStore).toggle('Milk');
      fixture.componentInstance.search.set('rice');
      fixture.detectChanges();

      expect(dishNames()).toEqual(['Tomato rice']);
    });

    it('given every dish hidden by the filter, when shown, then the empty state says so and Show all restores the menu', () => {
      const milkyMenu = menu('2026-11-03', [entry(milkPasta.id), entry(eggCake.id)]);
      answerLoad(settings({ todayOrdersClosed: true }), [today, milkyMenu], [milkPasta, eggCake]);

      TestBed.inject(AllergenFilterStore).toggle('Milk');
      fixture.detectChanges();

      const empty = fixture.nativeElement.querySelector('[data-all-hidden]') as HTMLElement;
      expect(empty.textContent).toContain('Every dish on this menu is hidden by your allergen filter.');
      expect(fixture.nativeElement.querySelectorAll('cc-product-card').length).toBe(0);

      buttonWith('Show all').click();
      fixture.detectChanges();

      expect(dishNames()).toEqual(['Pasta', 'Egg cake']);
    });

    it('given dishes hidden by the filter, when shown, then the hero counts stay about the whole menu and a dish already in the cart stays on the ticket', () => {
      const lean = menu('2026-11-03', [entry(soup.id, { portionsLeft: 0 }), entry(milkPasta.id, { portionsLeft: 7 })]);
      answerLoad(settings({ todayOrdersClosed: true }), [today, lean], [soup, milkPasta]);
      buttons().filter(b => b.textContent!.includes('Add to cart'))[0].click();
      fixture.detectChanges();

      TestBed.inject(AllergenFilterStore).toggle('Milk');
      fixture.detectChanges();

      expect(dishNames()).toEqual(['Tomato soup']);
      const hero = fixture.nativeElement.querySelector('[data-hero-portions]') as HTMLElement;
      expect(words(hero)).toContain('7 of 20 portions left on this menu');
      expect(hero.textContent).toContain('1 dish sold out');
      expect(TestBed.inject(CartStore).quantityOf(milkPasta.id)).toBe(1);
      expect(fixture.nativeElement.querySelector('cc-cart-panel').textContent).toContain('Pasta');
    });
  });

  describe('the waitlist (R41, D70)', () => {
    const lean = menu('2026-11-03', [entry(soup.id, { portionsLeft: 0 }), entry(pasta.id, { portionsLeft: 7 })]);
    const soupCard = () => Array.from(fixture.nativeElement.querySelectorAll('cc-product-card') as NodeListOf<HTMLElement>).find(card => card.textContent!.includes('Tomato soup'))!;
    const wait = () => soupCard().querySelector('[data-wait]') as HTMLButtonElement;

    function waitlistOf(ids: string[]): void {
      const request = http.expectOne(r => r.url === '/api/v1/me/waitlist' && r.method === 'GET');
      expect(request.request.params.get('date')).toBe('2026-11-03');
      request.flush({ menuDate: '2026-11-03', menuItemIds: ids });
      fixture.detectChanges();
    }

    it('given the shown day, when loaded, then it reads the student’s waitlist and marks the dishes waited for', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, lean], [soup, pasta]);

      waitlistOf([soup.id]);

      expect(wait().getAttribute('aria-pressed')).toBe('true');
    });

    it('given a sold-out dish, when Tell me when it’s back is pressed, then it PUTs the day and the dish and the button is pressed', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, lean], [soup, pasta]);
      waitlistOf([]);

      wait().click();
      const request = http.expectOne(r => r.url === '/api/v1/me/waitlist' && r.method === 'PUT');
      expect(request.request.body).toEqual({ menuDate: '2026-11-03', menuItemId: soup.id });
      request.flush(null);
      fixture.detectChanges();

      expect(wait().getAttribute('aria-pressed')).toBe('true');
    });

    it('given the student waits, when the button is pressed again, then it DELETEs and the button is no longer pressed', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, lean], [soup, pasta]);
      waitlistOf([soup.id]);

      wait().click();
      const request = http.expectOne(r => r.url === '/api/v1/me/waitlist' && r.method === 'DELETE');
      expect(request.request.params.get('menuItemId')).toBe(soup.id);
      request.flush(null);
      fixture.detectChanges();

      expect(wait().getAttribute('aria-pressed')).toBe('false');
    });

    it('given portions came back meanwhile, when joining is refused, then the menu is read again and the dish can be added', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, lean], [soup, pasta]);
      waitlistOf([]);

      wait().click();
      const refusal = problem('Waitlist.NotSoldOut', 409);
      http.expectOne(r => r.url === '/api/v1/me/waitlist' && r.method === 'PUT').flush(refusal.body, refusal.init);
      answerLoad(settings({ todayOrdersClosed: true }), [today, tomorrow], [soup, pasta]);

      expect(soupCard().querySelector('[data-wait]')).toBeNull();
      expect(soupCard().textContent).toContain('Add to cart');
    });

    it('given another refusal, when it answers, then it shows under the dish and the button is not pressed', () => {
      answerLoad(settings({ todayOrdersClosed: true }), [today, lean], [soup, pasta]);
      waitlistOf([]);

      wait().click();
      http.expectOne(r => r.url === '/api/v1/me/waitlist' && r.method === 'PUT').flush(null, { status: 500, statusText: 'Server Error' });
      fixture.detectChanges();

      expect(soupCard().querySelector('[data-wait-error]')?.textContent).toContain('This could not be saved.');
      expect(wait().getAttribute('aria-pressed')).toBe('false');
    });
  });
  describe('the stars (R43)', () => {
    const bean = product({ name: 'Bean soup', category: 'Soup' });
    const twoSoups = menu('2026-11-03', [entry(bean.id), entry(soup.id)]);
    const cards = () => Array.from(fixture.nativeElement.querySelectorAll('cc-product-card') as NodeListOf<HTMLElement>);
    const names = () => cards().map(card => card.querySelector('h3')!.textContent!.trim());
    const starOf = (name: string) => cards().find(card => card.textContent!.includes(name))!.querySelector('[data-star]') as HTMLButtonElement;

    it('given a starred dish, when the menu shows, then it comes first in its group and its star is pressed', () => {
      answerFavourites([soup.id]);
      answerLoad(settings({ todayOrdersClosed: true }), [today, twoSoups], [soup, bean]);

      expect(names()).toEqual(['Tomato soup', 'Bean soup']);
      expect(starOf('Tomato soup').getAttribute('aria-pressed')).toBe('true');
      expect(starOf('Bean soup').getAttribute('aria-pressed')).toBe('false');
    });

    it('given no stars, when the menu shows, then the group is by name', () => {
      answerFavourites();
      answerLoad(settings({ todayOrdersClosed: true }), [today, twoSoups], [soup, bean]);

      expect(names()).toEqual(['Bean soup', 'Tomato soup']);
    });

    it('given the stars cannot be read, when the menu shows, then nothing is starred and the menu is by name', () => {
      http.expectOne('/api/v1/me/favourites').flush(null, { status: 500, statusText: 'Server Error' });
      answerLoad(settings({ todayOrdersClosed: true }), [today, twoSoups], [soup, bean]);

      expect(names()).toEqual(['Bean soup', 'Tomato soup']);
      expect(starOf('Bean soup').getAttribute('aria-pressed')).toBe('false');
    });

    it('given a dish not starred, when its star is pressed, then it PUTs the dish, the star is pressed and the card stays in place', () => {
      answerFavourites();
      answerLoad(settings({ todayOrdersClosed: true }), [today, twoSoups], [soup, bean]);

      starOf('Tomato soup').click();
      const request = http.expectOne('/api/v1/me/favourites/' + soup.id);
      expect(request.request.method).toBe('PUT');
      request.flush(null);
      fixture.detectChanges();

      expect(starOf('Tomato soup').getAttribute('aria-pressed')).toBe('true');
      expect(names()).toEqual(['Bean soup', 'Tomato soup']);
    });

    it('given a starred dish, when its star is pressed, then it DELETEs the star and the star is no longer pressed', () => {
      answerFavourites([soup.id]);
      answerLoad(settings({ todayOrdersClosed: true }), [today, twoSoups], [soup, bean]);

      starOf('Tomato soup').click();
      const request = http.expectOne('/api/v1/me/favourites/' + soup.id);
      expect(request.request.method).toBe('DELETE');
      request.flush(null);
      fixture.detectChanges();

      expect(starOf('Tomato soup').getAttribute('aria-pressed')).toBe('false');
    });

    it('given a star on its way, when shown, then that star is aria-disabled until the answer', () => {
      answerFavourites();
      answerLoad(settings({ todayOrdersClosed: true }), [today, twoSoups], [soup, bean]);

      starOf('Tomato soup').click();
      fixture.detectChanges();
      expect(starOf('Tomato soup').getAttribute('aria-disabled')).toBe('true');
      http.expectOne('/api/v1/me/favourites/' + soup.id).flush(null);
      fixture.detectChanges();

      expect(starOf('Tomato soup').getAttribute('aria-disabled')).toBeNull();
    });

    it('given a refusal, when it answers, then it shows under the dish and the star is not pressed', () => {
      answerFavourites();
      answerLoad(settings({ todayOrdersClosed: true }), [today, twoSoups], [soup, bean]);

      starOf('Tomato soup').click();
      http.expectOne('/api/v1/me/favourites/' + soup.id).flush(null, { status: 500, statusText: 'Server Error' });
      fixture.detectChanges();

      const card = cards().find(c => c.textContent!.includes('Tomato soup'))!;
      expect(card.querySelector('[data-star-error]')?.textContent).toContain('Your favourite could not be saved.');
      expect(starOf('Tomato soup').getAttribute('aria-pressed')).toBe('false');
    });
  });
});
