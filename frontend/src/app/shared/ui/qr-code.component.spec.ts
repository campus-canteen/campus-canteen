import { ComponentFixture, TestBed } from '@angular/core/testing';
import { QrCodeComponent } from './qr-code.component';
import { QR_MATRIX, QrMatrix } from './qr';

// A QR code drawn as SVG (D64), from a matrix the token builds (a fake here: the real one is qr.spec.ts's).
describe('QrCodeComponent', () => {
  let fixture: ComponentFixture<QrCodeComponent>;
  let builds: { text: string; resolve: (matrix: QrMatrix) => void; reject: (error: unknown) => void }[];
  const svg = () => (fixture.nativeElement as HTMLElement).querySelector('svg');
  /** Lets the build's promise settle (no zone waits for it), then renders. */
  const settle = async () => { await new Promise(resolve => setTimeout(resolve)); fixture.detectChanges(); };

  beforeEach(() => {
    builds = [];
    TestBed.configureTestingModule({
      providers: [{ provide: QR_MATRIX, useValue: (text: string) => new Promise<QrMatrix>((resolve, reject) => builds.push({ text, resolve, reject })) }]
    });
    fixture = TestBed.createComponent(QrCodeComponent);
    fixture.componentRef.setInput('text', 'campuscanteen:order:1');
    fixture.componentRef.setInput('label', 'QR code of order #000001');
    fixture.detectChanges();
  });

  it('given the matrix not built yet, when shown, then nothing is drawn', () => {
    expect(builds.map(build => build.text)).toEqual(['campuscanteen:order:1']);
    expect(svg()).toBeNull();
  });

  it('given the matrix built, when shown, then the code is an image named by its label, its modules inside a four-module margin', async () => {
    builds[0].resolve({ size: 2, dark: [true, false, false, true] });
    await settle();

    expect(svg()!.getAttribute('role')).toBe('img');
    expect(svg()!.getAttribute('aria-label')).toBe('QR code of order #000001');
    expect(svg()!.getAttribute('viewBox')).toBe('0 0 10 10');
    expect(svg()!.querySelector('path')!.getAttribute('d')).toBe('M4 4h1v1h-1zM5 5h1v1h-1z');
  });

  it('given the build fails, when shown, then nothing is drawn', async () => {
    builds[0].reject(new Error('no qrcode'));
    await settle();

    expect(svg()).toBeNull();
  });

  it('given the text changes before the first build ends, when the old build ends last, then the new text\'s code is drawn', async () => {
    fixture.componentRef.setInput('text', 'campuscanteen:order:2');
    fixture.detectChanges();

    builds[1].resolve({ size: 1, dark: [true] });
    builds[0].resolve({ size: 2, dark: [true, true, true, true] });
    await settle();

    expect(svg()!.getAttribute('viewBox')).toBe('0 0 9 9');
  });
});
