import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, effect, inject, viewChild } from '@angular/core';
import { FormArray, FormBuilder, FormControl, FormGroup, Validators } from '@angular/forms';
import { MatStepper } from '@angular/material/stepper';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { AdminRouteData } from '../../../core/guards/permission-route-data';
import { ImportDraft, RouteMode } from '../../../core/model/import.model';
import { RouteRequest } from '../../../core/model/route.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { emptyToNull } from '../../../shared/helpers/json';
import { loadPolicies } from '../../../state/config/config.action';
import { selectPolicies } from '../../../state/config/config.selector';
import { previewImport, resetImport, saveImport } from '../../../state/import/import.action';
import {
  selectImportDraft,
  selectImportError,
  selectImportPreviewing,
  selectImportSaving,
} from '../../../state/import/import.selector';

const SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;
const CONFIG_ID_PATTERN = /^[A-Za-z0-9._-]+$/;

type RouteRowGroup = FormGroup<{
  include: FormControl<boolean>;
  authorizationPolicy: FormControl<string>;
}>;

type DestinationGroup = FormGroup<{
  name: FormControl<string>;
  address: FormControl<string>;
}>;

@Component({
  selector: 'admin-import-wizard',
  standalone: false,
  templateUrl: './import-wizard.component.html',
  styleUrl: './import-wizard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class ImportWizardComponent implements OnInit, OnDestroy {
  private readonly store = inject(Store);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly stepper = viewChild(MatStepper);

  protected readonly page = inject(ActivatedRoute).snapshot.data as AdminRouteData;
  protected readonly draft = this.store.selectSignal(selectImportDraft);
  protected readonly isPreviewing = this.store.selectSignal(selectImportPreviewing);
  protected readonly isSaving = this.store.selectSignal(selectImportSaving);
  protected readonly error = this.store.selectSignal(selectImportError);
  protected readonly policies = this.store.selectSignal(selectPolicies);

  protected readonly sourceForm = this.fb.group({
    openApiUrl: ['', [Validators.required, Validators.pattern(/^https?:\/\/.+/i)]],
    name: ['', [Validators.required, Validators.maxLength(200)]],
    slug: ['', Validators.pattern(SLUG_PATTERN)],
    routeMode: ['Operation' as RouteMode],
    pathPrefix: [''],
    defaultAuthPolicy: [null as string | null],
  });

  protected readonly reviewForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    slug: ['', [Validators.required, Validators.pattern(SLUG_PATTERN)]],
    description: [''],
    subscriptionRequired: [true],
    clusterId: ['', [Validators.required, Validators.pattern(CONFIG_ID_PATTERN)]],
    loadBalancingPolicy: [''],
    destinations: this.fb.array<DestinationGroup>([]),
    routes: this.fb.array<RouteRowGroup>([]),
  });

  constructor() {
    effect(() => {
      const draft = this.draft();
      if (draft) {
        this.fillReview(draft);
        queueMicrotask(() => this.stepper()?.next());
      }
    });
  }

  protected get destinations(): FormArray<DestinationGroup> {
    return this.reviewForm.controls.destinations;
  }

  protected get routeRows(): FormArray<RouteRowGroup> {
    return this.reviewForm.controls.routes;
  }

  protected get includedCount(): number {
    return this.routeRows.controls.filter(row => row.controls.include.value).length;
  }

  ngOnInit(): void {
    this.store.dispatch(loadPolicies());
  }

  ngOnDestroy(): void {
    this.store.dispatch(resetImport());
  }

  protected preview(): void {
    if (this.sourceForm.invalid) {
      this.sourceForm.markAllAsTouched();
      return;
    }
    const value = this.sourceForm.getRawValue();
    this.store.dispatch(
      previewImport({
        request: {
          openApiUrl: value.openApiUrl.trim(),
          name: value.name.trim(),
          slug: emptyToNull(value.slug),
          routeMode: value.routeMode,
          pathPrefix: emptyToNull(value.pathPrefix),
          defaultAuthPolicy: value.defaultAuthPolicy,
        },
      }),
    );
  }

  protected routeAt(index: number): RouteRequest {
    return this.draft()!.routes[index];
  }

  protected setAllRoutes(include: boolean): void {
    this.routeRows.controls.forEach(row => row.controls.include.setValue(include));
  }

  protected save(): void {
    const draft = this.draft();
    if (!draft || this.reviewForm.invalid || !this.includedCount) {
      this.reviewForm.markAllAsTouched();
      return;
    }
    this.store.dispatch(saveImport({ draft: this.buildDraft(draft) }));
  }

  protected startOver(): void {
    this.store.dispatch(resetImport());
    this.stepper()?.reset();
    this.sourceForm.reset();
  }

  private fillReview(draft: ImportDraft): void {
    this.reviewForm.patchValue({
      name: draft.api.name,
      slug: draft.api.slug,
      description: draft.api.description ?? '',
      subscriptionRequired: draft.api.subscriptionRequired,
      clusterId: draft.cluster.clusterId,
      loadBalancingPolicy: draft.cluster.loadBalancingPolicy ?? '',
    });
    this.destinations.clear();
    draft.cluster.destinations.forEach(destination =>
      this.destinations.push(
        this.fb.group({
          name: [destination.name, Validators.required],
          address: [destination.address, [Validators.required, Validators.pattern(/^https?:\/\/.+/i)]],
        }),
      ),
    );
    this.routeRows.clear();
    draft.routes.forEach(route =>
      this.routeRows.push(
        this.fb.group({
          include: [true],
          authorizationPolicy: [route.authorizationPolicy ?? ''],
        }),
      ),
    );
  }

  private buildDraft(draft: ImportDraft): ImportDraft {
    const value = this.reviewForm.getRawValue();
    const clusterId = value.clusterId.trim();
    return {
      api: {
        ...draft.api,
        name: value.name.trim(),
        slug: value.slug.trim(),
        description: emptyToNull(value.description),
        subscriptionRequired: value.subscriptionRequired,
      },
      cluster: {
        ...draft.cluster,
        clusterId,
        loadBalancingPolicy: emptyToNull(value.loadBalancingPolicy),
        destinations: value.destinations.map(destination => ({ name: destination.name.trim(), address: destination.address.trim() })),
      },
      routes: draft.routes
        .map((route, index) => ({ route, row: value.routes[index] }))
        .filter(({ row }) => row.include)
        .map(({ route, row }) => ({ ...route, clusterId, authorizationPolicy: emptyToNull(row.authorizationPolicy) })),
      warnings: draft.warnings,
    };
  }
}
