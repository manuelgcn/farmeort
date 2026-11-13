import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PlayerTurnBattle } from '../../../battles/models/battle.model';

@Component({
  selector: 'app-player-turn-battles',
  imports: [RouterLink],
  templateUrl: './player-turn-battles.component.html',
})
export class PlayerTurnBattlesComponent {
  protected readonly battles = signal<PlayerTurnBattle[]>([]);
}
