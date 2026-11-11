import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ErrorService } from '../../../../core/services/error.service';
import {
  userNamePattern,
  userNicknamePattern,
  validUserBirthDate,
  validUserPassword,
} from '../../../../shared/utils/user-validation';
import { RegisterPlayerRequest } from '../../models/player.model';
import { PlayerService } from '../../services/player.service';

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink],
  templateUrl: './register.component.html',
})
export class RegisterComponent {
  private readonly players = inject(PlayerService);
  private readonly errors = inject(ErrorService);

  protected readonly namePattern = userNamePattern;
  protected readonly nicknamePattern = userNicknamePattern;
  protected readonly validPassword = validUserPassword;
  player: RegisterPlayerRequest = {
    name: '',
    lastName: '',
    email: '',
    nickname: '',
    password: '',
    birthDate: '',
  };
  readonly saving = signal(false);
  readonly registered = signal(false);

  validBirthDate(): boolean {
    return validUserBirthDate(this.player.birthDate);
  }

  submit(form: NgForm): void {
    if (this.saving() || this.registered()) return;
    if (form.invalid || !this.validBirthDate() || !this.validPassword(this.player.password)) {
      form.control.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.errors.clear();
    // El interceptor y el layout compartidos muestran message y details sin duplicarlos.
    this.players.register(this.player).subscribe({
      next: () => {
        this.player.password = '';
        this.registered.set(true);
        this.saving.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
