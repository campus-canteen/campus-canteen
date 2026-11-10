import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CanteenSettings } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class CanteenApiService {
  private readonly http = inject(HttpClient);

  /** The canteen's time zone, cutoff, today and whether today is closed (D31). */
  getSettings(): Observable<CanteenSettings> {
    return this.http.get<CanteenSettings>('/api/v1/canteen/settings');
  }
}
