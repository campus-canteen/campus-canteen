import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Favourites, Guid } from '../models/api.models';

/** The signed-in student's starred dishes (R43): a star holds nothing, the menu only shows them first. */
@Injectable({ providedIn: 'root' })
export class FavouritesApiService {
  private readonly http = inject(HttpClient);

  /** The starred dishes, newest first (route 61). */
  getMine(): Observable<Favourites> {
    return this.http.get<Favourites>('/api/v1/me/favourites');
  }

  /** Stars a dish (route 62); starring it again changes nothing. */
  star(menuItemId: Guid): Observable<void> {
    return this.http.put<void>(`/api/v1/me/favourites/${menuItemId}`, null);
  }

  /** Unstars a dish (route 63); a dish not starred is no error. */
  unstar(menuItemId: Guid): Observable<void> {
    return this.http.delete<void>(`/api/v1/me/favourites/${menuItemId}`);
  }
}
