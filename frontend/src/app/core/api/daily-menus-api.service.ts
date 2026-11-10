import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DailyMenu, DailyMenusResponse, IsoDate, PublishDailyMenuRequest } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class DailyMenusApiService {
  private readonly http = inject(HttpClient);

  getByDate(date: IsoDate): Observable<DailyMenu> {
    return this.http.get<DailyMenu>(`/api/v1/daily-menus/by-date/${date}`);
  }

  /** Menus with a date in [from, to], oldest first. */
  getRange(from: IsoDate, to: IsoDate): Observable<DailyMenusResponse> {
    return this.http.get<DailyMenusResponse>('/api/v1/daily-menus', { params: { from, to } });
  }

  publish(request: PublishDailyMenuRequest): Observable<DailyMenu> {
    return this.http.post<DailyMenu>('/api/v1/daily-menus', request);
  }
}
