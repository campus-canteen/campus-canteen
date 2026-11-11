import { TestBed } from '@angular/core/testing';
import { DishArtComponent, dishMotif, dishSeed } from './dish-art.component';

describe('DishArtComponent', () => {
  const soupId = '0195d000-0000-7000-8000-000000000001';
  const pastaId = '0195d000-0000-7000-8000-000000000002';

  const render = (id: string, category: string) => {
    const fixture = TestBed.createComponent(DishArtComponent);
    fixture.componentRef.setInput('id', id);
    fixture.componentRef.setInput('category', category);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  it('given the same dish id, when seeding twice, then the seed is the same', () => {
    const first = dishSeed(soupId);

    const second = dishSeed(soupId);

    expect(second).toBe(first);
  });

  const motifs: [string, string][] = [['Soup', 'bowl'], ['Dessert', 'slice'], ['Drinks', 'glass'], ['Main', 'plate']];
  for (const [category, motif] of motifs) {
    it(`given the category ${category}, when choosing the motif, then it is a ${motif}`, () => {
      const chosen = dishMotif(category);

      expect(chosen).toBe(motif);
    });
  }

  it('given two different dishes of one category, when drawn, then their pictures differ', () => {
    const soup = render(soupId, 'Main');

    const pasta = render(pastaId, 'Main');

    expect(pasta.innerHTML).not.toBe(soup.innerHTML);
  });

  it('given a dish, when drawn, then the picture is hidden from screen readers', () => {
    const element = render(soupId, 'Soup');

    expect(element.querySelector('svg')!.getAttribute('aria-hidden')).toBe('true');
  });
});
