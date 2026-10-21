import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Role } from '../models/session.model';
import { AuthService } from '../services/auth.service';

// roleGuard() exige sesión; roleGuard('Administrator', ...) exige además uno de esos roles.
export function roleGuard(...roles: Role[]): CanActivateFn {
  return () => {
    const user = inject(AuthService).user();
    const router = inject(Router);
    if (!user) {
      return router.createUrlTree(['/login']);
    }
    return roles.length === 0 || roles.includes(user.role) ? true : router.createUrlTree(['/']);
  };
}

// Login y registro solo sin sesión: otro login pisaría el token y la sesión anterior quedaría viva.
export const anonymousGuard: CanActivateFn = () =>
  inject(AuthService).user() ? inject(Router).createUrlTree(['/']) : true;
