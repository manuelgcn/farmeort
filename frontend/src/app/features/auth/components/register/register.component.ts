import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ErrorService } from '../../../../core/services/error.service';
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

  protected readonly namePattern = /\S/;
  protected readonly nicknamePattern = /^[\p{L}\p{Nd}]{3,20}$/u;
  // Como PasswordPolicy: los espacios no cuentan como símbolo y no se recorta el texto.
  protected readonly passwordPattern =
    /^(?=[\s\S]*\p{Lu})(?=[\s\S]*\p{Ll})(?=[\s\S]*\p{Nd})(?=[\s\S]*[\p{P}\p{S}])[\s\S]{15,25}$/u;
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
    if (!/^\d{4}-\d{2}-\d{2}$/.test(this.player.birthDate)) return false;
    const [year, month, day] = this.player.birthDate.split('-').map(Number);
    const birth = new Date(year, month - 1, day);
    birth.setFullYear(year); // El constructor de Date interpreta 0..99 como 1900..1999.
    if (
      year < 1 ||
      this.player.birthDate === '0001-01-01' ||
      birth.getFullYear() !== year ||
      birth.getMonth() !== month - 1 ||
      birth.getDate() !== day
    )
      return false;
    // AddYears(13) de .NET ajusta el 29/2 al 28/2 si el aniversario no es bisiesto.
    const anniversaryYear = year + 13;
    const anniversaryDay = Math.min(day, new Date(anniversaryYear, month, 0).getDate());
    const anniversary = new Date(anniversaryYear, month - 1, anniversaryDay);
    anniversary.setFullYear(anniversaryYear);
    const today = new Date();
    return anniversary <= new Date(today.getFullYear(), today.getMonth(), today.getDate());
  }

  submit(form: NgForm): void {
    if (this.saving() || this.registered()) return;
    if (form.invalid || !this.validBirthDate()) {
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
