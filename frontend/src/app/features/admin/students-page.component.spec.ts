import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { StudentsPageComponent } from './students-page.component';
import { StudentAccount, StudentAccountsPage } from '../../core/models/api.models';
import { problem, studentAccount } from '../../../testing/api-fakes';

const STUDENTS = '/api/v1/accounts/students';

function pageOf(students: StudentAccount[], overrides: Partial<StudentAccountsPage> = {}): StudentAccountsPage {
  return { students, page: 1, pageSize: 20, totalCount: students.length, ...overrides };
}

// The administrator's students (D68, R18, routes 53 and 54): the API's pages, a search sent when pressed, deactivate and reactivate.
describe('StudentsPageComponent', () => {
  let fixture: ComponentFixture<StudentsPageComponent>;
  let http: HttpTestingController;
  const page = () => fixture.nativeElement as HTMLElement;
  const rows = () => Array.from(page().querySelectorAll('table[data-students] tbody tr')) as HTMLTableRowElement[];
  const cells = (row: HTMLTableRowElement) => Array.from(row.querySelectorAll('td')).map(cell => cell.textContent!.trim());
  const list = (): TestRequest => http.expectOne(request => request.url === STUDENTS);
  const button = (selector: string) => page().querySelector(selector) as HTMLButtonElement;
  const render = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(StudentsPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given nothing loaded yet, when opened, then it asks for the first page with no search and says it is loading', () => {
    const request = list();

    expect(request.request.params.get('page')).toBe('1');
    expect(request.request.params.has('search')).toBe(false);
    expect(page().textContent).toContain('Loading the students.');
    request.flush(pageOf([]));
  });

  it('given students, when loaded, then each is a row with name, email and status, and the heading counts them', async () => {
    list().flush(pageOf([
      studentAccount({ name: 'Ana Pop (SYNTHETIC)', email: 'ana.pop@info.uaic.ro' }),
      studentAccount({ name: 'Radu Ionescu (SYNTHETIC)', email: 'radu.ionescu@info.uaic.ro', isActive: false })
    ], { totalCount: 2 }));
    await render();

    expect(rows().map(cells)).toEqual([
      ['Ana Pop (SYNTHETIC)', 'ana.pop@info.uaic.ro', 'Active', 'Deactivate'],
      ['Radu Ionescu (SYNTHETIC)', 'radu.ionescu@info.uaic.ro', 'Deactivated', 'Reactivate']
    ]);
    expect(page().querySelector('h2')!.textContent).toContain('All students');
    expect(page().querySelector('[data-student-count]')!.textContent).toBe('(2 in all)');
    expect(rows()[0].querySelector('button')!.getAttribute('aria-label')).toBe('Deactivate Ana Pop (SYNTHETIC)');
  });

  it('given no students, when loaded, then it says there are none yet', async () => {
    list().flush(pageOf([]));
    await render();

    expect(page().textContent).toContain('No students yet.');
  });

  it('given a search typed, when Search is pressed, then the first page of matches is asked and the heading names the search', async () => {
    list().flush(pageOf([studentAccount()], { page: 2, totalCount: 30 }));
    await render();
    const box = page().querySelector('input[name="search"]') as HTMLInputElement;
    box.value = '  pop ';
    box.dispatchEvent(new Event('input'));

    page().querySelector('form[data-student-search]')!.dispatchEvent(new Event('submit'));
    const request = list();
    expect(request.request.params.get('search')).toBe('pop');
    expect(request.request.params.get('page')).toBe('1');
    request.flush(pageOf([]));
    await render();

    expect(page().querySelector('h2')!.textContent).toContain('Matching “pop”');
    expect(page().textContent).toContain('No student matches this search.');
  });

  it('given more than one page, when Next and Previous are pressed, then the next and previous pages are asked', async () => {
    list().flush(pageOf([studentAccount()], { totalCount: 45 }));
    await render();
    expect(page().textContent).toContain('Page 1 of 3');
    expect(button('[data-previous]').disabled).toBe(true);

    button('[data-next]').click();
    const next = list();
    expect(next.request.params.get('page')).toBe('2');
    next.flush(pageOf([studentAccount()], { page: 2, totalCount: 45 }));
    await render();
    button('[data-previous]').click();

    expect(list().request.params.get('page')).toBe('1');
  });

  it('given one page, when loaded, then there is no pager', async () => {
    list().flush(pageOf([studentAccount()]));
    await render();

    expect(page().querySelector('[data-next]')).toBeNull();
  });

  it('given an active student, when deactivated, then it PUTs isActive false, the row says Deactivated and the focus is on Reactivate', async () => {
    const ana = studentAccount();
    list().flush(pageOf([ana]));
    await render();

    rows()[0].querySelector('button')!.click();
    fixture.detectChanges();
    expect(rows()[0].querySelector('button')!.disabled).toBe(true);
    const request = http.expectOne(`${STUDENTS}/${ana.id}`);
    expect(request.request.body).toEqual({ isActive: false });
    request.flush({ ...ana, isActive: false });
    await render();

    expect(cells(rows()[0])).toEqual(['Ana Pop (SYNTHETIC)', 'ana.pop@info.uaic.ro', 'Deactivated', 'Reactivate']);
    expect(page().querySelector('[role="status"]')!.textContent).toContain('Ana Pop (SYNTHETIC) is deactivated and signed out.');
    expect(document.activeElement).toBe(rows()[0].querySelector('[data-toggle]'));
  });

  it('given a deactivated student, when reactivated, then it PUTs isActive true and says they can sign in', async () => {
    const radu = studentAccount({ name: 'Radu Ionescu (SYNTHETIC)', isActive: false });
    list().flush(pageOf([radu]));
    await render();

    rows()[0].querySelector('button')!.click();
    const request = http.expectOne(`${STUDENTS}/${radu.id}`);
    expect(request.request.body).toEqual({ isActive: true });
    request.flush({ ...radu, isActive: true });
    await render();

    expect(page().querySelector('[role="status"]')!.textContent).toContain('Radu Ionescu (SYNTHETIC) is active again and can sign in.');
  });

  it('given an account no longer a student, when changed, then it says so and reads the page again', async () => {
    const ana = studentAccount();
    list().flush(pageOf([ana]));
    await render();

    rows()[0].querySelector('button')!.click();
    const refusal = problem('Account.NotFound', 404);
    http.expectOne(`${STUDENTS}/${ana.id}`).flush(refusal.body, refusal.init);
    await render();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('That account is not a student’s any more.');
    list().flush(pageOf([]));
  });

  it('given the list fails, when opened, then the API\'s message shows', async () => {
    const refusal = problem('Auth.Forbidden', 403);
    list().flush(refusal.body, refusal.init);
    await render();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('Your account cannot do this.');
  });

  it('given two reads on their way, when the older answers last, then the list keeps the newer', async () => {
    const first = list();
    page().querySelector('form[data-student-search]')!.dispatchEvent(new Event('submit'));
    const second = list();

    second.flush(pageOf([studentAccount({ name: 'Newer (SYNTHETIC)' })]));
    first.flush(pageOf([studentAccount({ name: 'Older (SYNTHETIC)' })]));
    await render();

    expect(rows().map(row => cells(row)[0])).toEqual(['Newer (SYNTHETIC)']);
  });

  it('given the page left while the list loads, when destroyed, then the request is cancelled (MIN-04)', () => {
    const request = list();

    fixture.destroy();

    expect(request.cancelled).toBe(true);
  });
});
