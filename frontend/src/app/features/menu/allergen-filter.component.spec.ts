import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AllergenFilterComponent } from './allergen-filter.component';
import { ALLERGENS, Allergen } from '../../core/models/api.models';

describe('AllergenFilterComponent', () => {
  let fixture: ComponentFixture<AllergenFilterComponent>;
  const labels = () => Array.from(fixture.nativeElement.querySelectorAll('label[data-allergen]')) as HTMLLabelElement[];
  const checkboxOf = (allergen: Allergen) =>
    fixture.nativeElement.querySelector(`label[data-allergen="${allergen}"] input[type="checkbox"]`) as HTMLInputElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(AllergenFilterComponent);
  });

  it('given nothing avoided, when shown, then it renders a fieldset with its legend, the D49 hint and all 14 unchecked checkboxes', () => {
    fixture.detectChanges();

    const legend = fixture.nativeElement.querySelector('fieldset legend') as HTMLElement;
    expect(legend.textContent!.trim()).toBe('Hide dishes that list these allergens');
    expect(fixture.nativeElement.textContent).toContain('Dishes with no allergens listed stay shown.');
    expect(labels().map(label => label.textContent!.trim())).toEqual([...ALLERGENS]);
    expect(labels().every(label => !(label.querySelector('input[type="checkbox"]') as HTMLInputElement).checked)).toBe(true);
  });

  it('given avoided allergens, when shown, then only those checkboxes are checked', () => {
    fixture.componentRef.setInput('avoided', ['Gluten', 'Milk']);

    fixture.detectChanges();

    const checked = labels()
      .filter(label => (label.querySelector('input[type="checkbox"]') as HTMLInputElement).checked)
      .map(label => label.textContent!.trim());
    expect(checked).toEqual(['Gluten', 'Milk']);
  });

  it('given a checkbox, when toggled, then toggleAllergen emits that allergen', () => {
    const toggled: Allergen[] = [];
    fixture.componentInstance.toggleAllergen.subscribe(allergen => toggled.push(allergen));
    fixture.detectChanges();

    checkboxOf('Milk').click();

    expect(toggled).toEqual(['Milk']);
  });
});
