import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatTabChangeEvent } from '@angular/material/tabs';
import { Actions, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { GatewayPermission } from '../../../core/auth/permissions.constants';
import { StringMap } from '../../../core/model/common.model';
import { ConfigValidationResult, PolicyCatalog } from '../../../core/model/config.model';
import {
  HTTP_METHODS,
  RouteHeaderMatch,
  RouteQueryParameterMatch,
  RouteRequest,
  RouteResponse,
} from '../../../core/model/route.model';
import { CONFIG_SERVICE_TOKEN } from '../../../core/services/interface/config-service.interface';
import { toErrorMessage } from '../../../shared/helpers/api-error';
import {
  emptyToNull,
  formatJson,
  linesToMap,
  mapToLines,
  parseJsonArray,
  parseJsonObject,
  splitList,
} from '../../../shared/helpers/json';
import {
  HEADER_TRANSFORM_KINDS,
  HeaderTransformKind,
  HeaderTransformRow,
  joinTransforms,
  splitTransforms,
} from '../../../shared/helpers/transforms';
import { clearApisError, saveRoute, saveRouteSuccess } from '../../../state/apis/apis.action';
import { selectApisError, selectApisSaving } from '../../../state/apis/apis.selector';
import { selectHasPermission } from '../../../state/auth/auth.selector';

export interface RouteEditorData {
  apiId: string;
  route: RouteResponse | null;
  clusterIds: string[];
  policies: PolicyCatalog | null;
}

type TimeoutMode = 'none' | 'policy' | 'value';

const CONFIG_ID_PATTERN = /^[A-Za-z0-9._-]+$/;
const TIMESPAN_PATTERN = /^(\d+\.)?\d{1,2}:\d{2}:\d{2}(\.\d+)?$/;
const ADVANCED_TAB_INDEX = 3;

type HeaderRowGroup = FormGroup<{
  kind: FormControl<HeaderTransformKind>;
  name: FormControl<string>;
  value: FormControl<string>;
}>;

/** Side sheet for one route: every YARP route field, with an advanced JSON tab for anything else. */
@Component({
  selector: 'admin-route-editor',
  standalone: false,
  templateUrl: './route-editor.component.html',
  styleUrl: './route-editor.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RouteEditorComponent implements OnInit {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly store = inject(Store);
  private readonly actions$ = inject(Actions);
  private readonly configService = inject(CONFIG_SERVICE_TOKEN);
  private readonly dialogRef = inject(MatDialogRef<RouteEditorComponent>);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly data = inject<RouteEditorData>(MAT_DIALOG_DATA);
  protected readonly methods = HTTP_METHODS;
  protected readonly headerKinds = HEADER_TRANSFORM_KINDS;
  protected readonly isSaving = this.store.selectSignal(selectApisSaving);
  protected readonly serverError = this.store.selectSignal(selectApisError);
  protected readonly canManage = this.store.selectSignal(selectHasPermission(GatewayPermission.ApiManage));
  protected readonly formError = signal<string | null>(null);
  protected readonly validation = signal<ConfigValidationResult | null>(null);
  protected readonly isValidating = signal(false);
  protected readonly onAdvancedTab = signal(false);

  private readonly initial = this.data.route;
  private readonly split = splitTransforms(this.initial?.transforms);

  protected readonly form = this.fb.group({
    routeId: [this.initial?.routeId ?? '', [Validators.required, Validators.maxLength(200), Validators.pattern(CONFIG_ID_PATTERN)]],
    clusterId: [this.initial?.clusterId ?? this.data.clusterIds[0] ?? '', Validators.required],
    order: [this.initial?.order ?? (null as number | null)],
    enabled: [this.initial?.enabled ?? true],
    path: [this.initial?.match.path ?? ''],
    methods: [this.initial?.match.methods ?? ([] as string[])],
    hosts: [(this.initial?.match.hosts ?? []).join(', ')],
    headerMatches: [formatJson(this.initial?.match.headers)],
    queryMatches: [formatJson(this.initial?.match.queryParameters)],
    authorizationPolicy: [this.initial?.authorizationPolicy ?? (null as string | null)],
    corsPolicy: [this.initial?.corsPolicy ?? ''],
    rateLimiterPolicy: [this.initial?.rateLimiterPolicy ?? ''],
    timeoutMode: [(this.initial?.timeout ? 'value' : this.initial?.timeoutPolicy ? 'policy' : 'none') as TimeoutMode],
    timeoutPolicy: [this.initial?.timeoutPolicy ?? ''],
    timeout: [this.initial?.timeout ?? '', Validators.pattern(TIMESPAN_PATTERN)],
    outputCachePolicy: [this.initial?.outputCachePolicy ?? ''],
    maxRequestBodySize: [this.initial?.maxRequestBodySize ?? (null as number | null), Validators.min(-1)],
    headerTransforms: this.fb.array<HeaderRowGroup>(this.split.headers.map(row => this.headerRow(row))),
    otherTransforms: [formatJson(this.split.other.length ? this.split.other : null)],
    metadata: [mapToLines(this.initial?.metadata)],
  });

  protected readonly advancedJson = this.fb.control('');

  ngOnInit(): void {
    if (!this.canManage()) {
      this.form.disable();
      this.advancedJson.disable();
    }

    this.store.dispatch(clearApisError());
    this.actions$
      .pipe(ofType(saveRouteSuccess), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  protected get headerRows(): FormArray<HeaderRowGroup> {
    return this.form.controls.headerTransforms;
  }

  protected hasValue(kind: HeaderTransformKind): boolean {
    return HEADER_TRANSFORM_KINDS.find(item => item.kind === kind)?.hasValue ?? true;
  }

  protected addHeaderRow(): void {
    this.headerRows.push(this.headerRow({ kind: 'request-set', name: '', value: '' }));
  }

  protected removeHeaderRow(index: number): void {
    this.headerRows.removeAt(index);
  }

  protected onTabChange(event: MatTabChangeEvent): void {
    this.onAdvancedTab.set(event.index === ADVANCED_TAB_INDEX);
    if (event.index === ADVANCED_TAB_INDEX) {
      const built = this.buildRequest();
      if (built.ok) {
        this.advancedJson.setValue(formatJson(built.value));
      }
    }
  }

  protected save(): void {
    const built = this.onAdvancedTab() ? this.parseAdvanced() : this.buildRequest();
    if (!built.ok) {
      this.formError.set(built.error);
      return;
    }
    this.formError.set(null);
    this.store.dispatch(saveRoute({ apiId: this.data.apiId, id: this.initial?.id ?? null, request: built.value }));
  }

  protected validate(): void {
    const built = this.onAdvancedTab() ? this.parseAdvanced() : this.buildRequest();
    if (!built.ok) {
      this.formError.set(built.error);
      return;
    }
    this.formError.set(null);
    this.isValidating.set(true);
    this.configService.validate({ routes: [built.value], clusters: [] }).subscribe({
      next: result => {
        this.validation.set(result);
        this.isValidating.set(false);
      },
      error: error => {
        this.validation.set({ isValid: false, routeCount: 0, clusterCount: 0, errors: [toErrorMessage(error, 'Validation failed.')] });
        this.isValidating.set(false);
      },
    });
  }

  protected close(): void {
    this.dialogRef.close();
  }

  private headerRow(row: HeaderTransformRow): HeaderRowGroup {
    return this.fb.group({
      kind: [row.kind],
      name: [row.name, Validators.required],
      value: [row.value],
    });
  }

  private parseAdvanced(): { ok: true; value: RouteRequest } | { ok: false; error: string } {
    const parsed = parseJsonObject<RouteRequest>(this.advancedJson.value, 'Route JSON');
    if (!parsed.ok) {
      return parsed;
    }
    return parsed.value ? { ok: true, value: parsed.value } : { ok: false, error: 'Route JSON is empty.' };
  }

  private buildRequest(): { ok: true; value: RouteRequest } | { ok: false; error: string } {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return { ok: false, error: 'Fix the highlighted fields first.' };
    }

    const value = this.form.getRawValue();
    const headers = parseJsonArray<RouteHeaderMatch>(value.headerMatches, 'Header matches');
    const query = parseJsonArray<RouteQueryParameterMatch>(value.queryMatches, 'Query matches');
    const other = parseJsonArray<StringMap>(value.otherTransforms, 'Other transforms');
    for (const result of [headers, query, other]) {
      if (!result.ok) {
        return result;
      }
    }

    const path = emptyToNull(value.path);
    const hosts = splitList(value.hosts);
    if (!path && !hosts) {
      return { ok: false, error: 'A route needs a path or at least one host.' };
    }

    return {
      ok: true,
      value: {
        routeId: value.routeId.trim(),
        clusterId: value.clusterId.trim(),
        order: value.order,
        enabled: value.enabled,
        match: {
          path,
          methods: value.methods.length ? value.methods : null,
          hosts,
          headers: headers.ok ? headers.value : null,
          queryParameters: query.ok ? query.value : null,
        },
        authorizationPolicy: value.authorizationPolicy,
        corsPolicy: emptyToNull(value.corsPolicy),
        rateLimiterPolicy: emptyToNull(value.rateLimiterPolicy),
        timeoutPolicy: value.timeoutMode === 'policy' ? emptyToNull(value.timeoutPolicy) : null,
        timeout: value.timeoutMode === 'value' ? emptyToNull(value.timeout) : null,
        outputCachePolicy: emptyToNull(value.outputCachePolicy),
        maxRequestBodySize: value.maxRequestBodySize,
        transforms: joinTransforms(
          value.headerTransforms.map(row => ({ kind: row.kind, name: row.name.trim(), value: row.value })),
          other.ok ? other.value : null,
        ),
        metadata: linesToMap(value.metadata),
      },
    };
  }
}
