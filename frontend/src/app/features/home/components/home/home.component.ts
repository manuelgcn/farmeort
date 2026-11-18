import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Role, roleNames } from '../../../../core/models/session.model';
import { AuthService } from '../../../../core/services/auth.service';
import { PlayerTurnBattlesComponent } from '../player-turn-battles/player-turn-battles.component';

interface Shortcut {
  label: string;
  path: string;
  description: string;
}

// Lo primero que hace cada rol; el menú lateral sigue teniendo todas las pantallas.
const shortcuts: Record<Role, Shortcut[]> = {
  Player: [
    {
      label: 'Torneos',
      path: '/tournaments',
      description: 'Buscá un torneo Abierto e inscribite.',
    },
    {
      label: 'Mis skills',
      path: '/my-skills',
      description: 'Armá tu repertorio con las skills que te piden los torneos.',
    },
    {
      label: 'Batallas',
      path: '/battles',
      description: 'Seguí tus batallas y lanzá una skill cuando sea tu turno.',
    },
  ],
  Organizer: [
    {
      label: 'Torneos',
      path: '/tournaments',
      description: 'Definí skills obligatorias, generá rondas y finalizá tus torneos.',
    },
    {
      label: 'Batallas',
      path: '/battles',
      description: 'Fallá las batallas de tus torneos que esperan veredicto.',
    },
    {
      label: 'Inscripciones',
      path: '/registrations',
      description: 'Consultá quiénes se inscribieron en tus torneos.',
    },
  ],
  Administrator: [
    {
      label: 'Torneos',
      path: '/tournaments',
      description: 'Creá, editá y cancelá torneos.',
    },
    {
      label: 'Usuarios',
      path: '/users',
      description: 'Gestioná las cuentas y sus roles.',
    },
    {
      label: 'Reglas de ELO',
      path: '/elo-rules',
      description: 'Definí el factor K con el que se calcula el ELO.',
    },
    {
      label: 'Auditoría',
      path: '/audit-logs',
      description: 'Revisá quién cambió skills y torneos, y cuándo.',
    },
  ],
};

@Component({
  selector: 'app-home',
  imports: [RouterLink, PlayerTurnBattlesComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.css',
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);
  protected readonly roleNames = roleNames;
  protected readonly shortcuts = shortcuts;
}
