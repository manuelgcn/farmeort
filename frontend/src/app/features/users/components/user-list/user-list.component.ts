import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { roleNames } from '../../../../core/models/session.model';
import { User, UserFilters } from '../../models/user.model';

@Component({
  selector: 'app-user-list',
  imports: [FormsModule],
  templateUrl: './user-list.component.html',
})
export class UserListComponent {
  protected readonly roleNames = roleNames;
  protected readonly users: User[] = [];
  protected filters: UserFilters = {};

  protected clearFilters(): void {
    this.filters = {};
  }
}
