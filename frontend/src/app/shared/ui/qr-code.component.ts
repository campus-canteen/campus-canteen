import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { QR_MATRIX, QrMatrix, qrPath } from './qr';

/** The quiet zone around a code, in modules: the standard asks for four. */
const QR_MARGIN = 4;

/**
 * A QR code drawn as SVG (D64): one path of dark modules (`fill-qr-ink`) on a light ground (`fill-qr-paper`) in both
 * themes, since a camera reads dark on light. It scales crisply to its box (`shape-rendering: crispEdges`). The matrix
 * comes from `QR_MATRIX`, which loads `qrcode` the first time; until then, or if it fails, the box stays empty and the
 * page around it still says what to do. `label` is the picture's accessible name.
 */
@Component({
  selector: 'cc-qr-code',
  template: `
    @if (matrix()) {
      <svg [attr.viewBox]="'0 0 ' + side() + ' ' + side()" role="img" [attr.aria-label]="label()" shape-rendering="crispEdges"
        class="block h-full w-full rounded" data-qr>
        <rect [attr.width]="side()" [attr.height]="side()" class="fill-qr-paper" />
        <path [attr.d]="path()" class="fill-qr-ink" />
      </svg>
    }
  `,
  host: { class: 'block' }
})
export class QrCodeComponent {
  private readonly build = inject(QR_MATRIX);
  readonly text = input.required<string>();
  readonly label = input.required<string>();
  readonly matrix = signal<QrMatrix | null>(null);
  readonly side = computed(() => (this.matrix()?.size ?? 0) + 2 * QR_MARGIN);
  readonly path = computed(() => {
    const matrix = this.matrix();
    return matrix ? qrPath(matrix, QR_MARGIN) : '';
  });

  constructor() {
    effect(() => {
      const text = this.text();
      this.matrix.set(null);
      this.build(text).then(
        matrix => { if (this.text() === text) this.matrix.set(matrix); },
        () => this.matrix.set(null));
    });
  }
}
