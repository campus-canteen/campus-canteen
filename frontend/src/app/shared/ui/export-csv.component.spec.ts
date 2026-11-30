import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CsvTable, SAVE_FILE } from '../../core/export/csv';
import { ExportCsvComponent } from './export-csv.component';

describe('ExportCsvComponent', () => {
  let fixture: ComponentFixture<ExportCsvComponent>;
  let saved: { fileName: string; blob: Blob }[];
  const button = () => fixture.nativeElement.querySelector('button') as HTMLButtonElement;
  const table = (rows: CsvTable['rows']): CsvTable => ({ fileName: 'campuscanteen-dishes-2026-12-01.csv', header: ['Name', 'Price'], rows });

  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ providers: [{ provide: SAVE_FILE, useValue: (fileName: string, blob: Blob) => saved.push({ fileName, blob }) }] });
    fixture = TestBed.createComponent(ExportCsvComponent);
  });

  it('given rows, when Export CSV is clicked, then the table is saved as CSV under its file name', async () => {
    fixture.componentRef.setInput('table', table([['Ciorbă', 12.5]]));
    fixture.detectChanges();

    button().click();

    expect(button().textContent).toContain('Export CSV');
    expect(saved.length).toBe(1);
    expect(saved[0].fileName).toBe('campuscanteen-dishes-2026-12-01.csv');
    // Blob.text() drops the byte-order mark while decoding, so read the bytes with it kept.
    const text = new TextDecoder('utf-8', { ignoreBOM: true }).decode(await saved[0].blob.arrayBuffer());
    expect(text).toBe('﻿Name,Price\r\nCiorbă,12.5\r\n');
  });

  it('given no rows, when shown, then Export CSV is disabled', () => {
    fixture.componentRef.setInput('table', table([]));

    fixture.detectChanges();

    expect(button().disabled).toBe(true);
  });

  it('given a note, when shown, then it says what the file holds beside the button', () => {
    fixture.componentRef.setInput('table', table([['Ana Pop', 'Picked up']]));
    fixture.componentRef.setInput('note', 'The file holds student names.');

    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('The file holds student names.');
  });
});
