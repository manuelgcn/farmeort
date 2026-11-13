import { Component, inject } from '@angular/core';
import { AuthService } from '../../../../core/services/auth.service';
import { PlayerTurnBattlesComponent } from '../player-turn-battles/player-turn-battles.component';

@Component({
  selector: 'app-home',
  imports: [PlayerTurnBattlesComponent],
  templateUrl: './home.component.html',
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);
}
