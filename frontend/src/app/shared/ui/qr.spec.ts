import { TestBed } from '@angular/core/testing';
import jsQR from 'jsqr';
import { CAMERA, ORDER_QR_PREFIX, QR_MATRIX, QrMatrix, orderIdFromQr, orderQrText, qrPath } from './qr';

const ORDER_ID = '0195b000-0000-7000-8000-000000000042';

/** A matrix drawn as RGBA pixels, `scale` pixels a module, with a four-module light margin: what a camera would see. */
function pixels(matrix: QrMatrix, scale: number): { data: Uint8ClampedArray; side: number } {
  const side = (matrix.size + 8) * scale;
  const data = new Uint8ClampedArray(side * side * 4).fill(255);
  for (let y = 0; y < side; y++) {
    for (let x = 0; x < side; x++) {
      const row = Math.floor(y / scale) - 4;
      const column = Math.floor(x / scale) - 4;
      const dark = row >= 0 && column >= 0 && row < matrix.size && column < matrix.size && matrix.dark[row * matrix.size + column];
      if (dark) data.fill(0, (y * side + x) * 4, (y * side + x) * 4 + 3);
    }
  }
  return { data, side };
}

// The ticket's QR code (D64): what it holds, how the counter reads it back, and the modules it is drawn from.
describe('qr', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('given an order id, when its QR text is made, then it is the id behind our prefix', () => {
    const text = orderQrText(ORDER_ID);

    expect(text).toBe(`campuscanteen:order:${ORDER_ID}`);
    expect(text.startsWith(ORDER_QR_PREFIX)).toBe(true);
  });

  const read: [string, string, string | null][] = [
    ['our ticket', `campuscanteen:order:${ORDER_ID}`, ORDER_ID],
    ['our ticket in capitals, with spaces around', `  CAMPUSCANTEEN:ORDER:${ORDER_ID.toUpperCase()} `, ORDER_ID],
    ['a web address', 'https://example.com/', null],
    ['our prefix with no id', 'campuscanteen:order:', null],
    ['our prefix with something that is not an id', 'campuscanteen:order:12345', null],
    ['a bare id without our prefix', ORDER_ID, null]
  ];
  for (const [what, text, expected] of read) {
    it(`given ${what}, when read back, then the order id is ${expected ?? 'none'}`, () => {
      const id = orderIdFromQr(text);

      expect(id).toBe(expected);
    });
  }

  it('given a matrix, when drawn as a path, then each dark module is one unit square inside the margin', () => {
    const matrix: QrMatrix = { size: 2, dark: [true, false, false, true] };

    const path = qrPath(matrix, 4);

    expect(path).toBe('M4 4h1v1h-1zM5 5h1v1h-1z');
  });

  it('given a browser with a camera, when the camera is asked for, then it asks for video only, from the back camera', async () => {
    const asked: MediaStreamConstraints[] = [];
    const stream = {} as MediaStream;
    vi.stubGlobal('navigator', { mediaDevices: { getUserMedia: (constraints: MediaStreamConstraints) => { asked.push(constraints); return Promise.resolve(stream); } } });

    const started = await TestBed.inject(CAMERA)();

    expect(started).toBe(stream);
    expect(asked).toEqual([{ video: { facingMode: 'environment' }, audio: false }]);
  });

  it('given a browser without a camera API, when the camera is asked for, then it is refused as not supported', async () => {
    vi.stubGlobal('navigator', {});

    const started = TestBed.inject(CAMERA)();

    await expect(started).rejects.toMatchObject({ name: 'NotSupportedError' });
  });

  it('given an order\'s QR text, when the real qrcode builds its matrix, then jsQR reads the same text back', async () => {
    const build = TestBed.inject(QR_MATRIX);

    const matrix = await build(orderQrText(ORDER_ID));

    expect(matrix.dark.length).toBe(matrix.size * matrix.size);
    const { data, side } = pixels(matrix, 4);
    expect(jsQR(data, side, side)?.data).toBe(orderQrText(ORDER_ID));
  });
});
