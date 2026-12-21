import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { MenusPageComponent } from './menus-page.component';
import { DailyMenu, Product } from '../../core/models/api.models';
import { entry, forecast, menu, problem, product, settings, slot } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';

// Publishing a menu: the API's today and pickup settings, the active dishes by category, the forecast hint (R10); the
// published menus below it, deleted after a second click (R14).
describe('MenusPageComponent', () => {
  let fixture: ComponentFixture<MenusPageComponent>;
  let http: HttpTestingController;
  const soup = product({ id: SOUP, name: 'Tomato soup', category: 'Soup' });
  const pasta = product({ id: PASTA, name: 'Pasta', category: 'Main', price: 22 });
  const text = () => (fixture.nativeElement.textContent as string).replace(/\s+/g, ' ');
  const hintDishes = () => Array.from(fixture.nativeElement.querySelectorAll('[data-forecast-hint] li') as NodeListOf<HTMLElement>)
    .map(item => Array.from(item.children).map(cell => cell.textContent!.replace(/\s+/g, ' ').trim()).join(' '));
  const page = () => fixture.componentInstance;
  const publishButton = () => (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.includes('Publish daily menu'))!;
  const dishButton = (name: string) => (Array.from(fixture.nativeElement.querySelectorAll('button[aria-pressed]')) as HTMLButtonElement[]).find(b => b.textContent!.includes(name))!;
  const answerMenus = (menus: DailyMenu[] = []) => {
    const request = http.expectOne(r => r.url === '/api/v1/daily-menus' && r.method === 'GET');
    request.flush({ items: menus });
    return request.request;
  };
  const open = async (dishes: Product[] = [soup, pasta], forecastFails = false, forecastBody = forecast(), menus: DailyMenu[] = []) => {
    fixture = TestBed.createComponent(MenusPageComponent);
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
    answerMenus(menus);
    const products = http.expectOne(r => r.url === '/api/v1/menu-items');
    expect(products.request.params.get('isActive')).toBe('true');
    products.flush({ items: dishes });
    const forecastRequest = http.expectOne(r => r.url === '/api/v1/menu/forecast');
    if (forecastFails) forecastRequest.flush(problem('Forecast.NotEnoughHistory', 422).body, problem('Forecast.NotEnoughHistory', 422).init);
    else forecastRequest.flush(forecastBody);
    await fixture.whenStable();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given the API\'s today, when opened, then the menu date starts there and cannot go before it', async () => {
    await open();

    expect(page().menuDate()).toBe('2026-11-02');
    expect(fixture.nativeElement.querySelector('input[type="date"]').getAttribute('min')).toBe('2026-11-02');
    expect(text()).toContain('Students can order until 10:00 on the day.');
  });

  it('given active dishes, when opened, then they are grouped by category in serving-line order', async () => {
    await open();

    const headings = Array.from(fixture.nativeElement.querySelectorAll('section h3') as NodeListOf<HTMLElement>).map(h => h.textContent!.trim());
    expect(headings).toEqual(['Soup', 'Main']);
  });

  it('given a search, when typed, then only matching dishes stay, and none matching says so', async () => {
    await open();

    page().search.set('past');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('button[aria-pressed]').length).toBe(1);

    page().search.set('zzz');
    fixture.detectChanges();
    expect(text()).toContain('No dish matches “zzz”.');
  });

  it('given no active dishes, when opened, then it links to Dishes and publishing stays disabled', async () => {
    await open([]);

    expect(fixture.nativeElement.querySelector('a[href="/manage/dishes"]').textContent).toContain('Add dishes in Dishes');
    expect(publishButton().disabled).toBe(true);
  });

  it('given the API\'s pickup settings, when opened, then it shows 12 windows from 12:00 to 15:00 and a capacity of 20', async () => {
    await open();

    expect(text()).toContain('Students pick one of 12 pickup windows from 12:00 to 15:00.');
    expect(page().capacity()).toBe(20);
  });

  it('given a dish clicked, when clicked again, then it is chosen and then not', async () => {
    await open();

    dishButton('Pasta').click();
    fixture.detectChanges();
    expect(dishButton('Pasta').getAttribute('aria-pressed')).toBe('true');
    expect(text()).toContain('(1 chosen)');

    dishButton('Pasta').click();
    fixture.detectChanges();
    expect(dishButton('Pasta').getAttribute('aria-pressed')).toBe('false');
  });

  it('given a forecast and the dish weights, when two dishes are chosen, then the hint shares the total out by weight (D45)', async () => {
    await open([soup, pasta], false, forecast({ dishWeights: [
      { menuItemId: PASTA, name: 'Pasta', weight: 1.5, daysServed: 30 },
      { menuItemId: SOUP, name: 'Tomato soup', weight: 0.5, daysServed: 30 }
    ] }));

    page().menuDate.set('2026-11-04');
    dishButton('Pasta').click();
    dishButton('Tomato soup').click();
    fixture.detectChanges();

    expect(text()).toContain('Forecast: about 398 portions in total. By how each dish has sold:');
    expect(hintDishes()).toEqual(['Pasta about 299', 'Tomato soup about 99']);
  });

  it('given a chosen dish never served, when shown, then it gets an average share and says it is new', async () => {
    await open();

    page().menuDate.set('2026-11-04');
    dishButton('Pasta').click();
    dishButton('Tomato soup').click();
    fixture.detectChanges();

    expect(hintDishes()).toEqual(['Pasta (new: an average share) about 199', 'Tomato soup (new: an average share) about 199']);
  });

  it('given a forecast day and no dish chosen, when shown, then the hint asks to choose dishes', async () => {
    await open();

    page().menuDate.set('2026-11-03');
    fixture.detectChanges();

    expect(text()).toContain('Forecast: about 412 portions in total. Choose dishes to see it per dish.');
  });

  it('given no forecast, when shown, then the page says so and still publishes', async () => {
    await open([soup, pasta], true);
    dishButton('Pasta').click();
    fixture.detectChanges();

    expect(text()).toContain('No forecast for this date.');
    expect(publishButton().disabled).toBe(false);
  });

  it('given chosen dishes, when publishing, then it posts the date, the portions and every window with its capacity', async () => {
    await open();
    dishButton('Pasta').click();
    page().portions.set(15);
    page().capacity.set(8);
    fixture.detectChanges();

    publishButton().click();
    const request = http.expectOne(r => r.url === '/api/v1/daily-menus' && r.method === 'POST');
    request.flush({});
    answerMenus([menu('2026-11-02', [entry(PASTA, { portionsTotal: 15, portionsLeft: 15 })])]);
    await fixture.whenStable();

    expect(request.request.body.date).toBe('2026-11-02');
    expect(request.request.body.entries).toEqual([{ menuItemId: PASTA, portionsTotal: 15 }]);
    expect(request.request.body.slots.length).toBe(12);
    expect(request.request.body.slots[0]).toEqual({ start: '12:00:00', end: '12:15:00', capacity: 8 });
    expect(fixture.nativeElement.querySelector('[role="status"]').textContent).toContain('Daily menu for Mon 2 Nov published with 1 dish.');
    expect(fixture.nativeElement.querySelector('[data-menu-date="2026-11-02"]').textContent).toContain('Today, Mon 2 Nov');
  });

  it('given a date already published, when publishing, then the API\'s refusal replaces the last success', async () => {
    await open();
    dishButton('Pasta').click();
    fixture.detectChanges();
    publishButton().click();
    http.expectOne(r => r.url === '/api/v1/daily-menus' && r.method === 'POST').flush({});
    answerMenus();
    await fixture.whenStable();

    publishButton().click();
    const refused = problem('DailyMenu.AlreadyPublished', 409);
    http.expectOne(r => r.url === '/api/v1/daily-menus' && r.method === 'POST').flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('A menu is already published for this date.');
    expect(fixture.nativeElement.querySelector('[role="status"]')).toBeNull();
  });

  it('given the dishes or settings fail, when opened, then the banner says so', async () => {
    fixture = TestBed.createComponent(MenusPageComponent);
    const failed = problem('X', 500, '');
    http.expectOne('/api/v1/canteen/settings').flush(failed.body, failed.init);
    http.expectOne(r => r.url === '/api/v1/menu-items').flush(failed.body, failed.init);
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('The dishes could not be loaded.');
    expect(text()).toContain('The pickup windows load with the canteen settings.');
  });
  describe('published menus', () => {
    const MENU = '0195a000-0000-7000-8000-0000000000aa';
    const later = { ...menu('2026-11-04', [entry(SOUP, { portionsTotal: 10, portionsLeft: 7 })], [slot('12:00', { booked: 3 })]), id: MENU };
    const button = (label: string) => fixture.nativeElement.querySelector(`button[aria-label="${label}"]`) as HTMLButtonElement | null;
    const keep = () => (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim() === 'Keep');
    const deleteTwice = () => {
      button('Delete the menu of Wed 4 Nov')!.click();
      fixture.detectChanges();
      button('Confirm delete of the menu of Wed 4 Nov')!.click();
      return http.expectOne(r => r.url === `/api/v1/daily-menus/${MENU}` && r.method === 'DELETE');
    };

    it('given the API\'s today, when opened, then it asks for the menus from today to 14 days ahead (D11)', async () => {
      fixture = TestBed.createComponent(MenusPageComponent);
      http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
      const request = answerMenus();
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [] });
      http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
      await fixture.whenStable();

      expect(request.params.get('from')).toBe('2026-11-02');
      expect(request.params.get('to')).toBe('2026-11-16');
      expect(text()).toContain('No menu is published from today on.');
    });

    it('given an open menu, when Delete is clicked once, then nothing is sent and Keep takes it back', async () => {
      await open([soup, pasta], false, forecast(), [later]);

      button('Delete the menu of Wed 4 Nov')!.click();
      fixture.detectChanges();
      expect(text()).toContain('Delete for good?');

      keep()!.click();
      fixture.detectChanges();
      expect(button('Delete the menu of Wed 4 Nov')).not.toBeNull();
      expect(text()).not.toContain('Delete for good?');
    });

    it('given an open menu, when deleted with the second click, then the list and the forecast are read again and a status says so', async () => {
      await open([soup, pasta], false, forecast(), [later]);

      deleteTwice().flush(null, { status: 204, statusText: 'No Content' });
      answerMenus();
      http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
      await fixture.whenStable();

      expect(fixture.nativeElement.querySelector('#published-title').parentElement.querySelector('[role="status"]').textContent).toContain('The menu of Wed 4 Nov is deleted.');
      expect(fixture.nativeElement.querySelector('[data-menu-date="2026-11-04"]')).toBeNull();
    });

    it.each([
      ['DailyMenu.InUse', 409, 'Students have ordered from this menu, so it cannot be deleted'],
      ['DailyMenu.Locked', 422, 'This menu’s day has closed for orders, so the menu can no longer be changed or deleted.'],
      ['DailyMenu.NotFound', 404, 'There is no menu published for this day.']
    ])('given the API refuses with %s, when deleting, then its message shows and the list is read again', async (code, status, message) => {
      await open([soup, pasta], false, forecast(), [later]);

      const refused = problem(code, status);
      deleteTwice().flush(refused.body, refused.init);
      answerMenus([later]);
      await fixture.whenStable();

      // Above Published menus, in view of the card clicked, and only there.
      expect(fixture.nativeElement.querySelector('#published-title').parentElement.querySelector('[role="alert"]').textContent).toContain(message);
      expect(fixture.nativeElement.querySelectorAll('[role="alert"]').length).toBe(1);
      expect(fixture.nativeElement.querySelector('[role="status"]')).toBeNull();
    });

    it('given a menu edited in its card, when saved, then a status above the list says so and the list is read again', async () => {
      await open([soup, pasta], false, forecast(), [later]);

      button('Edit the menu of Wed 4 Nov')!.click();
      await fixture.whenStable();
      const portions = fixture.nativeElement.querySelector('input[aria-label="Portions of Tomato soup"]') as HTMLInputElement;
      portions.value = '12';
      portions.dispatchEvent(new Event('input'));
      await fixture.whenStable();
      (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim() === 'Save changes')!.click();
      const request = http.expectOne(r => r.url === `/api/v1/daily-menus/${MENU}` && r.method === 'PUT');
      const updated = { ...later, entries: [entry(SOUP, { portionsTotal: 12, portionsLeft: 9 })] };
      request.flush(updated);
      answerMenus([updated]);
      await fixture.whenStable();

      expect(request.request.body.entries).toEqual([{ menuItemId: SOUP, portionsTotal: 12 }]);
      expect(fixture.nativeElement.querySelector('#published-title').parentElement.querySelector('[role="status"]').textContent).toContain('The menu of Wed 4 Nov is saved.');
      expect(fixture.nativeElement.querySelector('[data-menu-date="2026-11-04"]').textContent).toContain('3 of 12');
    });

    describe('copying (CP1)', () => {
      const pastMenu = { ...menu('2026-10-28', [entry(SOUP)]), id: 'past' };
      const pastField = () => fixture.nativeElement.querySelector('input[name="past-date"]') as HTMLInputElement;
      const showMenu = () => (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim() === 'Show menu')!;
      const menusAlert = () => fixture.nativeElement.querySelector('#published-title').parentElement.querySelector('[role="alert"]') as HTMLElement | null;
      const typePast = async (date: string) => {
        pastField().value = date;
        pastField().dispatchEvent(new Event('input'));
        await fixture.whenStable();
      };
      const loadPast = async (date: string) => {
        await typePast(date);
        showMenu().click();
        await fixture.whenStable();
        return http.expectOne(r => r.url === `/api/v1/daily-menus/by-date/${date}`);
      };

      it('given the API\'s today, when opened, then a past day can go up to yesterday and Show menu waits for a date', async () => {
        await open();

        expect(pastField().max).toBe('2026-11-01');
        expect(showMenu().disabled).toBe(true);
      });

      it('given a past day, when Show menu is clicked, then that day\'s menu shows first in the list as Past', async () => {
        await open([soup, pasta], false, forecast(), [later]);

        (await loadPast('2026-10-28')).flush(pastMenu);
        await fixture.whenStable();

        expect(fixture.nativeElement.querySelector('[data-menu-date="2026-10-28"]').textContent).toContain('Past');
        expect(fixture.nativeElement.querySelector('[data-menu-date]').dataset['menuDate']).toBe('2026-10-28');
      });

      it('given a past day without a menu, when Show menu is clicked, then the API\'s refusal shows above the list', async () => {
        await open();

        const refused = problem('DailyMenu.NotFound', 404);
        (await loadPast('2026-10-29')).flush(refused.body, refused.init);
        await fixture.whenStable();

        expect(menusAlert()!.textContent).toContain('There is no menu published for this day.');
        expect(fixture.nativeElement.querySelector('[data-past]')).toBeNull();
      });

      it('given a past day loading, when shown, then Show menu is disabled until the API answers', async () => {
        await open();

        const request = await loadPast('2026-10-28');
        expect(showMenu().disabled).toBe(true);

        request.flush(pastMenu);
        await fixture.whenStable();
        expect(showMenu().disabled).toBe(false);
      });

      it('given the canteen clock not answered yet, when a past day is typed, then Show menu waits for it and nothing is turned away', async () => {
        fixture = TestBed.createComponent(MenusPageComponent);
        const clock = http.expectOne('/api/v1/canteen/settings');
        await fixture.whenStable();

        await typePast('2025-09-28');
        page().loadPast();
        await fixture.whenStable();

        expect(showMenu().disabled).toBe(true);
        http.expectNone(r => r.url.startsWith('/api/v1/daily-menus/by-date/'));
        expect(menusAlert()).toBeNull();
        clock.flush(settings({ today: '2026-11-02' }));
        answerMenus();
        http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup, pasta] });
        http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
        await fixture.whenStable();
        expect(showMenu().disabled).toBe(false);
      });

      it('given today or a later day typed, when Show menu is clicked, then nothing is sent and it points to the list', async () => {
        await open();

        await typePast('2026-11-02');
        showMenu().click();
        await fixture.whenStable();

        expect(menusAlert()!.textContent).toContain('Menus from today on are in the list below: copy them from there.');
      });

      it('given a past day shown, when Close is clicked, then it leaves the list', async () => {
        await open();
        (await loadPast('2026-10-28')).flush(pastMenu);
        await fixture.whenStable();

        (fixture.nativeElement.querySelector('button[aria-label="Close the menu of Wed 28 Oct"]') as HTMLButtonElement).click();
        await fixture.whenStable();

        expect(fixture.nativeElement.querySelector('[data-menu-date="2026-10-28"]')).toBeNull();
      });

      it('given a menu copied in its row, when the API answers, then a status above the list says so and the list and the forecast are read again', async () => {
        await open([soup, pasta], false, forecast(), [later]);

        button('Copy to another day: the menu of Wed 4 Nov')!.click();
        await fixture.whenStable();
        (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim() === 'Publish copy')!.click();
        const request = http.expectOne(r => r.url === '/api/v1/daily-menus' && r.method === 'POST');
        const copy = { ...later, id: 'copy', date: '2026-11-02' };
        request.flush(copy);
        answerMenus([copy, later]);
        http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
        await fixture.whenStable();

        expect(request.request.body.date).toBe('2026-11-02');
        expect(fixture.nativeElement.querySelector('#published-title').parentElement.querySelector('[role="status"]').textContent).toContain('The menu is copied to Mon 2 Nov.');
        expect(fixture.nativeElement.querySelector('[data-menu-date="2026-11-02"]')).not.toBeNull();
      });

      it('given the past day fails for another reason, when Show menu is clicked, then the fallback shows', async () => {
        await open();

        const failed = problem('X', 500, '');
        (await loadPast('2026-10-28')).flush(failed.body, failed.init);
        await fixture.whenStable();

        expect(menusAlert()!.textContent).toContain('That day’s menu could not be loaded. Try again.');
      });
    });

    it('given the menus fail to load, when opened, then the banner says so', async () => {
      fixture = TestBed.createComponent(MenusPageComponent);
      http.expectOne('/api/v1/canteen/settings').flush(settings());
      const failed = problem('X', 500, '');
      http.expectOne(r => r.url === '/api/v1/daily-menus').flush(failed.body, failed.init);
      http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [] });
      http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
      await fixture.whenStable();

      expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('The published menus could not be loaded.');
    });
  });
});
