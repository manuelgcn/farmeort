import {
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { PlayerSkillService } from '../../../my-skills/services/player-skill.service';
import { Skill } from '../../../skills/models/skill.model';
import { SkillService } from '../../../skills/services/skill.service';
import { BattleDetail, battleStatusNames } from '../../models/battle.model';
import { BattleService } from '../../services/battle.service';

const turnsPerPlayer = 4;

interface SkillOption {
  id: number;
  label: string;
  mandatory: boolean;
}

@Component({
  selector: 'app-battle-cast',
  imports: [FormsModule],
  templateUrl: './battle-cast.component.html',
})
export class BattleCastComponent implements OnInit {
  private readonly service = inject(BattleService);
  private readonly playerSkills = inject(PlayerSkillService);
  private readonly skills = inject(SkillService);
  private readonly errors = inject(ErrorService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  readonly battle = input.required<BattleDetail>();
  readonly mandatorySkillIds = input<number[]>([]);
  readonly updated = output<string>();

  protected skillId = '';
  protected readonly repertoire = signal<number[]>([]);
  protected readonly catalog = signal<Skill[]>([]);
  protected readonly loadingSkills = signal(true);
  protected readonly skillsFailed = signal(false);
  protected readonly casting = signal(false);

  // Misma regla que Battle.Cast: sin repetir las propias y, si quedan tantas obligatorias
  // pendientes como turnos propios, solo obligatorias.
  protected readonly pendingMandatory = computed(() => {
    const used = this.usedSkillIds();
    return this.mandatorySkillIds().filter((id) => !used.includes(id));
  });
  protected readonly turnsLeft = computed(() => turnsPerPlayer - this.usedSkillIds().length);
  protected readonly onlyMandatory = computed(
    () => this.pendingMandatory().length >= this.turnsLeft(),
  );
  protected readonly options = computed<SkillOption[]>(() => {
    const used = this.usedSkillIds();
    const mandatory = this.mandatorySkillIds();
    const allowed = this.onlyMandatory() ? this.pendingMandatory() : this.repertoire();
    return allowed
      .filter((id) => this.repertoire().includes(id) && !used.includes(id))
      .map((id) => ({ id, label: this.skillLabel(id), mandatory: mandatory.includes(id) }));
  });
  protected readonly isMyTurn = computed(
    () => this.battle().currentPlayerId === this.auth.user()?.id,
  );
  private readonly usedSkillIds = computed(() => {
    const me = this.auth.user()?.id;
    return this.battle()
      .turns.filter((turn) => turn.playerId === me)
      .map((turn) => turn.skill.id);
  });

  ngOnInit(): void {
    this.loadSkills();
  }

  loadSkills(): void {
    this.loadingSkills.set(true);
    this.skillsFailed.set(false);
    // Sin limpiar, un reintento exitoso deja visible el rechazo anterior.
    this.errors.clear();
    forkJoin({ repertoire: this.playerSkills.getAll(), catalog: this.skills.getAll() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ repertoire, catalog }) => {
          this.repertoire.set(repertoire.map((declaration) => declaration.skillId));
          this.catalog.set(catalog);
          this.loadingSkills.set(false);
        },
        error: () => {
          this.skillsFailed.set(true);
          this.loadingSkills.set(false);
        },
      });
  }

  protected cast(): void {
    const skillId = Number(this.skillId);
    if (!skillId || this.casting()) return;
    const battle = this.battle();

    this.errors.clear();
    this.casting.set(true);
    this.service
      .cast(battle.id, skillId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          const next = battle.participants.find((p) => p.playerId === result.nextPlayerId);
          this.skillId = '';
          this.casting.set(false);
          this.updated.emit(
            `Turno ${result.turnNumber} registrado: lanzaste ${this.skillLabel(result.skillId)}. ` +
              `La batalla está ${battleStatusNames[result.battleStatus]}` +
              (next ? ` y le toca a ${next.nickname}.` : ' y espera el fallo del Organizador.'),
          );
        },
        error: () => this.casting.set(false),
      });
  }

  private skillLabel(id: number): string {
    const skill = this.catalog().find((item) => item.id === id);
    return skill ? `${skill.name} (${skill.code})` : `Skill #${id}`;
  }
}
