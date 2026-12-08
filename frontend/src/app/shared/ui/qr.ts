import { InjectionToken } from '@angular/core';

/**
 * The ticket's QR code (D64): it holds the order's id behind a prefix, so the counter knows a code is ours. The id is
 * not a secret: only signed-in counter staff act on an order, and only on its own day (R16, R7).
 */
export const ORDER_QR_PREFIX = 'campuscanteen:order:';

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/** The text an order's QR code holds. */
export function orderQrText(orderId: string): string {
  return `${ORDER_QR_PREFIX}${orderId}`;
}

/** The order's id in a scanned text, or null when the text is not one of our tickets. */
export function orderIdFromQr(text: string): string | null {
  const trimmed = text.trim();
  if (!trimmed.toLowerCase().startsWith(ORDER_QR_PREFIX)) return null;
  const id = trimmed.slice(ORDER_QR_PREFIX.length);
  return GUID.test(id) ? id.toLowerCase() : null;
}

/** A QR code's modules: `size` × `size`, row by row, true for a dark module. */
export interface QrMatrix {
  size: number;
  dark: readonly boolean[];
}

/**
 * Builds the modules of a QR code for a text. The `qrcode` package (MIT) is imported only when the first code is drawn,
 * so it is a chunk of its own that only the ticket loads. Error correction M: a cracked or dim phone screen still reads.
 */
export const QR_MATRIX = new InjectionToken<(text: string) => Promise<QrMatrix>>('QR_MATRIX', {
  providedIn: 'root',
  factory: () => async text => {
    const module = await import('qrcode');
    // A CommonJS package: the app's bundler hands its exports over as `default`, Vitest's Node as the module itself.
    const { create } = module.default ?? module;
    const { modules } = create(text, { errorCorrectionLevel: 'M' });
    return { size: modules.size, dark: Array.from(modules.data, module => !!module) };
  }
});

/** The SVG path of a matrix's dark modules, one unit per module, starting `margin` units in (the quiet zone). */
export function qrPath(matrix: QrMatrix, margin: number): string {
  const parts: string[] = [];
  for (let row = 0; row < matrix.size; row++) {
    for (let column = 0; column < matrix.size; column++) {
      if (matrix.dark[row * matrix.size + column]) parts.push(`M${column + margin} ${row + margin}h1v1h-1z`);
    }
  }
  return parts.join('');
}

/** Reads a QR code in the video's current frame: its text, or null when the frame holds none (or no frame yet). */
export type QrDecode = (video: HTMLVideoElement) => string | null;

/** The widest frame the decoder reads: a camera's full frame is slower to search and reads no better. */
const FRAME_WIDTH = 640;

/**
 * The decoder: `jsQR` (Apache 2.0), imported when the counter first opens the scanner, reading each frame drawn into a
 * canvas of its own. The browser's `BarcodeDetector` is not used, since Chrome and Edge on Windows do not have it (D64).
 * Behind a token because jsdom has no canvas: the specs give a fake.
 */
export const QR_DECODER = new InjectionToken<() => Promise<QrDecode>>('QR_DECODER', {
  providedIn: 'root',
  factory: () => async () => {
    const { default: jsQR } = await import('jsqr');
    const canvas = document.createElement('canvas');
    const context = canvas.getContext('2d', { willReadFrequently: true });
    return video => {
      if (!context || video.readyState < HTMLMediaElement.HAVE_CURRENT_DATA || !video.videoWidth) return null;
      const scale = Math.min(1, FRAME_WIDTH / video.videoWidth);
      canvas.width = Math.round(video.videoWidth * scale);
      canvas.height = Math.round(video.videoHeight * scale);
      context.drawImage(video, 0, 0, canvas.width, canvas.height);
      const frame = context.getImageData(0, 0, canvas.width, canvas.height);
      return jsQR(frame.data, frame.width, frame.height, { inversionAttempts: 'attemptBoth' })?.data ?? null;
    };
  }
});

/**
 * The camera: the back one on a phone. A camera needs a secure origin, which `localhost` is. Rejects when the browser
 * has no camera API, no camera is found or the user refuses it; the scanner says which.
 */
export const CAMERA = new InjectionToken<() => Promise<MediaStream>>('CAMERA', {
  providedIn: 'root',
  factory: () => () => {
    if (!navigator.mediaDevices?.getUserMedia) return Promise.reject(new DOMException('No camera API.', 'NotSupportedError'));
    return navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' }, audio: false });
  }
});
