import { Component, inject } from '@angular/core';
import { AuthService } from '../../../../core/services/auth.service';

// Portada provisoria: el indicador de turno (OD2-130) la reemplaza para el Jugador.
@Component({
  selector: 'app-home',
  template: `
    @if (auth.user(); as user) {
      <h1 class="h3">Hola, {{ user.nickname }}</h1>
    } @else {
      <h1 class="h3">Bienvenido a FarmeORT</h1>
    }
  `,
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);
}
