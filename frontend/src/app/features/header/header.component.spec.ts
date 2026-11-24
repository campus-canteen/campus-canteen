import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HeaderComponent } from './header.component';

describe('HeaderComponent', () => {
  let fixture: ComponentFixture<HeaderComponent>;
  const buttonWith = (text: string) =>
    (Array.from(fixture.nativeElement.querySelectorAll('button')) as HTMLButtonElement[]).find(b => b.textContent!.trim().startsWith(text));

  beforeEach(() => {
    fixture = TestBed.createComponent(HeaderComponent);
  });

  it('given the student workspace, when shown, then it offers My orders', () => {
    fixture.componentRef.setInput('role', 'Student');

    fixture.detectChanges();

    expect(buttonWith('My orders')).toBeDefined();
  });

  it('given the publisher workspace, when shown, then it has no My orders', () => {
    fixture.componentRef.setInput('role', 'Publisher');

    fixture.detectChanges();

    expect(buttonWith('My orders')).toBeUndefined();
  });

  it('given the profile menu open, when choosing Publisher, then it emits the role and closes the menu', () => {
    let role = '';
    fixture.componentInstance.roleChange.subscribe(r => role = r);
    fixture.componentInstance.profileOpen.set(true);
    fixture.detectChanges();

    buttonWith('Publisher')!.click();
    fixture.detectChanges();

    expect(role).toBe('Publisher');
    expect(fixture.componentInstance.profileOpen()).toBe(false);
  });

  it('given the profile menu open, when choosing Dark, then the theme is dark and the button says it is pressed', () => {
    localStorage.clear();
    fixture.componentInstance.profileOpen.set(true);
    fixture.detectChanges();

    buttonWith('Dark')!.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.theme.choice()).toBe('dark');
    expect(buttonWith('Dark')!.getAttribute('aria-pressed')).toBe('true');
    fixture.componentInstance.theme.choice.set('system');
    TestBed.tick();
  });

  it('given showSearch false, when shown, then there is no search box', () => {
    fixture.componentRef.setInput('showSearch', false);

    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('input')).toBeNull();
  });
});
