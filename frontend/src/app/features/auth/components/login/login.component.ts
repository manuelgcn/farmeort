import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/services/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  templateUrl: './login.component.html',
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  email = '';
  password = '';
  readonly loading = signal(false);

  submit(form: NgForm): void {
    if (form.invalid || this.loading()) {
      form.control.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    // El rechazo lo muestra el interceptor de errores; acá solo se corta la carga.
    this.auth.login(this.email, this.password).subscribe({
      next: () => this.router.navigateByUrl('/'),
      error: () => this.loading.set(false),
    });
  }
}
