import { CsvColumn, attachmentName, csvBlob, csvCell, csvFileName, csvTable, downloadCsv, saveFile, toCsv } from './csv';

interface Dish { name: string; category: string; price: number; description: string | null }

const columns: CsvColumn<Dish>[] = [
  { header: 'Name', value: dish => dish.name },
  { header: 'Category', value: dish => dish.category },
  { header: 'Price (RON)', value: dish => dish.price },
  { header: 'Description', value: dish => dish.description }
];
const dishes: Dish[] = [
  { name: 'Ciorbă de perișoare', category: 'Soup', price: 12.5, description: null },
  { name: 'Pasta, "al dente"', category: 'Main', price: 25, description: 'Two\nlines' }
];

describe('csvCell', () => {
  const cases: [string | number | null | undefined, string][] = [
    ['plain', 'plain'], [12.5, '12.5'], [-3, '-3'], [null, ''], [undefined, ''],
    ['a, b', '"a, b"'], ['say "hi"', '"say ""hi"""'], ['two\r\nlines', '"two\r\nlines"'], [' edge', '" edge"'],
    ['=SUM(A1)', "'=SUM(A1)"], ['+40 712', "'+40 712"], ['-x', "'-x"], ['@cmd', "'@cmd"], ['=1,2', `"'=1,2"`],
    ['ș ț ă î â', 'ș ț ă î â']
  ];
  for (const [value, expected] of cases) {
    it(`given ${JSON.stringify(value)}, when written, then the cell is ${JSON.stringify(expected)}`, () => {
      const cell = csvCell(value);

      expect(cell).toBe(expected);
    });
  }
});

describe('toCsv', () => {
  it('given rows, when written, then the file starts with the byte-order mark, then the header and each row, every line ended by CRLF', () => {
    const text = toCsv(csvTable('dishes.csv', columns, dishes));

    expect(text).toBe('﻿Name,Category,Price (RON),Description\r\n' +
      'Ciorbă de perișoare,Soup,12.5,\r\n' +
      '"Pasta, ""al dente""",Main,25,"Two\nlines"\r\n');
  });

  it('given no rows, when written, then the file is the header alone', () => {
    const text = toCsv(csvTable('dishes.csv', columns, []));

    expect(text).toBe('﻿Name,Category,Price (RON),Description\r\n');
  });
});

describe('csvFileName', () => {
  it('given one date, when named, then the file is campuscanteen-<what>-<date>.csv', () => {
    const name = csvFileName('report', '2026-12-01');

    expect(name).toBe('campuscanteen-report-2026-12-01.csv');
  });

  it('given a range, when named, then both dates are in the name', () => {
    const name = csvFileName('report', '2026-12-01', '2026-12-31');

    expect(name).toBe('campuscanteen-report-2026-12-01-2026-12-31.csv');
  });

  it('given a range of one day, when named, then the date is in the name once', () => {
    const name = csvFileName('report', '2026-12-01', '2026-12-01');

    expect(name).toBe('campuscanteen-report-2026-12-01.csv');
  });

  it('given no date, when named, then the file is campuscanteen-<what>.csv', () => {
    const name = csvFileName('dishes');

    expect(name).toBe('campuscanteen-dishes.csv');
  });
});

describe('attachmentName', () => {
  it('given both forms, as ASP.NET sends them, when read, then the encoded name wins', () => {
    const name = attachmentName("attachment; filename=plain.csv; filename*=UTF-8''campuscanteen-%C8%99.csv");

    expect(name).toBe('campuscanteen-ș.csv');
  });

  it('given only a quoted name, when read, then it is the name without quotes', () => {
    expect(attachmentName('attachment; filename="campuscanteen-forecast-log.csv"')).toBe('campuscanteen-forecast-log.csv');
  });

  it('given a malformed encoded name, when read, then the plain name is used', () => {
    expect(attachmentName("attachment; filename=plain.csv; filename*=UTF-8''%E0%A4%A")).toBe('plain.csv');
  });

  it('given no header or no name, when read, then there is none', () => {
    expect(attachmentName(null)).toBeNull();
    expect(attachmentName('attachment')).toBeNull();
  });
});

describe('csvBlob', () => {
  it('given a table, when made into a file, then it is UTF-8 CSV whose bytes start with the byte-order mark', async () => {
    const blob = csvBlob(csvTable('dishes.csv', columns, dishes));

    const bytes = new Uint8Array(await blob.arrayBuffer());
    expect(blob.type).toBe('text/csv;charset=utf-8');
    expect(Array.from(bytes.slice(0, 3))).toEqual([0xef, 0xbb, 0xbf]);
  });
});

describe('downloadCsv', () => {
  it('given rows, when downloaded, then the file is handed to be saved under its name', async () => {
    const saved: { fileName: string; blob: Blob }[] = [];

    downloadCsv('campuscanteen-dishes-2026-12-01.csv', columns, dishes, (fileName, blob) => saved.push({ fileName, blob }));

    expect(saved.length).toBe(1);
    expect(saved[0].fileName).toBe('campuscanteen-dishes-2026-12-01.csv');
    expect(await saved[0].blob.text()).toContain('Ciorbă de perișoare,Soup,12.5,');
  });
});

describe('saveFile', () => {
  const urls = URL as unknown as { createObjectURL?: (blob: Blob) => string; revokeObjectURL?: (url: string) => void };
  const original = { create: urls.createObjectURL, revoke: urls.revokeObjectURL };

  afterEach(() => {
    urls.createObjectURL = original.create;
    urls.revokeObjectURL = original.revoke;
    vi.useRealTimers();
  });

  it('given a file, when saved, then a hidden download link to it is clicked, removed, and its URL released afterwards', () => {
    vi.useFakeTimers();
    const revoked: string[] = [];
    urls.createObjectURL = () => 'blob:csv';
    urls.revokeObjectURL = url => revoked.push(url);
    const clicked: { href: string; download: string }[] = [];
    const onClick = (event: Event) => {
      const link = event.target as HTMLAnchorElement;
      event.preventDefault();
      clicked.push({ href: link.getAttribute('href')!, download: link.download });
    };
    document.addEventListener('click', onClick);

    saveFile('campuscanteen-dishes.csv', new Blob(['x']));
    const revokedAtOnce = revoked.length;
    vi.runAllTimers();
    document.removeEventListener('click', onClick);

    expect(clicked).toEqual([{ href: 'blob:csv', download: 'campuscanteen-dishes.csv' }]);
    expect(document.querySelector('a[download]')).toBeNull();
    expect(revokedAtOnce).toBe(0);
    expect(revoked).toEqual(['blob:csv']);
  });
});
