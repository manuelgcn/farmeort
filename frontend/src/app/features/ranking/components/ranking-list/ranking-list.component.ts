import { Component } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { TournamentSummary } from '../../../tournaments/models/tournament.model';

@Component({
  selector: 'app-ranking-list',
  imports: [FormsModule],
  templateUrl: './ranking-list.component.html',
})
export class RankingListComponent {
  protected readonly maximumTop = 2147483647;
  protected readonly tournaments: TournamentSummary[] = [];
  protected draft = { top: 10 as number | null, tournamentId: null as number | null };

  protected validTop(): boolean {
    const top = this.draft.top;
    return top !== null && Number.isInteger(top) && top >= 1 && top <= this.maximumTop;
  }

  protected search(form: NgForm): void {
    if (form.invalid || !this.validTop()) form.control.markAllAsTouched();
  }

  protected clearFilters(form: NgForm): void {
    this.draft = { top: 10, tournamentId: null };
    form.resetForm(this.draft);
  }
}
