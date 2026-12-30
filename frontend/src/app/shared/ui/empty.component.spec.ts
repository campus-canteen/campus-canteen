import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ButtonComponent } from './button.component';
import { EmptyComponent } from './empty.component';

@Component({
  selector: 'cc-host',
  imports: [ButtonComponent, EmptyComponent],
  template: `
    <cc-empty heading="No dishes yet." data-full>Add the first one.<a ccButton href="/dishes">Go to Dishes</a></cc-empty>
    <cc-empty heading="No students yet." data-bare />
  `
})
class HostComponent {}

describe('EmptyComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  const part = (selector: string) => (fixture.nativeElement as HTMLElement).querySelector(selector)!;

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
  });

  it('given a heading, a line and a link, when shown, then they come in that order, the link apart from the line', () => {
    const [heading, line, action] = Array.from(part('[data-full] > div').children);

    expect(heading.textContent).toBe('No dishes yet.');
    expect(line.textContent).toBe('Add the first one.');
    expect(action.querySelector('a')!.textContent).toBe('Go to Dishes');
  });

  it('given a heading alone, when shown, then the other two places are empty, so they take no room', () => {
    const [heading, ...rest] = Array.from(part('[data-bare] > div').children);

    expect(heading.textContent).toBe('No students yet.');
    expect(rest.every(place => place.matches(':empty'))).toBe(true);
  });
});
