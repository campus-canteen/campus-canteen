import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { IsoDate, StudentSpending } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class SpendingApiService {
  private readonly http = inject(HttpClient);

  /** Route 55 (UC-40, R38): the signed-in student's own (D42), both dates canteen-local and included. */
  getMySpending(from: IsoDate, to: IsoDate): Observable<StudentSpending> {
    return this.http.get<StudentSpending>('/api/v1/me/spending', {
      params: new HttpParams().set('from', from).set('to', to)
    });
  }
}
