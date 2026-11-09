import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, map, of, Subject, switchMap } from 'rxjs';
import { roleNames } from '../../../../core/models/session.model';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { User, UserFilters } from '../../models/user.model';
import { UserService } from '../../services/user.service';

type SearchResult = { kind: 'loading' | 'error' } | { kind: 'ready'; users: User[] };

@Component({
  selector: 'app-user-list',
  imports: [FormsModule, RouterLink],
  templateUrl: './user-list.component.html',
})
export class UserListComponent implements OnInit {
  private readonly service = inject(UserService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly searches = new Subject<UserFilters>();
  private appliedFilters: UserFilters = {};

  protected readonly currentUser = inject(AuthService).user;
  protected readonly roleNames = roleNames;
  protected readonly result = signal<SearchResult>({ kind: 'loading' });
  protected readonly deletingId = signal<number | null>(null);
  protected filters: UserFilters = {};

  ngOnInit(): void {
    this.searches
      .pipe(
        switchMap((filters) =>
          this.service.getAll(filters).pipe(
            map((users): SearchResult => ({ kind: 'ready', users })),
            catchError(() => of<SearchResult>({ kind: 'error' })),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.result.set(result));

    this.search();
  }

  protected search(): void {
    if (this.deletingId() !== null) return;
    this.appliedFilters = { ...this.filters };
    this.load();
  }

  protected clearFilters(): void {
    if (this.deletingId() !== null) return;
    this.filters = {};
    this.search();
  }

  protected deleteUser(user: User): void {
    if (this.deletingId() !== null || user.id === this.currentUser()?.id) return;
    if (!confirm(`¿Eliminar a ${user.name} ${user.lastName} (${user.nickname})?`)) return;

    this.errors.clear();
    this.deletingId.set(user.id);
    this.service
      .delete(user.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deletingId.set(null);
          this.load();
        },
        error: () => this.deletingId.set(null),
      });
  }

  private load(): void {
    this.errors.clear();
    this.result.set({ kind: 'loading' });
    this.searches.next(this.appliedFilters);
  }
}
