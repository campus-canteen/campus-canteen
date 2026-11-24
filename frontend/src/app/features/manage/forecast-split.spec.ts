import { DishWeight } from '../../core/models/api.models';
import { splitForecast } from './forecast-split';

// A date's forecast total shared out over the dishes being chosen, the way the API splits a published menu (D45).
describe('splitForecast', () => {
  const soup = { id: 'soup', name: 'Tomato soup' };
  const pie = { id: 'pie', name: 'Apple pie' };
  const risotto = { id: 'risotto', name: 'Vegetable risotto' };
  const weight = (menuItemId: string, value: number, daysServed = 20): DishWeight => ({ menuItemId, name: menuItemId, weight: value, daysServed });

  it('given weighted dishes, when split, then each gets its share, by name', () => {
    const shares = splitForecast(200, [soup, pie], [weight('soup', 1.5), weight('pie', 0.5)]);

    expect(shares.map(share => [share.name, share.portions])).toEqual([['Apple pie', 50], ['Tomato soup', 150]]);
  });

  it('given parts that are not whole, when split, then the largest remainders get the rest and the parts add up', () => {
    const shares = splitForecast(433, [soup, pie, risotto], [weight('soup', 1.2), weight('pie', 0.61), weight('risotto', 1.01)]);

    expect(shares.map(share => share.portions)).toEqual([94, 184, 155]);
  });

  it('given equal remainders, when split, then the first dish by name gets the portion left', () => {
    const shares = splitForecast(10, [soup, pie, risotto], [weight('soup', 1), weight('pie', 1), weight('risotto', 1)]);

    expect(shares.map(share => share.portions)).toEqual([4, 3, 3]);
  });

  it('given every weight zero, when split, then the parts are equal', () => {
    const shares = splitForecast(9, [soup, pie, risotto], [weight('soup', 0), weight('pie', 0), weight('risotto', 0)]);

    expect(shares.map(share => share.portions)).toEqual([3, 3, 3]);
  });

  it('given a dish the API sent no weight for, when split, then it is an average dish marked new', () => {
    const shares = splitForecast(300, [soup, pie], [weight('soup', 2)]);

    expect(shares).toEqual([
      { menuItemId: 'pie', name: 'Apple pie', portions: 100, isNew: true },
      { menuItemId: 'soup', name: 'Tomato soup', portions: 200, isNew: false }
    ]);
  });

  it('given a dish never served, when split, then it is marked new', () => {
    const shares = splitForecast(100, [pie], [weight('pie', 1, 0)]);

    expect(shares[0].isNew).toBe(true);
  });

  it('given no dishes, when split, then there are no shares', () => {
    const shares = splitForecast(100, [], []);

    expect(shares).toEqual([]);
  });
});
