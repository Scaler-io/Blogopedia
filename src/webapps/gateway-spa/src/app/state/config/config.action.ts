import { createAction, props } from '@ngrx/store';
import { ConfigStatus, EffectiveConfig, PolicyCatalog } from '../../core/model/config.model';

export const loadConfigStatus = createAction('[Config] Load status');
export const loadConfigStatusSuccess = createAction('[Config] Load status success', props<{ status: ConfigStatus }>());
export const loadConfigStatusFailure = createAction('[Config] Load status failure', props<{ error: string }>());

export const loadEffectiveConfig = createAction('[Config] Load effective config');
export const loadEffectiveConfigSuccess = createAction(
  '[Config] Load effective config success',
  props<{ effective: EffectiveConfig }>(),
);
export const loadEffectiveConfigFailure = createAction('[Config] Load effective config failure', props<{ error: string }>());

/** Loads the policy catalog once per session. */
export const loadPolicies = createAction('[Config] Load policies');
export const loadPoliciesSuccess = createAction('[Config] Load policies success', props<{ policies: PolicyCatalog }>());
export const loadPoliciesFailure = createAction('[Config] Load policies failure', props<{ error: string }>());
