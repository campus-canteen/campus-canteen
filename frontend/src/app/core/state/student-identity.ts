import { Injectable } from '@angular/core';

/**
 * The student this browser orders as. There is no authentication (README §3, D10): the API takes a studentId, so each
 * browser keeps its own random id, and two people testing on two machines are two students (one order per day each, R11).
 */
@Injectable({ providedIn: 'root' })
export class StudentIdentity {
  private static readonly key = 'campus-canteen.student-id';
  readonly id: string = StudentIdentity.load();

  private static load(): string {
    try {
      const stored = localStorage.getItem(StudentIdentity.key);
      if (stored) return stored;
      const created = crypto.randomUUID();
      localStorage.setItem(StudentIdentity.key, created);
      return created;
    } catch {
      return crypto.randomUUID();
    }
  }
}
