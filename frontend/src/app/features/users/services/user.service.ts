import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { User, UserFilters } from '../models/user.model';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/users`;

  getAll({ name, lastName, nickname }: UserFilters = {}): Observable<User[]> {
    let params = new HttpParams();
    if (name) params = params.set('name', name);
    if (lastName) params = params.set('lastName', lastName);
    if (nickname) params = params.set('nickname', nickname);
    return this.http.get<User[]>(this.url, { params });
  }
}
