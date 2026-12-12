import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { FocusRoomDirective, focusContent, focusWhenRendered, followNavigation } from './focus';

@Component({ selector: 'cc-first-stub', template: '<main id="content" tabindex="-1"><h1>First</h1><a href="/second">Second</a></main>' })
class FirstStubComponent {}

@Component({ selector: 'cc-second-stub', template: '<main id="content" tabindex="-1"><h1>Second</h1></main>' })
class SecondStubComponent {}

@Component({ selector: 'cc-bare-stub', template: '<main id="content" tabindex="-1"><p>No heading here</p></main>' })
class BareStubComponent {}

@Component({
  selector: 'cc-swap-stub',
  template: '<button data-first>First</button><button data-second>Second</button><h2 data-title>Title</h2>'
})
class SwapStubComponent {
  readonly focus = focusWhenRendered();
}

describe('followNavigation', () => {
  let harness: RouterTestingHarness;
  const heading = () => document.querySelector('#content h1') as HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'first', component: FirstStubComponent }, { path: 'second', component: SecondStubComponent }, { path: 'bare', component: BareStubComponent }])]
    });
    TestBed.runInInjectionContext(() => followNavigation());
    harness = await RouterTestingHarness.create();
  });

  it('given the first page of a visit, when it opens, then the focus is left where the browser put it', async () => {
    await harness.navigateByUrl('/first');

    expect(document.activeElement).toBe(document.body);
    expect(heading().hasAttribute('tabindex')).toBe(false);
  });

  it('given a page, when another page opens, then its heading takes the focus without becoming a tab stop', async () => {
    await harness.navigateByUrl('/first');
    (document.querySelector('a') as HTMLElement).focus();

    await harness.navigateByUrl('/second');

    expect(heading().textContent).toBe('Second');
    expect(document.activeElement).toBe(heading());
    expect(heading().getAttribute('tabindex')).toBe('-1');
  });

  it('given a page, when only its query changes, then the focus stays where it was', async () => {
    await harness.navigateByUrl('/first');
    const link = document.querySelector('a') as HTMLElement;
    link.focus();

    await harness.navigateByUrl('/first?day=2026-11-03');

    expect(document.activeElement).toBe(link);
  });

  it('given a page without a heading, when it opens after another, then its content takes the focus', async () => {
    await harness.navigateByUrl('/first');

    await harness.navigateByUrl('/bare');

    expect(document.activeElement).toBe(document.getElementById('content'));
  });
});

describe('focusContent', () => {
  it('given a page with content, when called, then the content has the focus', () => {
    const fixture = TestBed.createComponent(FirstStubComponent);
    document.body.appendChild(fixture.nativeElement);
    fixture.detectChanges();

    focusContent(document);

    expect(document.activeElement).toBe(fixture.nativeElement.querySelector('#content'));
    fixture.nativeElement.remove();
  });
});

@Component({
  imports: [FocusRoomDirective],
  template: '<div ccFocusRoom tabindex="0" data-row><button data-a>Mon</button><button data-b>Tue</button></div>'
})
class ScrollingRowHostComponent {}

// jsdom lays nothing out, so the boxes are given: a row 300 px wide and 44 px high at the page's corner.
describe('FocusRoomDirective', () => {
  const box = (left: number, right: number, top = 0, bottom = 44) => ({ left, right, top, bottom, width: right - left, height: bottom - top, x: left, y: top, toJSON: () => ({}) }) as DOMRect;
  const place = (button: [number, number, number?, number?]) => {
    const fixture = TestBed.createComponent(ScrollingRowHostComponent);
    fixture.detectChanges();
    const row: HTMLElement = fixture.nativeElement.querySelector('[data-row]');
    const target: HTMLElement = fixture.nativeElement.querySelector('[data-b]');
    vi.spyOn(row, 'getBoundingClientRect').mockReturnValue(box(0, 300, 0, 200));
    vi.spyOn(target, 'getBoundingClientRect').mockReturnValue(box(...button));
    row.scrollLeft = 100;
    row.scrollTop = 100;
    return { row, target };
  };

  beforeEach(() => vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame'] }));
  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('given a control the browser left flush with the right edge, when it takes the focus, then the row scrolls on by the ring\'s room', () => {
    const { row, target } = place([220, 299, 50, 94]);

    target.focus();
    vi.advanceTimersByTime(20);

    expect([row.scrollLeft, row.scrollTop]).toEqual([107, 100]);
  });

  it('given a control flush with the left and the top edge, when it takes the focus, then the row scrolls back by the ring\'s room both ways', () => {
    const { row, target } = place([2, 80, 3, 47]);

    target.focus();
    vi.advanceTimersByTime(20);

    expect([row.scrollLeft, row.scrollTop]).toEqual([94, 95]);
  });

  it('given a control flush with the bottom edge, when it takes the focus, then the column scrolls on', () => {
    const { row, target } = place([50, 250, 150, 198]);

    target.focus();
    vi.advanceTimersByTime(20);

    expect([row.scrollLeft, row.scrollTop]).toEqual([100, 106]);
  });

  it('given a control in clear view, or the row itself, when it takes the focus, then nothing scrolls', () => {
    const { row, target } = place([50, 250, 50, 94]);

    target.focus();
    row.focus();
    vi.advanceTimersByTime(20);

    expect([row.scrollLeft, row.scrollTop]).toEqual([100, 100]);
  });
});

describe('focusWhenRendered', () => {
  const create = () => {
    const fixture = TestBed.createComponent(SwapStubComponent);
    document.body.appendChild(fixture.nativeElement);
    fixture.detectChanges();
    return fixture;
  };
  const find = (fixture: ReturnType<typeof create>, selector: string) => fixture.nativeElement.querySelector(selector) as HTMLElement;

  afterEach(() => document.querySelector('cc-swap-stub')?.remove());

  it('given a selector, when the next render is done, then the first match in the component has the focus', () => {
    const fixture = create();

    fixture.componentInstance.focus('[data-second]');
    fixture.detectChanges();

    expect(document.activeElement).toBe(find(fixture, '[data-second]'));
  });

  it('given a heading as the target, when focused, then it is focusable by script only', () => {
    const fixture = create();

    fixture.componentInstance.focus('[data-title]');
    fixture.detectChanges();

    expect(document.activeElement).toBe(find(fixture, '[data-title]'));
    expect(find(fixture, '[data-title]').getAttribute('tabindex')).toBe('-1');
  });

  it('given ifLost and the focus on another control, when rendered, then the focus is not taken from it', () => {
    const fixture = create();
    find(fixture, '[data-first]').focus();

    fixture.componentInstance.focus('[data-second]', { ifLost: true });
    fixture.detectChanges();

    expect(document.activeElement).toBe(find(fixture, '[data-first]'));
  });

  it('given ifLost and the focus fallen to the document, when rendered, then the target takes it', () => {
    const fixture = create();
    (document.activeElement as HTMLElement | null)?.blur();

    fixture.componentInstance.focus('[data-second]', { ifLost: true });
    fixture.detectChanges();

    expect(document.activeElement).toBe(find(fixture, '[data-second]'));
  });

  it('given a selector nothing matches, when rendered, then the focus stays', () => {
    const fixture = create();
    find(fixture, '[data-first]').focus();

    fixture.componentInstance.focus('[data-missing]');
    fixture.detectChanges();

    expect(document.activeElement).toBe(find(fixture, '[data-first]'));
  });
});
