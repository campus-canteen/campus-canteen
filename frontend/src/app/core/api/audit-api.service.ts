import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, catchError, from, map, switchMap, throwError } from 'rxjs';
import { AuditLogPage, IsoDate } from '../models/api.models';
import { attachmentName, csvFileName } from '../export/csv';
import { withProblemFromBlob } from './api-error';
import { DownloadedFile } from './forecast-api.service';

/** The audit log (R45, D78): what staff did, for the administrator. */
@Injectable({ providedIn: 'root' })
export class AuditApiService {
  private readonly http = inject(HttpClient);

  /** One page of the canteen-local days `from`..`to`, newest first (route 67). */
  getLog(fromDate: IsoDate, toDate: IsoDate, page: number): Observable<AuditLogPage> {
    return this.http.get<AuditLogPage>('/api/v1/audit', {
      params: new HttpParams().set('from', fromDate).set('to', toDate).set('page', page)
    });
  }

  /**
   * The whole period as the API's CSV (route 68), the bytes as sent. A refusal arrives as a blob too, so it is read back
   * into the problem details first, for `problemMessage` to find its code.
   */
  export(fromDate: IsoDate, toDate: IsoDate): Observable<DownloadedFile> {
    return this.http.get('/api/v1/audit/export', {
      params: new HttpParams().set('from', fromDate).set('to', toDate),
      observe: 'response',
      responseType: 'blob'
    }).pipe(
      map(response => ({
        fileName: attachmentName(response.headers.get('Content-Disposition')) ?? csvFileName('audit-log', fromDate, toDate),
        blob: response.body ?? new Blob([], { type: 'text/csv' })
      })),
      catchError((error: unknown) => from(withProblemFromBlob(error)).pipe(switchMap(problem => throwError(() => problem))))
    );
  }
}
