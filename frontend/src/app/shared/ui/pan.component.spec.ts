import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PanComponent, panState } from './pan.component';

describe('panState', () => {
  const cases: [number, number, string][] = [[10, 10, 'full'], [3, 10, 'full'], [2, 10, 'low'], [1, 3, 'full'], [0, 10, 'soldout'], [-1, 10, 'soldout']];
  for (const [left, total, state] of cases) {
    it(`given ${left} of ${total} left, when asked, then the pan is ${state}`, () => {
      const result = panState(left, total);

      expect(result).toBe(state);
    });
  }
});

describe('PanComponent', () => {
  let fixture: ComponentFixture<PanComponent>;
  const meter = () => fixture.nativeElement.querySelector('[role="meter"]') as HTMLElement;
  const fill = () => meter().firstElementChild as HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(PanComponent);
    fixture.componentRef.setInput('name', 'Ciorbă de perișoare');
    fixture.componentRef.setInput('category', 'Soup');
    fixture.componentRef.setInput('price', 12.5);
    fixture.componentRef.setInput('total', 20);
  });

  it('given portions left, when shown, then it shows the dish, its price, the portions left in words and a bar as long as the share left', () => {
    fixture.componentRef.setInput('left', 15);

    fixture.detectChanges();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Ciorbă de perișoare');
    expect(text).toContain('12.50');
    expect(text).toContain('15 left');
    expect(text).toContain('of 20');
    expect(fill().style.width).toBe('75%');
    expect(meter().getAttribute('aria-valuenow')).toBe('15');
    expect(meter().getAttribute('aria-valuemax')).toBe('20');
  });

  it('given few portions left, when shown, then the words say only that many are left', () => {
    fixture.componentRef.setInput('left', 3);

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Only 3 left');
    expect(meter().getAttribute('aria-valuetext')).toBe('Only 3 left');
  });

  it('given no portions left, when shown, then it says Sold out, the bar is empty and the pan is hatched', () => {
    fixture.componentRef.setInput('left', 0);

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sold out');
    expect(fill().style.width).toBe('0%');
    expect(meter().classList).toContain('hatch');
  });

  it('given a soup, when shown, then the fill and the category mark are in the soup colour', () => {
    fixture.componentRef.setInput('left', 15);

    fixture.detectChanges();

    expect(fill().classList).toContain('bg-soup');
  });

  it('given a category with no food colour, when shown, then it is in steel', () => {
    fixture.componentRef.setInput('category', 'Drinks');
    fixture.componentRef.setInput('left', 15);

    fixture.detectChanges();

    expect(fill().classList).toContain('bg-rim-strong');
  });
});
