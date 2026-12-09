import { Component, DestroyRef, ElementRef, inject, output, signal, viewChild } from '@angular/core';
import { CAMERA, QR_DECODER, QrDecode } from '../../shared/ui/qr';

/** How often a camera frame is read while the scanner is open. */
export const SCAN_INTERVAL_MS = 150;

type ScannerState = 'starting' | 'scanning' | 'refused' | 'noCamera' | 'failed';

/**
 * The counter's scanner (D64): the camera's picture and a line saying what to do, inside the page's `cc-dialog`, which
 * renders it only while open, so it starts the camera when it is created and stops it when it goes. Every
 * `SCAN_INTERVAL_MS` it reads a frame with `QR_DECODER`; the first text found is sent once through `scanned` and the
 * reading stops. It never decides what the text means: the page does. A camera refused, missing or failing says so and
 * points to typing the name, which always works.
 */
@Component({
  selector: 'cc-qr-scanner',
  template: `
    <div class="mt-4 grid gap-3">
      <video #video muted playsinline aria-hidden="true" data-scanner-video
        class="aspect-[4/3] w-full rounded bg-sunken object-cover" [class.hidden]="state() !== 'starting' && state() !== 'scanning'"></video>
      <p class="text-sm leading-6" [class.text-fg-muted]="state() === 'starting' || state() === 'scanning'"
        [class.font-semibold]="failed()" [class.text-danger]="failed()" [attr.role]="failed() ? 'alert' : 'status'" data-scanner-state [attr.data-state]="state()">
        @switch (state()) {
          @case ('starting') { <ng-container i18n="@@counter.scan.starting">Starting the camera.</ng-container> }
          @case ('scanning') { <ng-container i18n="@@counter.scan.hint">Hold the student’s ticket up to the camera. The order is found as soon as its code is read.</ng-container> }
          @case ('refused') { <ng-container i18n="@@counter.scan.refused">The camera is not allowed. Allow it in the browser’s address bar, or close this and type the student’s name.</ng-container> }
          @case ('noCamera') { <ng-container i18n="@@counter.scan.noCamera">No camera was found. Close this and type the student’s name.</ng-container> }
          @case ('failed') { <ng-container i18n="@@counter.scan.failed">The scanner could not start. Close this and type the student’s name.</ng-container> }
        }
      </p>
    </div>
  `
})
export class QrScannerComponent {
  private readonly camera = inject(CAMERA);
  private readonly decoder = inject(QR_DECODER);
  private readonly video = viewChild.required<ElementRef<HTMLVideoElement>>('video');
  /** The text of the first code read. */
  readonly scanned = output<string>();
  readonly state = signal<ScannerState>('starting');
  private stream: MediaStream | null = null;
  private timer: ReturnType<typeof setInterval> | undefined;
  private closed = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.stop());
    // The stream is kept as soon as the camera gives it, so a closed dialog or a decoder that fails to load (Sprint 7
    // review, finding 4) still stops it.
    const camera = this.camera().then(stream => {
      this.stream = stream;
      if (this.closed) this.stop();
      return stream;
    });
    Promise.all([camera, this.decoder()]).then(
      ([stream, decode]) => this.start(stream, decode),
      (error: unknown) => {
        this.stop();
        this.fail(error);
      });
  }

  failed(): boolean {
    const state = this.state();
    return state !== 'starting' && state !== 'scanning';
  }

  private start(stream: MediaStream, decode: QrDecode): void {
    if (this.closed) return;
    const video = this.video().nativeElement;
    video.srcObject = stream;
    // A refused play() (rare: the video is muted) still shows frames once they come; the reading goes on.
    video.play()?.catch(() => undefined);
    this.state.set('scanning');
    this.timer = setInterval(() => {
      const text = decode(video);
      if (text === null) return;
      this.stop();
      this.scanned.emit(text);
    }, SCAN_INTERVAL_MS);
  }

  private fail(error: unknown): void {
    const name = error instanceof DOMException || error instanceof Error ? error.name : '';
    if (name === 'NotAllowedError' || name === 'SecurityError') this.state.set('refused');
    else if (name === 'NotFoundError' || name === 'OverconstrainedError' || name === 'NotSupportedError') this.state.set('noCamera');
    else this.state.set('failed');
  }

  /** Stops the reading and the camera (its light goes off); also when the dialog closes before the camera started. */
  private stop(): void {
    this.closed = true;
    clearInterval(this.timer);
    this.stream?.getTracks().forEach(track => track.stop());
    this.stream = null;
  }
}
