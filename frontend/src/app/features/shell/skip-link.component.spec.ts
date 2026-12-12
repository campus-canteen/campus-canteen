import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SkipLinkComponent } from './skip-link.component';

@Component({
  selector: 'cc-skip-host',
  imports: [SkipLinkComponent],
  template: '<cc-skip-link /><a href="/elsewhere">A link of the bar</a><div id="content" tabindex="-1">The page</div>'
})
class SkipHostComponent {}

describe('SkipLinkComponent', () => {
  let fixture: ComponentFixture<SkipHostComponent>;
  const link = () => fixture.nativeElement.querySelector('cc-skip-link a') as HTMLAnchorElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(SkipHostComponent);
    document.body.appendChild(fixture.nativeElement);
    fixture.detectChanges();
  });

  afterEach(() => fixture.nativeElement.remove());

  it('given a shell, when shown, then the link is the first one and says where it leads', () => {
    expect(fixture.nativeElement.querySelector('a')).toBe(link());
    expect(link().textContent).toBe('Skip to content');
  });

  it('given the link, when activated, then the content has the focus and the browser does not follow its href', () => {
    const click = new MouseEvent('click', { bubbles: true, cancelable: true });

    link().dispatchEvent(click);

    expect(click.defaultPrevented).toBe(true);
    expect(document.activeElement).toBe(fixture.nativeElement.querySelector('#content'));
  });
});
