import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Guid, IsoDate, Waitlist } from '../models/api.models';

/** The signed-in student's waitlists for sold-out dishes (D70, R41): nothing is reserved, the student is told. */
@Injectable({ providedIn: 'root' })
export class WaitlistApiService {
  private readonly http = inject(HttpClient);

  /** The dishes the student waits for on `date` (route 58). */
  getMine(date: IsoDate): Observable<Waitlist> {
    return this.http.get<Waitlist>('/api/v1/me/waitlist', { params: { date } });
  }

  /** Waits for a sold-out dish of an open day (route 59); joining again changes nothing. */
  join(menuDate: IsoDate, menuItemId: Guid): Observable<void> {
    return this.http.put<void>('/api/v1/me/waitlist', { menuDate, menuItemId });
  }

  /** Stops waiting (route 60); not waiting is no error. */
  leave(date: IsoDate, menuItemId: Guid): Observable<void> {
    return this.http.delete<void>('/api/v1/me/waitlist', { params: { date, menuItemId } });
  }
}
