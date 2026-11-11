import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PublisherPageComponent } from './publisher-page.component';
import { forecast, problem, product, report, settings } from '../../../testing/api-fakes';

describe('PublisherPageComponent', () => {
  let fixture: ComponentFixture<PublisherPageComponent>;
  let http: HttpTestingController;
  const soup = product({ name: 'Tomato soup' });
  const text = () => fixture.nativeElement.textContent as string;
  const buttonWith = (label: string) =>
    (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.includes(label))!;
  const page = () => fixture.componentInstance;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PublisherPageComponent);
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup] });
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the API\'s today, when loaded, then the menu date starts there and the active dishes are listed', () => {
    expect(page().menuDate()).toBe('2026-11-02');
    expect(text()).toContain('Tomato soup');
  });

  it('given a forecast, when loaded, then the next working days show with their portions', () => {
    expect(text()).toContain('Forecast for the next working days');
    expect(text()).toContain('412');
    expect(text()).toContain('Baseline: the same weekday last week');
  });

  it('given a menu date that is forecast, when chosen, then its forecast day is marked as the menu date', () => {
    page().menuDate.set('2026-11-04');

    fixture.detectChanges();

    const marked = fixture.nativeElement.querySelectorAll('cc-demand-forecast li[aria-current="date"]') as NodeListOf<HTMLElement>;
    expect(marked.length).toBe(1);
    expect(marked[0].textContent).toContain('398');
  });

  it('given a forecast for the menu date and two selected dishes, when shown, then the hint gives the day\'s total and per dish', () => {
    page().menuDate.set('2026-11-04');
    page().toggle(soup.id);
    page().toggle('0195d000-0000-7000-8000-00000000beef');

    fixture.detectChanges();

    expect(text()).toContain('About 398 portions in total on Wed 4 Nov: roughly 199 per dish across the 2 selected.');
  });

  it('given the API\'s default pickup settings, when loaded, then it shows 12 windows from 12:00 to 15:00 and a capacity of 20', () => {
    expect(text()).toContain('Students pick one of 12 pickup windows from 12:00 to 15:00.');
    expect(page().capacity()).toBe(20);
  });

  it('given a name, category and price, when creating a dish, then it posts them and selects the new dish', () => {
    page().newName.set('  Pasta ');
    page().newCategory.set('Main');
    page().newPrice.set(20);
    const pasta = product({ name: 'Pasta', category: 'Main', price: 20 });

    buttonWith('Create dish').click();
    const request = http.expectOne('/api/v1/menu-items');
    request.flush(pasta);
    fixture.detectChanges();

    expect(request.request.body).toEqual({ name: 'Pasta', category: 'Main', price: 20 });
    expect(page().selected().has(pasta.id)).toBe(true);
    expect(text()).toContain('Pasta created and selected for the next menu.');
  });

  it('given a duplicate name, when creating, then the API\'s refusal replaces the last success', () => {
    page().message.set('Daily menu published.');
    page().newName.set('Tomato soup');
    page().newCategory.set('Soup');
    page().newPrice.set(10);
    const refusal = problem('MenuItem.DuplicateName', 409);

    buttonWith('Create dish').click();
    http.expectOne('/api/v1/menu-items').flush(refusal.body, refusal.init);
    fixture.detectChanges();

    expect(text()).toContain('A dish with this name already exists.');
    expect(text()).not.toContain('Daily menu published.');
  });

  it('given no price, when creating a dish, then nothing is sent and it asks for the fields', () => {
    page().newName.set('Pasta');
    page().newCategory.set('Main');

    buttonWith('Create dish').click();
    fixture.detectChanges();

    expect(text()).toContain('Enter a name, category and a price greater than zero.');
  });

  it('given a selected dish, when publishing, then it sends the date, the portions and 12 windows from 12:00 to 15:00', () => {
    page().toggle(soup.id);
    page().menuDate.set('2026-11-03');
    page().portions.set(30);
    page().capacity.set(5);
    fixture.detectChanges();

    buttonWith('Publish daily menu').click();
    const request = http.expectOne('/api/v1/daily-menus');
    request.flush({});

    const body = request.request.body;
    expect(body.date).toBe('2026-11-03');
    expect(body.entries).toEqual([{ menuItemId: soup.id, portionsTotal: 30 }]);
    expect(body.slots.length).toBe(12);
    expect(body.slots[0]).toEqual({ start: '12:00:00', end: '12:15:00', capacity: 5 });
    expect(body.slots[11]).toEqual({ start: '14:45:00', end: '15:00:00', capacity: 5 });
  });

  it('given a menu already published that day, when publishing, then the API\'s message shows', () => {
    page().toggle(soup.id);
    fixture.detectChanges();
    const refusal = problem('DailyMenu.AlreadyPublished', 409);

    buttonWith('Publish daily menu').click();
    http.expectOne('/api/v1/daily-menus').flush(refusal.body, refusal.init);
    fixture.detectChanges();

    expect(text()).toContain('A menu is already published for this date.');
  });

  it('given a report for the date, when generating it, then totals and every count column show', () => {
    buttonWith('Generate report').click();
    const request = http.expectOne(r => r.url === '/api/v1/reports/daily');
    request.flush(report());
    fixture.detectChanges();

    expect(request.request.params.get('date')).toBe('2026-11-02');
    expect(text()).toContain('To collect');
    expect(text()).toContain('Picked up');
    expect(text()).toContain('No-show');
    expect(text()).toContain('17');
  });

  it('given another menu date, when generating the report, then it asks for the report\'s own date, today', () => {
    page().menuDate.set('2026-11-20');
    fixture.detectChanges();

    buttonWith('Generate report').click();
    const request = http.expectOne(r => r.url === '/api/v1/reports/daily');
    request.flush(report());

    expect(request.request.params.get('date')).toBe('2026-11-02');
  });

  it('given no menu that day, when generating the report, then the API\'s message shows', () => {
    const refusal = problem('DailyMenu.NotFound', 404);

    buttonWith('Generate report').click();
    http.expectOne(r => r.url === '/api/v1/reports/daily').flush(refusal.body, refusal.init);
    fixture.detectChanges();

    expect(text()).toContain('There is no menu published for this day.');
  });
});

describe('PublisherPageComponent with the API\'s pickup settings', () => {
  let fixture: ComponentFixture<PublisherPageComponent>;
  let http: HttpTestingController;
  const soup = product({ name: 'Tomato soup' });
  const text = () => fixture.nativeElement.textContent as string;
  const publishButton = () =>
    (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.includes('Publish daily menu'))!;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PublisherPageComponent);
  });

  afterEach(() => http.verify());

  it('given half-hour windows from 11:30 to 14:00 for 35 orders, when publishing, then it sends those 5 windows with 35 each', () => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({
      pickupStartLocal: '11:30:00', pickupEndLocal: '14:00:00', pickupWindowMinutes: 30, maxOrdersPerWindow: 35
    }));
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup] });
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    fixture.componentInstance.toggle(soup.id);
    fixture.detectChanges();

    publishButton().click();
    const request = http.expectOne('/api/v1/daily-menus');
    request.flush({});

    expect(text()).toContain('Students pick one of 5 pickup windows from 11:30 to 14:00.');
    expect(request.request.body.slots.length).toBe(5);
    expect(request.request.body.slots[0]).toEqual({ start: '11:30:00', end: '12:00:00', capacity: 35 });
    expect(request.request.body.slots[4]).toEqual({ start: '13:30:00', end: '14:00:00', capacity: 35 });
  });

  it('given the settings could not be loaded, when a dish is selected, then Publish stays disabled and the message shows', () => {
    const refusal = problem('Server.Unexpected', 500, '');
    http.expectOne('/api/v1/canteen/settings').flush(refusal.body, refusal.init);
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup] });
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    fixture.componentInstance.toggle(soup.id);

    fixture.detectChanges();

    expect(publishButton().disabled).toBe(true);
    expect(text()).toContain('The canteen settings could not be loaded.');
  });

  it('given too little order history, when the forecast is refused, then its message shows and the rest of the page works', () => {
    const refusal = problem('Forecast.NotEnoughHistory', 422);
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(r => r.url === '/api/v1/menu-items').flush({ items: [soup] });
    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast');

    request.flush(refusal.body, refusal.init);
    fixture.detectChanges();

    expect(request.request.params.get('days')).toBe('5');
    expect(text()).toContain('Not enough order history for a forecast yet');
    expect(text()).toContain('Tomato soup');
  });
});
