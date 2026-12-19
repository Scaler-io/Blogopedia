import { ChangeDetectionStrategy, Component, computed, forwardRef, input, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { PolicyCatalog } from '../../../core/model/config.model';
import { AuthPolicyMode, AuthPolicySelection, buildPolicyName, parsePolicyName } from '../../helpers/policy-name';

const MODES: readonly { mode: AuthPolicyMode; label: string }[] = [
  { mode: 'inherit', label: 'No policy' },
  { mode: 'anonymous', label: 'Anonymous' },
  { mode: 'default', label: 'Any signed-in user' },
  { mode: 'custom', label: 'Tenant and permissions' },
];

/**
 * Form control for a route authorization policy name. Writes `null`, `anonymous`, `default`,
 * or `tenant:<tenant>|perm:<permission>` exactly as Gateway parses it.
 */
@Component({
  selector: 'admin-auth-policy-builder',
  standalone: false,
  templateUrl: './auth-policy-builder.component.html',
  styleUrl: './auth-policy-builder.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => AuthPolicyBuilderComponent), multi: true }],
})
export class AuthPolicyBuilderComponent implements ControlValueAccessor {
  readonly policies = input<PolicyCatalog | null>(null);
  readonly label = input('Authorization');

  protected readonly modes = MODES;
  protected readonly selection = signal<AuthPolicySelection>(parsePolicyName(null));
  protected readonly disabled = signal(false);
  protected readonly policyName = computed(() => buildPolicyName(this.selection()));
  protected readonly permissionOptions = computed(() => {
    const catalog = this.policies();
    if (!catalog) {
      return [];
    }
    const tenant = this.selection().tenant;
    if (tenant === 'admin') {
      return catalog.adminPermissions;
    }
    if (tenant === 'user') {
      return catalog.userPermissions;
    }
    return [...new Set([...catalog.adminPermissions, ...catalog.userPermissions])].sort();
  });

  private onChange: (value: string | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: string | null): void {
    this.selection.set(parsePolicyName(value));
  }

  registerOnChange(fn: (value: string | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
  }

  protected setMode(mode: AuthPolicyMode): void {
    this.update({ ...this.selection(), mode });
  }

  protected setTenant(tenant: string | null): void {
    const allowed = new Set(tenant === 'admin' ? this.policies()?.adminPermissions : tenant === 'user' ? this.policies()?.userPermissions : null);
    const permissions = tenant ? this.selection().permissions.filter(permission => allowed.has(permission)) : this.selection().permissions;
    this.update({ ...this.selection(), tenant, permissions });
  }

  protected setPermissions(permissions: string[]): void {
    this.update({ ...this.selection(), permissions });
  }

  private update(selection: AuthPolicySelection): void {
    this.selection.set(selection);
    this.onChange(buildPolicyName(selection));
    this.onTouched();
  }
}
