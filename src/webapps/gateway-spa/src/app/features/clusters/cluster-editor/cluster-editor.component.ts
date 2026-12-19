import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, FormControl, FormGroup, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { MatTabChangeEvent } from '@angular/material/tabs';
import { ActivatedRoute } from '@angular/router';
import { Store } from '@ngrx/store';
import { GatewayPermission } from '../../../core/auth/permissions.constants';
import { ClusterRequest, ClusterResponse, DestinationRequest, ForwarderRequestConfig } from '../../../core/model/cluster.model';
import { fadeIn } from '../../../shared/animations/admin.animations';
import { confirmAction } from '../../../shared/helpers/confirm';
import { JsonParseResult, emptyToNull, formatJson, linesToMap, mapToLines, parseJsonObject } from '../../../shared/helpers/json';
import { selectHasPermission } from '../../../state/auth/auth.selector';
import {
  clearClustersError,
  clearSelectedCluster,
  deleteCluster,
  loadCluster,
  saveCluster,
} from '../../../state/clusters/clusters.action';
import {
  selectClustersError,
  selectClustersLoading,
  selectClustersSaving,
  selectSelectedCluster,
} from '../../../state/clusters/clusters.selector';
import { loadPolicies } from '../../../state/config/config.action';
import { selectPolicies } from '../../../state/config/config.selector';

const CONFIG_ID_PATTERN = /^[A-Za-z0-9._-]+$/;
const TIMESPAN_PATTERN = /^(\d+\.)?\d{1,2}:\d{2}:\d{2}(\.\d+)?$/;
const URL_PATTERN = /^https?:\/\/.+/i;
const ADVANCED_TAB_INDEX = 3;

/** YARP built-in policy names. Custom policies can still be typed in the advanced JSON tab. */
const ACTIVE_HEALTH_POLICIES = ['ConsecutiveFailures'];
const PASSIVE_HEALTH_POLICIES = ['TransportFailureRate'];
const AVAILABLE_DESTINATION_POLICIES = ['HealthyAndUnknown', 'HealthyOrPanic'];
const AFFINITY_POLICIES = ['HashCookie', 'ArrCookie', 'Cookie', 'CustomHeader'];
const AFFINITY_FAILURE_POLICIES = ['Redistribute', 'Return503Error'];
const VERSION_POLICIES = ['RequestVersionOrLower', 'RequestVersionOrHigher', 'RequestVersionExact'];

type DestinationGroup = FormGroup<{
  name: FormControl<string>;
  address: FormControl<string>;
  health: FormControl<string>;
  host: FormControl<string>;
}>;

/** Full-page editor for one YARP cluster. Fields without a control round-trip through the advanced JSON tab. */
@Component({
  selector: 'admin-cluster-editor',
  standalone: false,
  templateUrl: './cluster-editor.component.html',
  styleUrl: './cluster-editor.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  animations: [fadeIn],
})
export class ClusterEditorComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly dialog = inject(MatDialog);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly cluster = this.store.selectSignal(selectSelectedCluster);
  protected readonly policies = this.store.selectSignal(selectPolicies);
  protected readonly isLoading = this.store.selectSignal(selectClustersLoading);
  protected readonly isSaving = this.store.selectSignal(selectClustersSaving);
  protected readonly serverError = this.store.selectSignal(selectClustersError);
  protected readonly canManage = this.store.selectSignal(selectHasPermission(GatewayPermission.ApiManage));
  protected readonly isNew = signal(true);
  protected readonly formError = signal<string | null>(null);
  protected readonly onAdvancedTab = signal(false);

  protected readonly activeHealthPolicies = ACTIVE_HEALTH_POLICIES;
  protected readonly passiveHealthPolicies = PASSIVE_HEALTH_POLICIES;
  protected readonly availableDestinationPolicies = AVAILABLE_DESTINATION_POLICIES;
  protected readonly affinityPolicies = AFFINITY_POLICIES;
  protected readonly affinityFailurePolicies = AFFINITY_FAILURE_POLICIES;
  protected readonly versionPolicies = VERSION_POLICIES;

  private apiId: string | null = null;
  private loaded: ClusterResponse | null = null;

  protected readonly form = this.fb.group({
    clusterId: ['', [Validators.required, Validators.maxLength(200), Validators.pattern(CONFIG_ID_PATTERN)]],
    loadBalancingPolicy: [''],
    destinations: this.fb.array<DestinationGroup>([]),
    activeEnabled: [false],
    activeInterval: ['', Validators.pattern(TIMESPAN_PATTERN)],
    activeTimeout: ['', Validators.pattern(TIMESPAN_PATTERN)],
    activePolicy: [''],
    activePath: [''],
    activeQuery: [''],
    passiveEnabled: [false],
    passivePolicy: [''],
    passiveReactivation: ['', Validators.pattern(TIMESPAN_PATTERN)],
    availableDestinationsPolicy: [''],
    affinityEnabled: [false],
    affinityPolicy: [''],
    affinityFailurePolicy: [''],
    affinityKeyName: [''],
    maxConnectionsPerServer: [null as number | null, Validators.min(1)],
    sslProtocols: [''],
    acceptAnyCertificate: [false],
    multipleHttp2: [false],
    activityTimeout: ['', Validators.pattern(TIMESPAN_PATTERN)],
    httpVersion: [''],
    versionPolicy: [''],
    allowResponseBuffering: [false],
    metadata: [''],
  });

  protected readonly advancedJson = this.fb.control('');

  constructor() {
    effect(() => {
      const cluster = this.cluster();
      if (cluster && !this.isNew()) {
        this.fill(cluster);
      }
    });
  }

  protected get destinations(): FormArray<DestinationGroup> {
    return this.form.controls.destinations;
  }

  ngOnInit(): void {
    this.store.dispatch(loadPolicies());
    this.store.dispatch(clearClustersError());

    if (!this.canManage()) {
      this.form.disable();
      this.advancedJson.disable();
    }

    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(params => {
      const id = params.get('id');
      this.isNew.set(!id);
      if (id) {
        this.store.dispatch(loadCluster({ id }));
      } else {
        this.store.dispatch(clearSelectedCluster());
        this.apiId = this.route.snapshot.queryParamMap.get('apiId');
        this.loaded = null;
        this.destinations.clear();
        this.addDestination();
      }
    });
  }

  protected addDestination(): void {
    this.destinations.push(this.destinationGroup({ name: `d${this.destinations.length + 1}`, address: '' }));
  }

  protected removeDestination(index: number): void {
    this.destinations.removeAt(index);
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
    this.store.dispatch(saveCluster({ id: this.loaded?.id ?? null, request: built.value }));
  }

  protected remove(): void {
    const cluster = this.loaded;
    if (!cluster) {
      return;
    }
    confirmAction(this.dialog, {
      title: `Delete cluster ${cluster.clusterId}?`,
      message: cluster.routeIds.length
        ? `${cluster.routeIds.length} routes still use this cluster. Gateway rejects the delete until they move or are removed.`
        : 'No routes use this cluster.',
      confirmLabel: 'Delete',
      danger: true,
    }).subscribe(() => this.store.dispatch(deleteCluster({ id: cluster.id })));
  }

  private fill(cluster: ClusterResponse): void {
    this.loaded = cluster;
    this.apiId = cluster.apiId ?? null;
    const active = cluster.healthCheck?.active;
    const passive = cluster.healthCheck?.passive;
    const affinity = cluster.sessionAffinity;
    this.form.patchValue({
      clusterId: cluster.clusterId,
      loadBalancingPolicy: cluster.loadBalancingPolicy ?? '',
      activeEnabled: active?.enabled ?? false,
      activeInterval: active?.interval ?? '',
      activeTimeout: active?.timeout ?? '',
      activePolicy: active?.policy ?? '',
      activePath: active?.path ?? '',
      activeQuery: active?.query ?? '',
      passiveEnabled: passive?.enabled ?? false,
      passivePolicy: passive?.policy ?? '',
      passiveReactivation: passive?.reactivationPeriod ?? '',
      availableDestinationsPolicy: cluster.healthCheck?.availableDestinationsPolicy ?? '',
      affinityEnabled: affinity?.enabled ?? false,
      affinityPolicy: affinity?.policy ?? '',
      affinityFailurePolicy: affinity?.failurePolicy ?? '',
      affinityKeyName: affinity?.affinityKeyName ?? '',
      maxConnectionsPerServer: cluster.httpClient?.maxConnectionsPerServer ?? null,
      sslProtocols: cluster.httpClient?.sslProtocols ?? '',
      acceptAnyCertificate: cluster.httpClient?.dangerousAcceptAnyServerCertificate ?? false,
      multipleHttp2: cluster.httpClient?.enableMultipleHttp2Connections ?? false,
      activityTimeout: cluster.httpRequest?.activityTimeout ?? '',
      httpVersion: cluster.httpRequest?.version ?? '',
      versionPolicy: cluster.httpRequest?.versionPolicy ?? '',
      allowResponseBuffering: cluster.httpRequest?.allowResponseBuffering ?? false,
      metadata: mapToLines(cluster.metadata),
    });
    this.destinations.clear();
    cluster.destinations.forEach(destination => this.destinations.push(this.destinationGroup(destination)));
    if (!this.canManage()) {
      this.form.disable();
    }
  }

  private destinationGroup(destination: DestinationRequest): DestinationGroup {
    return this.fb.group({
      name: [destination.name, [Validators.required, Validators.pattern(CONFIG_ID_PATTERN)]],
      address: [destination.address, [Validators.required, Validators.pattern(URL_PATTERN)]],
      health: [destination.health ?? '', Validators.pattern(URL_PATTERN)],
      host: [destination.host ?? ''],
    });
  }

  private parseAdvanced(): JsonParseResult<ClusterRequest> {
    const parsed = parseJsonObject<ClusterRequest>(this.advancedJson.value, 'Cluster JSON');
    if (!parsed.ok) {
      return parsed;
    }
    return parsed.value ? { ok: true, value: parsed.value } : { ok: false, error: 'Cluster JSON is empty.' };
  }

  private buildRequest(): JsonParseResult<ClusterRequest> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return { ok: false, error: 'Fix the highlighted fields first.' };
    }
    const value = this.form.getRawValue();
    if (!value.destinations.length) {
      return { ok: false, error: 'A cluster needs at least one destination.' };
    }

    const previous = this.loaded;
    const previousDestinations = new Map((previous?.destinations ?? []).map(destination => [destination.name, destination]));
    const affinityOn = value.affinityEnabled || !!emptyToNull(value.affinityKeyName);
    const activeOn = value.activeEnabled || !!emptyToNull(value.activePath);
    const passiveOn = value.passiveEnabled || !!emptyToNull(value.passivePolicy);
    const availablePolicy = emptyToNull(value.availableDestinationsPolicy);

    return {
      ok: true,
      value: {
        clusterId: value.clusterId.trim(),
        apiId: this.apiId,
        loadBalancingPolicy: emptyToNull(value.loadBalancingPolicy),
        destinations: value.destinations.map(destination => ({
          name: destination.name.trim(),
          address: destination.address.trim(),
          health: emptyToNull(destination.health),
          host: emptyToNull(destination.host),
          metadata: previousDestinations.get(destination.name.trim())?.metadata ?? null,
        })),
        healthCheck:
          activeOn || passiveOn || availablePolicy
            ? {
                active: activeOn
                  ? {
                      enabled: value.activeEnabled,
                      interval: emptyToNull(value.activeInterval),
                      timeout: emptyToNull(value.activeTimeout),
                      policy: emptyToNull(value.activePolicy),
                      path: emptyToNull(value.activePath),
                      query: emptyToNull(value.activeQuery),
                    }
                  : null,
                passive: passiveOn
                  ? {
                      enabled: value.passiveEnabled,
                      policy: emptyToNull(value.passivePolicy),
                      reactivationPeriod: emptyToNull(value.passiveReactivation),
                    }
                  : null,
                availableDestinationsPolicy: availablePolicy,
              }
            : null,
        sessionAffinity: affinityOn
          ? {
              enabled: value.affinityEnabled,
              policy: emptyToNull(value.affinityPolicy),
              failurePolicy: emptyToNull(value.affinityFailurePolicy),
              affinityKeyName: value.affinityKeyName.trim(),
              cookie: previous?.sessionAffinity?.cookie ?? null,
            }
          : null,
        httpClient: {
          ...previous?.httpClient,
          maxConnectionsPerServer: value.maxConnectionsPerServer,
          sslProtocols: emptyToNull(value.sslProtocols),
          dangerousAcceptAnyServerCertificate: value.acceptAnyCertificate || null,
          enableMultipleHttp2Connections: value.multipleHttp2 || null,
        },
        httpRequest: {
          activityTimeout: emptyToNull(value.activityTimeout),
          version: emptyToNull(value.httpVersion),
          versionPolicy: (emptyToNull(value.versionPolicy) as ForwarderRequestConfig['versionPolicy']) ?? null,
          allowResponseBuffering: value.allowResponseBuffering || null,
        },
        metadata: linesToMap(value.metadata),
      },
    };
  }
}
