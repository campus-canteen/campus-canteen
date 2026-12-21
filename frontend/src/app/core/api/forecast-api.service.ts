import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, catchError, from, map, switchMap, throwError } from 'rxjs';
import { DemandForecast, ForecastAccuracy, ForecastBacktest, IsoDate } from '../models/api.models';
import { attachmentName, csvFileName } from '../export/csv';
import { withProblemFromBlob } from './api-error';

/** A file the API sends for download: the name it gives in `Content-Disposition` and the bytes as they came. */
export interface DownloadedFile {
  fileName: string;
  blob: Blob;
}

@Injectable({ providedIn: 'root' })
export class ForecastApiService {
  private readonly http = inject(HttpClient);

  /** The brief's question: total portions for each of the next `days` working days (1..10, the brief's 5 by default). */
  getForecast(days = 5): Observable<DemandForecast> {
    return this.http.get<DemandForecast>('/api/v1/menu/forecast', {
      params: new HttpParams().set('days', days)
    });
  }

  /**
   * How accurate the forecast has been (route 31, D52): the last `days` finished working days with orders (5..20, the
   * API's 10 by default), each forecast one working day ahead.
   */
  getAccuracy(days = 10): Observable<ForecastAccuracy> {
    return this.http.get<ForecastAccuracy>('/api/v1/menu/forecast/accuracy', {
      params: new HttpParams().set('days', days)
    });
  }

  /**
   * The forecasters compared over the last `weeks` calendar weeks (route 69, D73; 1..20, the API's 6 by default): each
   * candidate's error by week and overall, the served one first.
   */
  getBacktest(weeks = 6): Observable<ForecastBacktest> {
    return this.http.get<ForecastBacktest>('/api/v1/menu/forecast/backtest', {
      params: new HttpParams().set('weeks', weeks)
    });
  }

  /**
   * The forecast log of the canteen-local days `from`..`to` as the API's CSV (README §10.8, route 29; administrator
   * only). The bytes are kept as the API sent them (its byte-order mark included). A refusal arrives as a blob too, so it
   * is read back into the problem details first, for `problemMessage` to find its code.
   */
  getLog(fromDate: IsoDate, toDate: IsoDate): Observable<DownloadedFile> {
    return this.http.get('/api/v1/forecast/logs', {
      params: new HttpParams().set('from', fromDate).set('to', toDate),
      observe: 'response',
      responseType: 'blob'
    }).pipe(
      map(response => ({
        fileName: attachmentName(response.headers.get('Content-Disposition')) ?? csvFileName('forecast-log', fromDate, toDate),
        blob: response.body ?? new Blob([], { type: 'text/csv' })
      })),
      catchError((error: unknown) => from(withProblemFromBlob(error)).pipe(switchMap(problem => throwError(() => problem))))
    );
  }
}
