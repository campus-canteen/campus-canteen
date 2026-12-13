// The counter's camera in end-to-end tests (D64, QR1): the ticket's QR code copied off the student's page, and a
// stand-in camera that shows it. Used by the main run's QR ticket flow and the late run's rating flow (e2e-late/).
import { Locator } from '@playwright/test';

/**
 * The ticket's QR code as a picture of its own: the page colours it by class, so its computed colours are written into
 * the copy (a data URL has no stylesheet).
 */
export function ticketSvg(qr: Locator): Promise<string> {
  return qr.evaluate(element => {
    const copy = element.cloneNode(true) as SVGElement;
    copy.setAttribute('xmlns', 'http://www.w3.org/2000/svg');
    const parts = element.querySelectorAll('rect, path');
    copy.querySelectorAll('rect, path').forEach((part, index) => part.setAttribute('fill', getComputedStyle(parts[index]).fill));
    return copy.outerHTML;
  });
}

/**
 * Stands in for the camera (runs in the page before the app, `page.context().addInitScript(fakeCamera, svg)`):
 * `getUserMedia` answers with a canvas's stream that shows the ticket's QR code on white, as a phone held up to the
 * counter's camera would. Everything after it is real: the video, the frames drawn and read, jsQR, the page. The canvas
 * is drawn again every 100 ms, or the stream sends no frames.
 */
export function fakeCamera(svg: string): void {
  const start = async (): Promise<MediaStream> => {
    const image = new Image();
    image.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
    await image.decode();
    const canvas = document.createElement('canvas');
    canvas.width = 480;
    canvas.height = 360;
    const context = canvas.getContext('2d')!;
    const draw = () => {
      context.fillStyle = 'white';
      context.fillRect(0, 0, canvas.width, canvas.height);
      context.drawImage(image, 120, 60, 240, 240);
    };
    draw();
    setInterval(draw, 100);
    return canvas.captureStream(10);
  };
  Object.defineProperty(navigator, 'mediaDevices', { value: { getUserMedia: start }, configurable: true });
}
