import {
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import { of, throwError } from 'rxjs';
import { AppComponent } from '../../src/app/app.component';
import { appConfig } from '../../src/app/app.config';
import { authInterceptor } from '../../src/app/core/interceptors/auth.interceptor';
import { errorInterceptor } from '../../src/app/core/interceptors/error.interceptor';
import { fixtures } from './fixtures';

// Esta entrada se compila solo mediante el comando de QA explícito. Nunca reenvía HTTP.
const fixtureInterceptor: HttpInterceptorFn = (request) => {
  const path = new URL(request.url).pathname;
  console.info(`[QA119 fixture, sin backend] ${request.method} ${path}`);
  if (request.method === 'GET' && path === '/api/v1/skills') {
    return of(new HttpResponse({ body: [] }));
  }
  if (request.method === 'GET' && path === '/api/v1/tournaments') {
    const name = request.params.get('name')?.toLowerCase() ?? '';
    const status = request.params.get('status');
    return of(
      new HttpResponse({
        body: fixtures.filter(
          (item) => item.name.toLowerCase().includes(name) && (!status || item.status === status),
        ),
      }),
    );
  }
  if (request.method === 'GET' && /^\/api\/v1\/tournaments\/\d+$/.test(path)) {
    const tournament = fixtures.find((item) => item.id === Number(path.split('/').pop()));
    if (tournament) return of(new HttpResponse({ body: tournament }));
  }
  if (path === '/api/v1/sessions' && request.method === 'POST') {
    return of(
      new HttpResponse({
        body: {
          token: 'qa119-fixture-only',
          user: { id: 999, nickname: 'QA119Fixture', role: 'Player' },
        },
      }),
    );
  }
  if (path === '/api/v1/sessions' && request.method === 'DELETE') {
    return of(new HttpResponse({ status: 204 }));
  }
  return throwError(
    () =>
      new HttpErrorResponse({
        status: 404,
        error: { message: 'Solicitud fuera del alcance del fixture frontend.', details: [] },
      }),
  );
};

bootstrapApplication(AppComponent, {
  providers: [
    ...appConfig.providers,
    provideHttpClient(withInterceptors([authInterceptor, errorInterceptor, fixtureInterceptor])),
  ],
}).catch((error) => console.error(error));
