import { computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { catchError, combineLatest, distinctUntilChanged, forkJoin, map, of, startWith, switchMap } from 'rxjs';
import type { ConfigureResponse, PlanDetail } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { HealthService } from '../../core/health.service';
import { PlansService } from '../../core/plans.service';
import { buildLive, designQuery } from '../plan/plan-top';

/**
 * What the build page and the step player (EP-Builds-and-Guide/ST-01, ST-03) both start from: the plan page's configure call,
 * made from the same address (the query is the starting values, sent as is). Call it in a component's field initialiser.
 * It names no plan. `page` is undefined while loading, 'missing' for the 404 (not a live plan, or not live yet in production).
 */
export function injectBuildSource() {
  const api = inject(PlansApi);
  const plans = inject(PlansService);
  const route = inject(ActivatedRoute);
  const health = inject(HealthService);

  /** The environment is known: until then the page behaves as production and shows nothing (SS-D18). */
  const environment = toSignal(health.settled, { initialValue: undefined });
  const planId$ = combineLatest([route.paramMap, route.queryParamMap]).pipe(
    map(([params, query]) => ({ id: params.get('planId')!, query: query.keys.map((k) => `${k}=${query.get(k)}`).join('&') })),
    distinctUntilChanged((a, b) => a.id === b.id && a.query === b.query),
    map(({ id }) => id),
  );
  const load = (id: string) => {
    const query = route.snapshot.queryParamMap;
    const inputs = Object.fromEntries(query.keys.filter((key) => key !== 'version').map((key) => [key, query.get(key)!]));
    // CR-13: the version a saved build was made on; with none, the newest.
    const asked = query.get('version');
    if (asked !== null && !/^[1-9]\d{0,8}$/.test(asked)) return of('missing' as const);
    const version = asked === null ? undefined : Number(asked);
    return forkJoin({
      // A version that isn't served is the 404, never another version's numbers.
      detail: api.get(id, version).pipe(catchError((e) => of(version && e.status === 404 ? ('missing' as const) : null))),
      result: api
        .configure(id, { ...(Object.keys(inputs).length ? { inputs } : {}), ...(version ? { version } : {}) })
        .pipe(catchError(() => of<ConfigureResponse | null>(null))),
    }).pipe(map(({ detail, result }) => (detail === 'missing' ? detail : { detail, result, version })));
  };
  /** Undefined while loading; 'missing' when the id isn't a live plan or the version isn't served; else what loaded (null where a call failed). */
  const loaded = toSignal(
    planId$.pipe(
      switchMap((id) =>
        plans.plans$.pipe(
          switchMap((list) => (list.some((p) => p.id === id && p.status === 'live') ? load(id) : of('missing' as const))),
          startWith(undefined),
        ),
      ),
    ),
  );
  const page = computed(() => {
    const value = loaded();
    if (!value || !environment()) return undefined;
    if (value === 'missing') return 'missing' as const;
    // Not live yet (ST-01 req 1): a draft page, a 404 in production.
    if (value.result?.outcome === 'ok' && !buildLive(value.result) && !health.showDrafts()) return 'missing' as const;
    return value;
  });
  const detail = computed(() => {
    const p = page();
    return p && p !== 'missing' ? p.detail : null;
  });
  /** The engine's answer, an invalid one included; null where the call failed. */
  const answer = computed(() => {
    const p = page();
    // Without the plan's inputs the size can't be named, and the default size would be saved instead.
    return p && p !== 'missing' && p.detail ? p.result : null;
  });
  /** The answer when it can be built from; a failed call or an invalid answer is the "fix" page. */
  const result = computed(() => {
    const a = answer();
    return a?.outcome === 'ok' && a.parts.length > 0 ? a : null;
  });
  const card = toSignal(planId$.pipe(switchMap((id) => plans.plans$.pipe(map((list) => list.find((p) => p.id === id))))));
  /** "Your next build": up to two live paid plans, never the one just built. */
  const nextBuilds = toSignal(
    planId$.pipe(
      switchMap((id) => plans.plans$.pipe(map((list) => list.filter((p) => p.id !== id && p.status === 'live' && p.access === 'paid').slice(0, 2)))),
    ),
    { initialValue: [] },
  );
  const query = computed(() => designQuery(answer(), detail()));
  /**
   * On an older version than the newest, every value of the size (CR-13): a default left out of the address could mean
   * another size on the newest version, where "Edit plan" and a change of size go. Null otherwise.
   */
  const spelledOut = computed((): Record<string, string> | null => {
    const p = page();
    const a = answer();
    if (!a || !p || p === 'missing' || !p.version || p.version === card()?.version) return null;
    return Object.fromEntries(
      (detail()?.inputs ?? []).flatMap(({ key }) => (a.inputs[key]?.trim() ? [[key, a.inputs[key]]] : [])),
    );
  });
  return {
    health,
    plans,
    page,
    detail,
    answer,
    result,
    planId: computed(() => card()?.id ?? ''),
    card,
    nextBuilds,
    name: computed(() => card()?.name ?? detail()?.name ?? ''),
    query,
    spelledOut,
    /** The plan page's address for this design, so "Edit plan" lands on the same size. */
    planQuery: computed(() => spelledOut() ?? query()),
    /** The same design between the guide and the step player: on the version the address names (CR-13). */
    stayQuery: computed((): Record<string, string | number> => {
      const p = page();
      const version = p && p !== 'missing' ? p.version : undefined;
      return version ? { ...query(), version } : query();
    }),
    /** The plan page's size line. */
    stamp: computed(() =>
      (result()?.summary ?? [])
        .filter((v) => v.kind === 'single')
        .map((v) => `${v.text} ${v.label}`)
        .join(' · '),
    ),
  };
}
