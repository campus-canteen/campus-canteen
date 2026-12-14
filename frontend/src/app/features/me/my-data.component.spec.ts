import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MyDataComponent } from './my-data.component';
import { SAVE_FILE } from '../../core/export/csv';
import { SavedFile, recordSaves } from '../../../testing/dom';

const DATA = '/api/v1/me/data';

// *Download my data* (D68, route 51): the API's file saved under its name, a refusal said here.
describe('MyDataComponent', () => {
  let fixture: ComponentFixture<MyDataComponent>;
  let http: HttpTestingController;
  let saved: SavedFile[];
  const page = () => fixture.nativeElement as HTMLElement;
  const button = () => page().querySelector('[data-download-data]') as HTMLButtonElement;
  const settle = async () => {
    // A refusal's body is read back from its blob first, which takes a real turn of the event loop.
    await new Promise(resolve => setTimeout(resolve));
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: SAVE_FILE, useValue: recordSaves(saved) }] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(MyDataComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the button, when pressed, then it is busy until the API answers, then the file is saved under the API\'s name', async () => {
    button().click();
    fixture.detectChanges();
    expect(button().disabled).toBe(true);
    expect(button().textContent).toContain('Preparing the file');

    http.expectOne(DATA).flush(new Blob(['{"account":{}}'], { type: 'application/json' }), {
      headers: { 'Content-Disposition': 'attachment; filename=campuscanteen-my-data-2026-11-02.json' }
    });
    await settle();

    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-my-data-2026-11-02.json']);
    expect(await saved[0].blob.text()).toBe('{"account":{}}');
    expect(page().querySelector('[role="status"]')!.textContent).toContain('Your data is saved as campuscanteen-my-data-2026-11-02.json.');
    expect(button().disabled).toBe(false);
  });

  it('given the API refuses, when pressed, then its message shows in an alert and nothing is saved', async () => {
    button().click();
    http.expectOne(DATA).flush(new Blob([JSON.stringify({ code: 'Auth.Forbidden', detail: 'Only students.' })], { type: 'application/problem+json' }), { status: 403, statusText: 'Forbidden' });
    await settle();

    expect(saved).toEqual([]);
    expect(page().querySelector('[role="alert"]')!.textContent).toContain('Your account cannot do this.');
  });
});
