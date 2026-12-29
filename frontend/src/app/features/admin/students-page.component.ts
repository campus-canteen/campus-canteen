import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { StudentAccount, StudentAccountsPage } from '../../core/models/api.models';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';

/**
 * The administrator's students (D68, R18 widened, routes 53 and 54): one page of the API's at a time (its page size),
 * searched in the name or email when *Search* is pressed, with *Previous* and *Next*. Deactivate or reactivate takes
 * effect at the student's next request; the button swaps, so the focus moves to the one that replaced it. No CSV: the
 * list is paged and holds students' names, and nothing the administrator plans needs it.
 */
@Component({
  selector: 'cc-students-page',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective, TableFrameComponent, TableComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-8 xl:px-12">
      <h1 class="font-display text-page font-bold text-fg" i18n="@@nav.students">Students</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted" i18n="@@students.intro">Students sign up themselves. A deactivated student is signed out and cannot sign in until reactivated; their orders stay as they are.</p>

      <form (ngSubmit)="search()" novalidate role="search" class="mt-8 flex flex-wrap items-end gap-3" data-student-search>
        <cc-field class="min-w-0 grow sm:max-w-sm" label="Name or email" i18n-label="@@students.searchLabel">
          <input ccInput type="search" name="search" autocomplete="off" spellcheck="false" [(ngModel)]="typed">
        </cc-field>
        <button ccButton variant="secondary" type="submit" [disabled]="loading()" i18n="@@students.search">Search</button>
      </form>

      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-6 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-6 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>

      <section aria-labelledby="students-heading" class="mt-8">
        <h2 id="students-heading" tabindex="-1" class="font-display text-section font-bold text-fg">
          @if (query()) { <ng-container i18n="@@students.matching">Matching “{{ query() }}”</ng-container> } @else { <ng-container i18n="@@students.all">All students</ng-container> }
          @if (result(); as current) {&ngsp;<span class="font-normal text-fg-muted" data-student-count>({{ count(current.totalCount) }})</span>}
        </h2>
        @if (!result() && loading()) {
          <p class="mt-4 text-sm text-fg-muted" i18n="@@students.loading">Loading the students.</p>
        } @else if (result(); as current) {
          @if (!current.students.length) {
            <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center">
              @if (query()) {
                <p class="font-display text-xl font-bold text-fg" i18n="@@students.noMatch">No student matches this search.</p>
              } @else {
                <p class="font-display text-xl font-bold text-fg" i18n="@@students.none">No students yet.</p>
              }
            </div>
          } @else {
            <cc-table-frame class="mt-4" label="Students" i18n-label="@@nav.students">
              <table ccTable [stickyFirst]="true" data-students>
                <thead>
                  <tr>
                    <th scope="col" i18n="@@field.name">Name</th>
                    <th scope="col" i18n="@@field.email">Email</th>
                    <th scope="col" i18n="@@orders.status">Status</th>
                    <th scope="col"><span class="sr-only" i18n="@@orders.actions">Actions</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (student of current.students; track student.id) {
                    <tr [class.text-fg-muted]="!student.isActive" [attr.data-student]="student.id">
                      <td class="min-w-[8rem] font-semibold" [class.text-fg]="student.isActive">{{ student.name }}</td>
                      <td class="whitespace-nowrap">{{ student.email }}</td>
                      <td class="whitespace-nowrap">
                        @if (student.isActive) {
                          <span class="rounded bg-ok-soft px-2 py-0.5 font-semibold text-ok" i18n="@@staff.active">Active</span>
                        } @else {
                          <span class="rounded bg-sunken px-2 py-0.5 font-semibold text-fg-muted" i18n="@@staff.deactivated">Deactivated</span>
                        }
                      </td>
                      <td class="w-px text-right">
                        @if (student.isActive) {
                          <button ccButton size="sm" variant="danger" type="button" class="whitespace-nowrap" [disabled]="busy() === student.id" (click)="setActive(student, false)"
                                  [attr.aria-label]="deactivateNamed(student.name)" data-toggle i18n="@@staff.deactivate">Deactivate</button>
                        } @else {
                          <button ccButton size="sm" variant="secondary" type="button" class="whitespace-nowrap" [disabled]="busy() === student.id" (click)="setActive(student, true)"
                                  [attr.aria-label]="reactivateNamed(student.name)" data-toggle i18n="@@staff.reactivate">Reactivate</button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </cc-table-frame>
            @if (pages() > 1) {
              <div class="mt-4 flex flex-wrap items-center justify-between gap-3">
                <button ccButton variant="secondary" type="button" (click)="open(current.page - 1)" [disabled]="loading() || current.page <= 1" data-previous i18n="@@students.previous">Previous</button>
                <p class="text-sm text-fg-muted" i18n="@@wallet.pageOf">Page {{ current.page }} of {{ pages() }}</p>
                <button ccButton variant="secondary" type="button" (click)="open(current.page + 1)" [disabled]="loading() || current.page >= pages()" data-next i18n="@@students.next">Next</button>
              </div>
            }
          }
        }
      </section>
    </main>
  `
})
export class StudentsPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly focus = focusWhenRendered();
  /** What is typed in the search box; `query` is the search the list shows, set when *Search* is pressed. */
  readonly typed = signal('');
  readonly query = signal('');
  readonly result = signal<StudentAccountsPage | null>(null);
  readonly pages = computed(() => {
    const current = this.result();
    return current ? Math.max(1, Math.ceil(current.totalCount / current.pageSize)) : 1;
  });
  readonly loading = signal(false);
  /** The student whose change is running: its button is disabled meanwhile. */
  readonly busy = signal('');
  readonly message = signal('');
  readonly error = signal('');
  /** Each read takes a number; only the last one sent may change the list (a slow answer never replaces a newer one). */
  private reads = 0;

  constructor() { this.read(1); }

  count(total: number): string {
    return $localize`:@@students.count:${total}:count: in all`;
  }

  deactivateNamed(name: string): string { return $localize`:@@staff.deactivateNamed:Deactivate ${name}:name:`; }

  reactivateNamed(name: string): string { return $localize`:@@staff.reactivateNamed:Reactivate ${name}:name:`; }

  search(): void {
    this.query.set(this.typed().trim());
    this.read(1);
  }

  /** Another page; the focus goes to the list's heading, since the pressed button may be disabled now. */
  open(page: number): void {
    this.read(page, true);
  }

  setActive(student: StudentAccount, isActive: boolean): void {
    if (this.busy()) return;
    this.busy.set(student.id);
    this.notify('');
    this.accounts.updateStudent(student.id, isActive).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: updated => {
        this.busy.set('');
        this.result.update(current => current && { ...current, students: current.students.map(item => (item.id === updated.id ? updated : item)) });
        this.notify(isActive
          ? $localize`:@@students.reactivated:${updated.name}:name: is active again and can sign in.`
          : $localize`:@@students.deactivated:${updated.name}:name: is deactivated and signed out. Reactivate the account to let them sign in again.`);
        this.focus(`[data-student="${updated.id}"] [data-toggle]`, { ifLost: true });
      },
      error: (error: unknown) => {
        this.busy.set('');
        const notStudent = problemCode(error) === 'Account.NotFound';
        this.notify('', notStudent
          ? $localize`:@@students.notFound:That account is not a student’s any more. The list is up to date again.`
          : problemMessage(error, $localize`:@@students.changeFailed:The account could not be changed. Try again.`));
        if (notStudent) this.read(this.result()?.page ?? 1);
      }
    });
  }

  private read(page: number, moveFocus = false): void {
    const read = ++this.reads;
    this.loading.set(true);
    this.accounts.getStudents(this.query(), page).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: result => {
        if (read !== this.reads) return;
        this.loading.set(false);
        this.error.set('');
        this.result.set(result);
        if (moveFocus) this.focus('#students-heading');
      },
      error: (error: unknown) => {
        if (read !== this.reads) return;
        this.loading.set(false);
        this.notify('', problemMessage(error, $localize`:@@students.loadFailed:The students could not be loaded. Try again.`));
      }
    });
  }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.message.set(message);
    this.error.set(error);
  }
}
