import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ApiDetail, ApiRequest } from '../../../core/model/api.model';
import { emptyToNull } from '../../../shared/helpers/json';

export interface ApiFormDialogData {
  api: ApiDetail | null;
}

const SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;

/** Create or edit the API record. Routes and clusters are edited on the detail screen. */
@Component({
  selector: 'admin-api-form-dialog',
  standalone: false,
  templateUrl: './api-form-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApiFormDialogComponent {
  private readonly dialogRef = inject(MatDialogRef<ApiFormDialogComponent, ApiRequest>);
  protected readonly data = inject<ApiFormDialogData>(MAT_DIALOG_DATA);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: [this.data.api?.name ?? '', [Validators.required, Validators.maxLength(200)]],
    slug: [this.data.api?.slug ?? '', [Validators.required, Validators.maxLength(100), Validators.pattern(SLUG_PATTERN)]],
    description: [this.data.api?.description ?? ''],
    openApiUrl: [this.data.api?.openApiUrl ?? ''],
    basePath: [this.data.api?.basePath ?? ''],
    subscriptionRequired: [this.data.api?.subscriptionRequired ?? true],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.dialogRef.close({
      name: value.name.trim(),
      slug: value.slug.trim(),
      description: emptyToNull(value.description),
      openApiUrl: emptyToNull(value.openApiUrl),
      basePath: emptyToNull(value.basePath),
      subscriptionRequired: value.subscriptionRequired,
    });
  }
}
