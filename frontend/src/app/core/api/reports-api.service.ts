import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DailyReport, IsoDate } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class ReportsApiService {
  private readonly http = inject(HttpClient);

  getDaily(date: IsoDate): Observable<DailyReport> {
    return this.http.get<DailyReport>('/api/v1/reports/daily', {
      params: new HttpParams().set('date', date)
    });
  }
}
