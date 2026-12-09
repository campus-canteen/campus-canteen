import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ButtonComponent, ButtonVariant } from './button.component';
import { ChipComponent } from './chip.component';
import { FieldComponent, InputDirective } from './field.component';
import { categoryLabel, foodTone } from './food';

@Component({
  imports: [ButtonComponent, ChipComponent, FieldComponent, InputDirective],
  template: `
    <button ccButton [variant]="variant()" [disabled]="disabled()">Place pre-order</button>
    <button ccChip [pressed]="pressed()" [tone]="pressed() ? 'soup' : null">Soup</button>
    <cc-field label="Dish name" [hint]="hint()" [error]="error()"><input ccInput></cc-field>
  `
})
class HostComponent {
  readonly variant = signal<ButtonVariant>('primary');
  readonly disabled = signal(false);
  readonly pressed = signal(false);
  readonly hint = signal('');
  readonly error = signal('');
}

describe('base controls', () => {
  let fixture: ComponentFixture<HostComponent>;
  const element = <T extends HTMLElement>(selector: string) => fixture.nativeElement.querySelector(selector) as T;

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
  });

  it('given a button, when shown, then it stays a native button with its label, and disabled when asked', () => {
    fixture.componentInstance.disabled.set(true);

    fixture.detectChanges();

    const button = element<HTMLButtonElement>('button[ccButton]');
    expect(button.textContent).toContain('Place pre-order');
    expect(button.disabled).toBe(true);
  });

  it('given the danger variant, when shown, then the button wears the danger colour', () => {
    fixture.componentInstance.variant.set('danger');

    fixture.detectChanges();

    expect(element('button[ccButton]').classList).toContain('text-danger');
  });

  it('given a chip, when it is chosen, then it says it is pressed and shows its food mark', () => {
    fixture.componentInstance.pressed.set(true);

    fixture.detectChanges();

    const chip = element('button[ccChip]');
    expect(chip.getAttribute('aria-pressed')).toBe('true');
    expect(chip.querySelector('.bg-soup')).not.toBeNull();
  });

  it('given a chip, when it is not chosen, then it says so and has no mark', () => {
    fixture.detectChanges();

    const chip = element('button[ccChip]');
    expect(chip.getAttribute('aria-pressed')).toBe('false');
    expect(chip.querySelector('[aria-hidden="true"]')).toBeNull();
  });

  it('given a field, when shown, then its label names the input and nothing describes it', () => {
    fixture.detectChanges();

    const input = element<HTMLInputElement>('input');
    expect(input.closest('label')!.textContent).toContain('Dish name');
    expect(input.getAttribute('aria-describedby')).toBeNull();
    expect(input.getAttribute('aria-invalid')).toBeNull();
  });

  it('given a hint, when shown, then the input is described by it', () => {
    fixture.componentInstance.hint.set('As students will see it.');

    fixture.detectChanges();

    const input = element<HTMLInputElement>('input');
    const message = fixture.nativeElement.querySelector(`#${input.getAttribute('aria-describedby')}`) as HTMLElement;
    expect(message.textContent).toContain('As students will see it.');
    expect(input.getAttribute('aria-invalid')).toBeNull();
  });

  it('given an error, when shown, then it replaces the hint, describes the input and marks it invalid', () => {
    fixture.componentInstance.hint.set('As students will see it.');
    fixture.componentInstance.error.set('Give the dish a name.');

    fixture.detectChanges();

    const input = element<HTMLInputElement>('input');
    const message = fixture.nativeElement.querySelector(`#${input.getAttribute('aria-describedby')}`) as HTMLElement;
    expect(message.textContent).toContain('Give the dish a name.');
    expect(fixture.nativeElement.textContent).not.toContain('As students will see it.');
    expect(input.getAttribute('aria-invalid')).toBe('true');
  });

  it('given a field without an error, when one arrives, then it lands in a polite region that was already in the page', () => {
    fixture.detectChanges();
    const region = element('[data-field-error]');
    const before = { live: region.getAttribute('aria-live'), text: region.textContent!.trim() };

    fixture.componentInstance.error.set('Give the dish a name.');
    fixture.detectChanges();

    expect(before).toEqual({ live: 'polite', text: '' });
    expect(element('[data-field-error]')).toBe(region);
    expect(region.textContent!.trim()).toBe('Give the dish a name.');
  });

  it('given a hint, when shown, then it is outside the live region: a hint is not news', () => {
    fixture.componentInstance.hint.set('As students will see it.');

    fixture.detectChanges();

    expect(element('[data-field-error]').textContent!.trim()).toBe('');
    expect(fixture.nativeElement.textContent).toContain('As students will see it.');
  });
});

describe('categoryLabel', () => {
  it('given one of the four known categories in any case and spacing, when labelled, then it is the app\'s word for it', () => {
    expect(categoryLabel('Soup')).toBe('Soup');
    expect(categoryLabel('  main ')).toBe('Main');
    expect(categoryLabel('SIDE')).toBe('Side');
    expect(categoryLabel('dessert')).toBe('Dessert');
  });

  it('given any other category, when labelled, then it stays as typed', () => {
    expect(categoryLabel('Main course')).toBe('Main course');
    expect(categoryLabel('Salads')).toBe('Salads');
    expect(categoryLabel('constructor')).toBe('constructor');
  });
});

describe('foodTone', () => {
  const cases: [string, string][] = [['Soup', 'soup'], ['soups', 'soup'], ['Main course', 'main'], [' Side ', 'side'], ['DESSERT', 'dessert'], ['Drinks', 'none']];
  for (const [category, tone] of cases) {
    it(`given the category "${category}", when asked, then its tone is ${tone}`, () => {
      const result = foodTone(category);

      expect(result).toBe(tone);
    });
  }
});
