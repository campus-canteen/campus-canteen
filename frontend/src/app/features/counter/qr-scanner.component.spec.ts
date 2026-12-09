import { ComponentFixture, TestBed } from '@angular/core/testing';
import { QrScannerComponent, SCAN_INTERVAL_MS } from './qr-scanner.component';
import { CAMERA, QR_DECODER, QrDecode } from '../../shared/ui/qr';

/** A camera stream with one track that records whether it was stopped. */
function fakeStream() {
  const track = { stopped: false, stop() { this.stopped = true; } };
  return { track, stream: { getTracks: () => [track] } as unknown as MediaStream };
}

// The counter's scanner (D64): the camera and the decoder are fakes behind their tokens, since jsdom has neither.
describe('QrScannerComponent', () => {
  let fixture: ComponentFixture<QrScannerComponent>;
  let camera: { resolve: (stream: MediaStream) => void; reject: (error: unknown) => void };
  let frames: (string | null)[];
  let scanned: string[];
  const state = () => (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('[data-scanner-state]')!;
  const decode: QrDecode = () => frames.shift() ?? null;
  /** Lets the camera's and decoder's promises settle (no zone waits for them), then renders. */
  const settle = async () => { await new Promise(resolve => setTimeout(resolve)); fixture.detectChanges(); };

  beforeEach(() => {
    frames = [];
    scanned = [];
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    TestBed.configureTestingModule({
      providers: [
        { provide: CAMERA, useValue: () => new Promise<MediaStream>((resolve, reject) => { camera = { resolve, reject }; }) },
        { provide: QR_DECODER, useValue: () => Promise.resolve(decode) }
      ]
    });
    fixture = TestBed.createComponent(QrScannerComponent);
    fixture.componentInstance.scanned.subscribe(text => scanned.push(text));
    fixture.detectChanges();
  });

  afterEach(() => vi.useRealTimers());

  it('given the camera not started yet, when shown, then it says so in a status', () => {
    expect(state().textContent).toContain('Starting the camera.');
    expect(state().getAttribute('role')).toBe('status');
  });

  it('given the camera started, when shown, then the video shows the stream and the line says what to do', async () => {
    const { stream } = fakeStream();

    camera.resolve(stream);
    await settle();

    const video = (fixture.nativeElement as HTMLElement).querySelector('video')!;
    expect(video.srcObject).toBe(stream);
    expect(video.classList.contains('hidden')).toBe(false);
    expect(state().textContent).toContain('Hold the student’s ticket up to the camera.');
  });

  it('given frames without a code and then one with, when read, then the code\'s text is sent once and the camera stops', async () => {
    const { stream, track } = fakeStream();
    frames = [null, null, 'campuscanteen:order:1', 'campuscanteen:order:2'];
    camera.resolve(stream);
    await settle();

    vi.advanceTimersByTime(SCAN_INTERVAL_MS * 5);

    expect(scanned).toEqual(['campuscanteen:order:1']);
    expect(track.stopped).toBe(true);
  });

  it('given the scanner closed while scanning, when destroyed, then the camera stops and nothing more is read', async () => {
    const { stream, track } = fakeStream();
    camera.resolve(stream);
    await settle();

    fixture.destroy();
    frames = ['campuscanteen:order:1'];
    vi.advanceTimersByTime(SCAN_INTERVAL_MS * 2);

    expect(track.stopped).toBe(true);
    expect(scanned).toEqual([]);
  });

  it('given the scanner closed before the camera started, when the camera starts, then it is stopped at once', async () => {
    const { stream, track } = fakeStream();

    fixture.destroy();
    camera.resolve(stream);
    await settle();

    expect(track.stopped).toBe(true);
  });

  const failures: [string, string, string][] = [
    ['NotAllowedError', 'refused', 'The camera is not allowed.'],
    ['SecurityError', 'refused', 'The camera is not allowed.'],
    ['NotFoundError', 'noCamera', 'No camera was found.'],
    ['NotSupportedError', 'noCamera', 'No camera was found.'],
    ['AbortError', 'failed', 'The scanner could not start.']
  ];
  for (const [name, expected, message] of failures) {
    it(`given the camera fails with ${name}, when shown, then the alert says ${expected} and points to typing the name`, async () => {
      camera.reject(new DOMException('camera', name));
      await settle();

      expect(state().getAttribute('data-state')).toBe(expected);
      expect(state().getAttribute('role')).toBe('alert');
      expect(state().textContent).toContain(message);
      expect(state().textContent).toContain('the student’s name');
      expect((fixture.nativeElement as HTMLElement).querySelector('video')!.classList.contains('hidden')).toBe(true);
    });
  }

  it('given something that is not an error, when the camera fails with it, then the scanner could not start', async () => {
    camera.reject('nothing');
    await settle();

    expect(state().getAttribute('data-state')).toBe('failed');
  });

  // Sprint 7 review, finding 4: the decoder's chunk can fail to load (offline, or the app redeployed meanwhile).
  describe('given the decoder fails to load', () => {
    let rejectDecoder: (error: unknown) => void;

    beforeEach(() => {
      fixture.destroy();
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({
        providers: [
          { provide: CAMERA, useValue: () => new Promise<MediaStream>((resolve, reject) => { camera = { resolve, reject }; }) },
          { provide: QR_DECODER, useValue: () => new Promise<QrDecode>((_, reject) => { rejectDecoder = reject; }) }
        ]
      });
      fixture = TestBed.createComponent(QrScannerComponent);
      fixture.detectChanges();
    });

    it('when the camera had started, then the camera stops and the scanner could not start', async () => {
      const { stream, track } = fakeStream();
      camera.resolve(stream);
      await settle();

      rejectDecoder(new TypeError('Failed to fetch dynamically imported module'));
      await settle();

      expect(track.stopped).toBe(true);
      expect(state().getAttribute('data-state')).toBe('failed');
    });

    it('when the camera starts only afterwards, then it is stopped at once', async () => {
      const { stream, track } = fakeStream();
      rejectDecoder(new TypeError('Failed to fetch dynamically imported module'));
      await settle();

      camera.resolve(stream);
      await settle();

      expect(track.stopped).toBe(true);
      expect(state().getAttribute('data-state')).toBe('failed');
    });
  });
});
