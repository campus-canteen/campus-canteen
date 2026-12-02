import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AllergenPickerComponent } from './allergen-picker.component';
import { ALLERGENS } from '../../core/models/api.models';

// The 14 allergens as toggle chips (D49, R22): the chosen ones in the list's order, whatever the order of the presses.
describe('AllergenPickerComponent', () => {
  let fixture: ComponentFixture<AllergenPickerComponent>;
  const chips = () => Array.from(fixture.nativeElement.querySelectorAll('button[data-allergen]')) as HTMLButtonElement[];
  const chip = (name: string) => fixture.nativeElement.querySelector(`button[data-allergen="${name}"]`) as HTMLButtonElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(AllergenPickerComponent);
  });

  it('given nothing chosen, when shown, then it is a group named Allergens with the 14 in the list\'s order, none pressed, and says what none means', () => {
    fixture.detectChanges();

    const legend = fixture.nativeElement.querySelector('fieldset legend') as HTMLElement;
    expect(legend.textContent!.trim()).toBe('Allergens');
    expect(chips().map(button => button.textContent!.trim())).toEqual([...ALLERGENS]);
    expect(chips().every(button => button.type === 'button' && button.getAttribute('aria-pressed') === 'false')).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('With none pressed, students read “No allergens listed”.');
  });

  it('given chosen allergens, when shown, then exactly those are pressed', () => {
    fixture.componentRef.setInput('allergens', ['Eggs', 'Sesame']);

    fixture.detectChanges();

    expect(chips().filter(button => button.getAttribute('aria-pressed') === 'true').map(button => button.textContent!.trim())).toEqual(['Eggs', 'Sesame']);
  });

  it('given presses out of order, when pressed, then the chosen ones keep the list\'s order', () => {
    fixture.detectChanges();

    chip('Molluscs').click();
    chip('Gluten').click();
    chip('Milk').click();

    expect(fixture.componentInstance.allergens()).toEqual(['Gluten', 'Milk', 'Molluscs']);
  });

  it('given a pressed allergen, when pressed again, then it is released', () => {
    fixture.componentRef.setInput('allergens', ['Fish', 'Lupin']);
    fixture.detectChanges();

    chip('Fish').click();
    fixture.detectChanges();

    expect(fixture.componentInstance.allergens()).toEqual(['Lupin']);
    expect(chip('Fish').getAttribute('aria-pressed')).toBe('false');
  });
});
