import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormsModule } from '@angular/forms';
import { FieldComponent, InputDirective } from './field.component';
import { RevealButtonComponent, SecretInputDirective } from './reveal.component';

@Component({
  imports: [FormsModule, FieldComponent, InputDirective, RevealButtonComponent, SecretInputDirective],
  template: `
    <form (ngSubmit)="submitted.set(true)">
      <cc-field label="Password">
        <input ccInput ccSecret #secret="ccSecret" type="password" name="password" autocomplete="current-password" [(ngModel)]="password">
        <button ccReveal [secret]="secret"></button>
      </cc-field>
      <cc-field label="Authenticator code">
        <input ccInput ccSecret #code="ccSecret" type="password" name="code" inputmode="numeric" [(ngModel)]="code">
        <button ccReveal [secret]="code" noun="code"></button>
      </cc-field>
      <button type="submit">Sign in</button>
    </form>
  `
})
class HostComponent {
  readonly password = signal('');
  readonly code = signal('');
  readonly submitted = signal(false);
}

describe('SecretInputDirective and RevealButtonComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  const inputs = () => fixture.nativeElement.querySelectorAll('input') as NodeListOf<HTMLInputElement>;
  const reveals = () => fixture.nativeElement.querySelectorAll('button[ccReveal]') as NodeListOf<HTMLButtonElement>;

  beforeEach(async () => {
    fixture = TestBed.createComponent(HostComponent);
    document.body.appendChild(fixture.nativeElement);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  afterEach(() => fixture.nativeElement.remove());

  it('given a secret field, when shown, then it is hidden and its button offers to show it', () => {
    const [password] = inputs();
    const [button] = reveals();

    expect(password.type).toBe('password');
    expect(password.getAttribute('autocomplete')).toBe('current-password');
    expect(button.type).toBe('button');
    expect(button.getAttribute('aria-label')).toBe('Show password');
    expect(button.getAttribute('aria-pressed')).toBe('false');
    expect(button.getAttribute('aria-controls')).toBe(password.id);
    expect(password.classList).toContain('pr-12');
  });

  it('given the button, when pressed, then the text shows, the button says so, and pressing again hides it', () => {
    const [password] = inputs();
    const [button] = reveals();

    button.click();
    fixture.detectChanges();

    expect(password.type).toBe('text');
    expect(password.getAttribute('name')).toBe('password');
    expect(button.getAttribute('aria-label')).toBe('Hide password');
    expect(button.getAttribute('aria-pressed')).toBe('true');

    button.click();
    fixture.detectChanges();

    expect(password.type).toBe('password');
    expect(button.getAttribute('aria-label')).toBe('Show password');
  });

  it('given the code field, when its button is pressed, then it speaks of the code and the password stays hidden', () => {
    const [password, code] = inputs();
    const [, button] = reveals();
    expect(button.getAttribute('aria-label')).toBe('Show code');

    button.click();
    fixture.detectChanges();

    expect(code.type).toBe('text');
    expect(password.type).toBe('password');
    expect(button.getAttribute('aria-label')).toBe('Hide code');
  });

  it('given typing in the input, when the button is pressed with the pointer, then the focus and the caret stay in the input', () => {
    const [password] = inputs();
    const [button] = reveals();
    password.value = 'correct horse';
    password.focus();
    password.setSelectionRange(3, 3);

    const press = new MouseEvent('mousedown', { bubbles: true, cancelable: true });
    button.dispatchEvent(press);
    button.click();
    fixture.detectChanges();

    expect(press.defaultPrevented).toBe(true);
    expect(document.activeElement).toBe(password);
    expect([password.selectionStart, password.selectionEnd]).toEqual([3, 3]);
  });

  it('given the text shown, when the form is submitted, then it is hidden again', () => {
    const [password] = inputs();
    reveals()[0].click();
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.submitted()).toBe(true);
    expect(password.type).toBe('password');
    expect(reveals()[0].getAttribute('aria-pressed')).toBe('false');
  });

  it('given the field, when shown, then the button sits outside the label, so the input is named by the label alone', () => {
    const [password] = inputs();
    const [button] = reveals();

    expect(password.closest('label')!.textContent!.trim()).toBe('Password');
    expect(button.closest('label')).toBeNull();
  });
});
