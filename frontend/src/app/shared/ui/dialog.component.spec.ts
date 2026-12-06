import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DialogComponent } from './dialog.component';

@Component({
  selector: 'cc-host',
  imports: [DialogComponent],
  template: `<cc-dialog heading="Change password" [open]="open()" (closed)="closes = closes + 1; open.set(false)"><p data-content>Inside</p></cc-dialog>`
})
class HostComponent {
  readonly open = signal(false);
  closes = 0;
}

describe('DialogComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  const dialog = () => fixture.nativeElement.querySelector('dialog') as HTMLDialogElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
  });

  it('given it closed, when shown, then the dialog is not open and its content is not rendered', () => {
    expect(dialog().hasAttribute('open')).toBe(false);
    expect(fixture.nativeElement.querySelector('[data-content]')).toBeNull();
  });

  it('given open set, when shown, then the dialog opens, named by its heading, with its content', () => {
    fixture.componentInstance.open.set(true);

    fixture.detectChanges();

    expect(dialog().hasAttribute('open')).toBe(true);
    const heading = fixture.nativeElement.querySelector(`#${dialog().getAttribute('aria-labelledby')}`) as HTMLElement;
    expect(heading.textContent!.trim()).toBe('Change password');
    expect(fixture.nativeElement.querySelector('[data-content]').textContent).toBe('Inside');
  });

  it('given it open, when Close is pressed, then the parent hears it once and the dialog closes', () => {
    fixture.componentInstance.open.set(true);
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('[data-dialog-close]') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(fixture.componentInstance.closes).toBe(1);
    expect(dialog().hasAttribute('open')).toBe(false);
  });

  it('given it open, when the browser closes it (Escape), then the parent hears it', () => {
    fixture.componentInstance.open.set(true);
    fixture.detectChanges();

    dialog().dispatchEvent(new Event('close'));
    fixture.detectChanges();

    expect(fixture.componentInstance.closes).toBe(1);
  });

  it('given it already closed by the parent, when the browser reports the close, then the parent hears nothing more', () => {
    fixture.componentInstance.open.set(true);
    fixture.detectChanges();
    fixture.componentInstance.open.set(false);
    fixture.detectChanges();

    dialog().dispatchEvent(new Event('close'));

    expect(fixture.componentInstance.closes).toBe(0);
  });

  it('given a browser with showModal, when opened and closed, then it uses showModal and close', () => {
    const element = dialog();
    const calls: string[] = [];
    Object.assign(element, {
      showModal: () => { calls.push('showModal'); element.setAttribute('open', ''); },
      close: () => { calls.push('close'); element.removeAttribute('open'); }
    });

    fixture.componentInstance.open.set(true);
    fixture.detectChanges();
    fixture.componentInstance.open.set(false);
    fixture.detectChanges();

    expect(calls).toEqual(['showModal', 'close']);
  });
});
