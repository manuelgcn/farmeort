import { Component, input, output } from '@angular/core';
import { ApiError } from '../../../core/models/api-error.model';

@Component({
  selector: 'app-error-alert',
  templateUrl: './error-alert.component.html',
})
export class ErrorAlertComponent {
  readonly error = input.required<ApiError>();
  readonly closed = output();
}
