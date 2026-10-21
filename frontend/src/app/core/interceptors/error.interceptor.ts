import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../services/auth.service';
import { ErrorService } from '../services/error.service';

// Muestra `message` y `details` de todo rechazo; ante un 401 la sesión ya no vale y manda al login.
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const errors = inject(ErrorService);
  const router = inject(Router);

  return next(request).pipe(
    catchError((response: HttpErrorResponse) => {
      if (response.status === 401 && !isLogin(request)) {
        auth.clear();
        // Se muestra después de navegar, porque navegar limpia el error.
        router.navigateByUrl('/login').then(() => errors.show(response));
      } else {
        errors.show(response);
      }
      return throwError(() => response);
    }),
  );
};

// En el login, un 401 son credenciales inválidas: se muestra el mensaje sin redirigir.
function isLogin(request: HttpRequest<unknown>): boolean {
  return request.method === 'POST' && request.url === `${environment.apiUrl}/sessions`;
}
