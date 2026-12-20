import { dishesOf, portionsByCategory, servingLine, starredFirst } from './serving-line';
import { dish, entry, menu, product } from '../../../testing/api-fakes';

describe('serving-line', () => {
  it('given a menu and the dishes, when joining them, then each entry gets its dish with the portions; an unknown dish is left out', () => {
    const soup = product({ id: 'soup', name: 'Tomato soup' });
    const day = menu('2026-11-03', [entry('soup', { portionsLeft: 3, portionsTotal: 8, maxPerOrder: 1 }), entry('gone')]);

    const dishes = dishesOf(day, [soup]);

    expect(dishes).toEqual([{ ...soup, portionsLeft: 3, portionsTotal: 8, maxPerOrder: 1 }]);
  });

  it('given dishes of mixed categories, when making the line, then the food categories come in order and any other after them by name', () => {
    const dishes = [
      dish({ id: '1', name: 'Lemonade', category: 'Drinks' }), dish({ id: '2', name: 'Cake', category: 'Dessert' }),
      dish({ id: '3', name: 'Bread', category: 'Bakery' }), dish({ id: '4', name: 'Rice', category: 'Side' }),
      dish({ id: '5', name: 'Stew', category: 'Main' }), dish({ id: '6', name: 'Ciorba', category: 'Soup' })
    ];

    const line = servingLine(dishes);

    expect(line.map(group => group.category)).toEqual(['Soup', 'Main', 'Side', 'Dessert', 'Bakery', 'Drinks']);
  });

  it('given several dishes in a category, when making the line, then they are sorted by name', () => {
    const line = servingLine([dish({ id: '1', name: 'Stew', category: 'Main' }), dish({ id: '2', name: 'Beans', category: 'Main' })]);

    expect(line).toHaveLength(1);
    expect(line[0].dishes.map(d => d.name)).toEqual(['Beans', 'Stew']);
  });

  it('given no dishes, when making the line, then it is empty', () => {
    expect(servingLine([])).toEqual([]);
  });
});

describe('portionsByCategory', () => {
  it('given the serving line, when summed, then each category has its portions left and cooked in line order, a sold-out dish counting 0', () => {
    const line = servingLine([
      dish({ name: 'Pasta', category: 'Main', portionsLeft: 4, portionsTotal: 10 }),
      dish({ name: 'Tomato soup', category: 'Soup', portionsLeft: 0, portionsTotal: 8 }),
      dish({ name: 'Stew', category: 'Main', portionsLeft: -1, portionsTotal: 5 })
    ]);

    const parts = portionsByCategory(line);

    expect(parts).toEqual([{ category: 'Soup', left: 0, total: 8 }, { category: 'Main', left: 4, total: 15 }]);
  });
});

describe('starredFirst', () => {
  const soup = dish({ name: 'Bean soup', category: 'Soup' });
  const tomato = dish({ name: 'Tomato soup', category: 'Soup' });
  const chicken = dish({ name: 'Chicken', category: 'Main' });
  const pasta = dish({ name: 'Pasta', category: 'Main' });

  it('given starred dishes, when ordered, then each group shows its starred ones first and keeps the rest in its order', () => {
    const groups = servingLine([soup, tomato, chicken, pasta]);

    const ordered = starredFirst(groups, new Set([tomato.id, pasta.id]));

    expect(ordered.map(group => [group.category, group.dishes.map(d => d.name)])).toEqual([
      ['Soup', ['Tomato soup', 'Bean soup']],
      ['Main', ['Pasta', 'Chicken']]
    ]);
  });

  it('given no stars, when ordered, then the serving line is as it was', () => {
    const groups = servingLine([soup, tomato, chicken, pasta]);

    expect(starredFirst(groups, new Set())).toEqual(groups);
  });
});
