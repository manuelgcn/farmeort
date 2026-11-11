import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ErrorService } from '../../../../core/services/error.service';
import { BattleDetail } from '../../models/battle.model';
import { BattleService } from '../../services/battle.service';

// Límites de la letra (1.9), contados sin los espacios del inicio y el final, como en Battle.Resolve.
const minimumCommentLength = 10;
const maximumCommentLength = 500;

@Component({
  selector: 'app-battle-verdict',
  imports: [FormsModule],
  templateUrl: './battle-verdict.component.html',
})
export class BattleVerdictComponent {
  private readonly service = inject(BattleService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly battle = input.required<BattleDetail>();
  readonly updated = output<string>();

  protected readonly minimum = minimumCommentLength;
  protected readonly maximum = maximumCommentLength;
  protected winnerId = '';
  protected comment = '';
  protected readonly submitted = signal(false);
  protected readonly resolving = signal(false);

  protected commentLength(): number {
    return this.comment.trim().length;
  }

  protected commentIsValid(): boolean {
    const length = this.commentLength();
    return length >= minimumCommentLength && length <= maximumCommentLength;
  }

  protected resolve(): void {
    this.submitted.set(true);
    if (!this.winnerId || !this.commentIsValid() || this.resolving()) return;
    const battle = this.battle();
    const winner = battle.participants.find((p) => p.playerId === Number(this.winnerId));
    const abandonment = battle.status === 'Pending' ? ' por abandono' : '';
    if (!confirm(`¿Fallar la batalla #${battle.id}${abandonment} a favor de ${winner?.nickname}?`))
      return;

    this.errors.clear();
    this.resolving.set(true);
    this.service
      .resolve(battle.id, Number(this.winnerId), this.comment.trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.resolving.set(false);
          const elos = result.participants
            .map((p) => `${p.nickname}: ${p.eloBefore} → ${p.eloAfter}`)
            .join(' · ');
          this.updated.emit(`Batalla fallada. Nuevo ELO — ${elos}.`);
        },
        error: () => this.resolving.set(false),
      });
  }
}
