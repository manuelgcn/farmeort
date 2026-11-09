import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, EMPTY, switchMap } from 'rxjs';
import { Role, roleNames } from '../../../../core/models/session.model';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import {
  userNamePattern,
  userNicknamePattern,
  validUserBirthDate,
  validUserPassword,
} from '../../../../shared/utils/user-validation';
import { UpdateUserRequest } from '../../models/user.model';
import { UserService } from '../../services/user.service';

@Component({
  selector: 'app-user-form',
  imports: [FormsModule, RouterLink],
  templateUrl: './user-form.component.html',
})
export class UserFormComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(UserService);
  private readonly auth = inject(AuthService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);
  private targetId: number | null = null;

  protected readonly editing = this.route.snapshot.paramMap.has('id');
  protected readonly loading = signal(this.editing);
  protected readonly saving = signal(false);
  protected readonly loadError = signal('');
  protected readonly roles = Object.entries(roleNames);
  protected readonly namePattern = userNamePattern;
  protected readonly nicknamePattern = userNicknamePattern;
  protected readonly validBirthDate = validUserBirthDate;
  protected draft = {
    name: '',
    lastName: '',
    email: '',
    nickname: '',
    birthDate: '',
    role: '' as Role | '',
    password: '',
  };

  ngOnInit(): void {
    if (!this.editing) return;

    this.route.paramMap
      .pipe(
        switchMap((params) => {
          this.targetId = null;
          this.draft.password = '';
          this.loadError.set('');
          const id = parsePositiveId(params.get('id') ?? '');
          if (id === null) return this.blockEdit('El ID del usuario no es válido.');
          if (id === this.auth.user()?.id)
            return this.blockEdit('No podés editar tu propia cuenta.');
          this.loading.set(true);
          return this.service
            .getById(id)
            .pipe(catchError(() => this.blockEdit('No se pudieron cargar los datos del usuario.')));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((user) => {
        const { id, name, lastName, email, nickname, birthDate, role } = user;
        this.targetId = id;
        this.draft = {
          name,
          lastName,
          email,
          nickname,
          birthDate: birthDate.slice(0, 10),
          role,
          password: '',
        };
        this.loading.set(false);
      });
  }

  protected validPassword(): boolean {
    return (this.editing && this.draft.password === '') || validUserPassword(this.draft.password);
  }

  protected submit(form: NgForm): void {
    if (this.loading() || this.saving() || this.loadError()) return;
    const id = this.targetId;
    if (this.editing && (id === null || id === this.auth.user()?.id)) return;
    const { role, password, ...fields } = this.draft;
    if (
      form.invalid ||
      !role ||
      !Object.hasOwn(roleNames, role) ||
      !this.validBirthDate(fields.birthDate) ||
      !this.validPassword()
    ) {
      form.control.markAllAsTouched();
      return;
    }

    const request: UpdateUserRequest = { ...fields, role };
    this.errors.clear();
    this.saving.set(true);
    const save =
      id === null
        ? this.service.create({ ...request, password })
        : this.service.update(id, password === '' ? request : { ...request, password });
    save.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.draft.password = '';
        void this.router.navigate(['/users']).then(() => this.saving.set(false));
      },
      error: () => this.saving.set(false),
    });
  }

  private blockEdit(message: string): typeof EMPTY {
    this.loadError.set(message);
    this.loading.set(false);
    return EMPTY;
  }
}
