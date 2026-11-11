import { TestBed } from '@angular/core/testing';
import { HeroArtComponent } from './hero-art.component';

describe('HeroArtComponent', () => {
  it('given the illustration, when drawn, then it is decorative and hidden from screen readers', () => {
    const fixture = TestBed.createComponent(HeroArtComponent);

    fixture.detectChanges();

    const svg = (fixture.nativeElement as HTMLElement).querySelector('svg')!;
    expect(svg.getAttribute('aria-hidden')).toBe('true');
  });
});
