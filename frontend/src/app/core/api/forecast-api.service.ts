import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DemandForecast } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class ForecastApiService {
  private readonly http = inject(HttpClient);

  /** The brief's question: total portions for each of the next `days` working days (1..10, the brief's 5 by default). */
  getForecast(days = 5): Observable<DemandForecast> {
    return this.http.get<DemandForecast>('/api/v1/menu/forecast', {
      params: new HttpParams().set('days', days)
    });
  }
}
