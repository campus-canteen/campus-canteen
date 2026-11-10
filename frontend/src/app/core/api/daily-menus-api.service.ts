import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DailyMenu, IsoDate } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class DailyMenusApiService {
  private readonly http = inject(HttpClient);

  getByDate(date: IsoDate): Observable<DailyMenu> {
    return this.http.get<DailyMenu>(`/api/v1/daily-menus/by-date/${date}`);
  }
}
