import { Component, inject } from '@angular/core';
import { AuthService } from '../../../../core/services/auth.service';

// Portada provisoria: el indicador de turno (OD2-130) la reemplaza para el Jugador.
@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);
}
