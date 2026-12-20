import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FavouriteDishesComponent } from './favourite-dishes.component';
import { FavouriteDish } from '../../core/models/api.models';
import { cellWords } from '../../../testing/dom';

describe('FavouriteDishesComponent', () => {
  let fixture: ComponentFixture<FavouriteDishesComponent>;
  let http: HttpTestingController;
  const soup: FavouriteDish = { menuItemId: 'dish-soup', name: 'Tomato soup', category: 'Soup', price: 12.5, isActive: true, starredAtUtc: '2026-11-02T08:00:00Z' };
  const cake: FavouriteDish = { menuItemId: 'dish-cake', name: 'Cake', category: 'Dessert', price: 7, isActive: false, starredAtUtc: '2026-11-01T08:00:00Z' };
  const rows = () => Array.from(fixture.nativeElement.querySelectorAll('tbody tr') as NodeListOf<HTMLTableRowElement>);
  const removeOf = (id: string) => fixture.nativeElement.querySelector(`[data-favourite="${id}"] [data-unstar]`) as HTMLButtonElement;

  function answer(items: FavouriteDish[]): void {
    http.expectOne('/api/v1/me/favourites').flush({ items });
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FavouriteDishesComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the read on its way, when shown, then it says the dishes are loading', () => {
    expect(fixture.nativeElement.textContent).toContain('Loading your favourite dishes.');

    answer([]);
  });

  it('given starred dishes, when read, then each is a row with its category, price and Remove, in the API’s order', () => {
    answer([soup, cake]);

    expect(rows().map(row => cellWords(row, 'td')[0])).toEqual(['Tomato soup Soup', 'Cake Dessert Not offered now']);
    expect(rows()[0].textContent).toContain('12.50');
    expect(removeOf(soup.menuItemId).getAttribute('aria-label')).toBe('Remove Tomato soup from favourites');
  });

  it('given a dish offered now, when read, then it is not marked as not offered', () => {
    answer([soup]);

    expect(fixture.nativeElement.querySelector('[data-not-offered]')).toBeNull();
  });

  it('given nothing starred, when read, then it says so and points to the menu', () => {
    answer([]);

    expect(fixture.nativeElement.querySelector('[data-favourites-empty]').textContent).toContain('No favourite dishes yet.');
    expect(fixture.nativeElement.querySelector('table')).toBeNull();
  });

  it('given the read fails, when it answers, then it says so as an alert', () => {
    http.expectOne('/api/v1/me/favourites').flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    const alert = fixture.nativeElement.querySelector('[role="alert"]');
    expect(alert.textContent).toContain('Your favourite dishes could not be loaded.');
  });

  it('given a row, when Remove is pressed, then it DELETEs the star, the row goes and the focus moves to the next row’s Remove', async () => {
    answer([soup, cake]);

    removeOf(soup.menuItemId).focus();
    removeOf(soup.menuItemId).click();
    fixture.detectChanges();
    expect(removeOf(soup.menuItemId).disabled).toBe(false);
    expect(removeOf(soup.menuItemId).getAttribute('aria-disabled')).toBe('true');
    expect(document.activeElement).toBe(removeOf(soup.menuItemId));
    const request = http.expectOne('/api/v1/me/favourites/' + soup.menuItemId);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(rows().length).toBe(1);
    expect(document.activeElement).toBe(removeOf(cake.menuItemId));
  });

  it('given the last row, when it is removed, then the empty note takes the focus', async () => {
    answer([soup]);

    removeOf(soup.menuItemId).click();
    http.expectOne('/api/v1/me/favourites/' + soup.menuItemId).flush(null);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(document.activeElement).toBe(fixture.nativeElement.querySelector('[data-favourites-empty]'));
  });

  it('given the last of two rows, when it is removed, then the focus moves to the row before', async () => {
    answer([soup, cake]);

    removeOf(cake.menuItemId).click();
    http.expectOne('/api/v1/me/favourites/' + cake.menuItemId).flush(null);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(document.activeElement).toBe(removeOf(soup.menuItemId));
  });

  it('given a refusal, when Remove answers, then the row stays and the message is an alert', () => {
    answer([soup]);

    removeOf(soup.menuItemId).click();
    http.expectOne('/api/v1/me/favourites/' + soup.menuItemId).flush(null, { status: 500, statusText: 'Server Error' });
    fixture.detectChanges();

    expect(rows().length).toBe(1);
    expect(fixture.nativeElement.querySelector('[data-favourites-error]').textContent).toContain('could not be removed from your favourites');
    expect(removeOf(soup.menuItemId).hasAttribute('aria-disabled')).toBe(false);
  });

  it('given a removal on its way, when Remove is pressed on another row, then nothing more is sent', () => {
    answer([soup, cake]);

    removeOf(soup.menuItemId).click();
    removeOf(cake.menuItemId).click();

    http.expectOne('/api/v1/me/favourites/' + soup.menuItemId).flush(null);
  });

  it('given the component is destroyed, when the read is on its way, then the read is cancelled', () => {
    const request = http.expectOne('/api/v1/me/favourites');

    fixture.destroy();

    expect(request.cancelled).toBe(true);
  });
});
