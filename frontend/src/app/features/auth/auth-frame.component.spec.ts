import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { AuthFrameComponent } from './auth-frame.component';

// The frame's side panel (from 1024 px; its width is CSS, so the end-to-end runs and the shots show it).
describe('AuthFrameComponent', () => {
  let fixture: ComponentFixture<AuthFrameComponent>;
  const panel = () => (fixture.nativeElement as HTMLElement).querySelector('[data-auth-panel]')!;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideRouter([])] });
    fixture = TestBed.createComponent(AuthFrameComponent);
    fixture.detectChanges();
  });

  it('given the panel, when shown, then its three steps are text and the drawing of the pans is hidden from a screen reader', () => {
    expect(panel().querySelectorAll('ol li')).toHaveLength(3);
    const pans = Array.from(panel().querySelectorAll('[aria-hidden="true"] p')).map(pan => pan.textContent);
    expect(pans).toEqual(['Soup', 'Main', 'Side', 'Dessert']);
  });

  it('given the panel, when shown, then it is outside main, so the page’s own heading stays its first', () => {
    expect(panel().closest('main')).toBeNull();
    expect(panel().querySelector('h1')).toBeNull();
  });
});
