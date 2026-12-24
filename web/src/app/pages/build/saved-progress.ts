import { DestroyRef, Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, type ParamMap } from '@angular/router';
import { EMPTY, map, of, switchMap, tap } from 'rxjs';
import type { PlanDetail } from '../../api/models';
import type { components } from '../../api/schema';
import { PlansApi } from '../../api/plans-api';
import { DeviceKey } from '../../core/device-key';
import { progressKey } from './build-data';
import { injectBuildSource } from './build-source';
import { planKeys, readStored, storedKeys, writeStored, type Stored } from './progress';

type Me = components['schemas']['MeDto'];
export type SavedBuild = components['schemas']['MeBuildDto'];
type BuildSize = { planId: string; version: number; query: string };
type Progress = Pick<Stored, 'have' | 'done' | 'last'>;

export function buildSize(plan: { id: string; version: number }, query: Record<string, string>): BuildSize {
  return { planId: plan.id, version: plan.version, query: canonicalQuery(new URLSearchParams(query)) };
}

function canonicalQuery(query: URLSearchParams): string {
  query.sort();
  return query.toString();
}

/** The plan's own inputs as the address has them: a saved link can include explicit defaults that `buildSize` leaves out. */
export function addressQuery(address: ParamMap, detail: PlanDetail | null): string {
  const query = new URLSearchParams();
  for (const { key } of detail?.inputs ?? []) {
    const value = address.get(key);
    if (value?.trim()) query.set(key, value);
  }
  return canonicalQuery(query);
}

export function isAtSize(build: SavedBuild, size: BuildSize, address: string): boolean {
  if (build.planId !== size.planId || build.version !== size.version) return false;
  const query = canonicalQuery(new URLSearchParams(build.query));
  return query === size.query || query === address;
}

/** A saved build's version when it isn't the plan's newest: only then do its link and size line name it (CR-13). */
export const olderVersion = (build: { version: number }, newest: number | undefined): number | undefined =>
  build.version === newest ? undefined : build.version;

/** What is done on a build: the server's copy, or this device's when it has a newer change the server hasn't taken yet. */
export function progressOf(build: SavedBuild): Progress {
  const start = `${planKeys(build.planId)}${build.version}?`;
  const query = canonicalQuery(new URLSearchParams(build.query));
  const unsent = storedKeys(build.planId)
    .filter((key) => key.startsWith(start) && canonicalQuery(new URLSearchParams(key.slice(start.length))) === query)
    .map(readStored)
    .find((s) => s.unsent && s.buildId === build.buildId && (s.revision ?? 0) === build.revision
      && (s.updated ?? 0) > Date.parse(build.updated));
  return unsent ?? build.progress;
}

/** Keep each size's pending write alive when the builder switches between the guide and player. */
@Injectable({ providedIn: 'root' })
export class SavedProgress {
  private readonly api = inject(PlansApi);
  private readonly device = inject(DeviceKey);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builds = new Map<string, ReturnType<SavedProgress['open']>>();

  forSize(key: string, size: BuildSize, paid: boolean) {
    let build = this.builds.get(key);
    if (!build) {
      build = this.open(key, size, paid);
      this.builds.set(key, build);
    }
    return build;
  }

  /**
   * The plan's one build moved to another size (DF-010): what this device kept for any size of the plan goes. The build's
   * id stays, so a tick from a page still open at an old size is refused by the server instead of waiting unsent.
   */
  clear(planId: string, buildId: string): void {
    for (const key of storedKeys(planId)) writeStored(key, { have: [], buildId });
    for (const [key, build] of this.builds) if (key.startsWith(planKeys(planId))) build.clear(buildId);
  }

  private open(key: string, size: BuildSize, paid: boolean) {
    const local = signal(readStored(key));
    const buildId = computed(() => local().buildId);
    const accessible = signal(!!buildId() && !!this.device.read());
    const serverUpdate = signal(0);
    /** The server refused a write because the build has moved to another size. */
    const moved = signal(false);
    /** The server's words when the buyer's build is saved on another device (CR-12 Req 5); progress stays here. */
    const elsewhere = signal('');
    /** The saved build's own query, which can spell the same size differently. */
    let savedQuery = size.query;
    let pending = false;
    let busy = false;
    let timer: ReturnType<typeof setTimeout> | undefined;
    let nextWrite = 0;
    let identityRevision = 0;
    // Another tab changed this build: take its copy, or the next change here would undo it.
    const otherTab = (event: StorageEvent) => {
      if (event.key === key) local.set(readStored(key));
    };
    window.addEventListener('storage', otherTab);
    this.destroyRef.onDestroy(() => {
      clearTimeout(timer);
      window.removeEventListener('storage', otherTab);
    });

    const keep = (value: Stored) => {
      local.set(value);
      writeStored(key, value);
    };
    const forget = () => {
      identityRevision++;
      if (buildId()) keep({ ...local(), buildId: undefined });
      accessible.set(false);
    };
    const read = (me: Me, address: string) => {
      const saved = me.builds.find((b) => isAtSize(b, size, address));
      if (!saved && me.builds.some((b) => b.planId === size.planId)) {
        // At another size now. Keep the id: old ticks here then still give way to the server's copy.
        accessible.set(false);
        return;
      }
      if (!saved) {
        // A paid build can be created while this lookup is in flight.
        if (!busy) forget();
        return;
      }
      savedQuery = saved.query;
      const updated = Date.parse(saved.updated);
      const current = local();
      // A build just saved is blank: it must not wipe ticks made before this device was linked to one.
      const unlinked = !current.buildId && !!(current.have.length || current.done?.length || current.last)
        && !(saved.progress.have.length || saved.progress.done.length || saved.progress.last);
      // The build changed size since these were ticked, even if it is back at this one: they were started over (Req 5).
      const outdated = current.buildId === saved.buildId && (current.revision ?? 0) !== saved.revision;
      if (!busy && (outdated || (!unlinked && !pending && updated > (current.updated ?? -Infinity)))) {
        pending = false;
        keep({ ...saved.progress, updated, buildId: saved.buildId, revision: saved.revision });
        serverUpdate.update((n) => n + 1);
      } else if (current.buildId !== saved.buildId) {
        keep({ ...current, buildId: saved.buildId, revision: saved.revision });
      }
      pending ||= unlinked || (!busy && !!local().unsent);
      accessible.set(true);
      elsewhere.set('');
      schedule();
    };

    const schedule = () => {
      if (busy || !pending || timer !== undefined || (!paid && !buildId())) return;
      timer = setTimeout(() => {
        timer = undefined;
        pending = false;
        busy = true;
        const id = buildId();
        const saved = id ? of(id) : this.api.saveBuild(size).pipe(map(({ buildId, revision }) => {
          identityRevision++;
          keep({ ...local(), buildId, revision });
          elsewhere.set('');
          return buildId;
        }));
        saved.pipe(switchMap((id) => {
          const { have, done = [], last = 0, revision = 0 } = local();
          pending = false; // Changes made while creating the paid build are included here.
          nextWrite = Date.now() + 2000;
          return this.api.saveProgress(id, { have, done, last, version: size.version, query: savedQuery, revision });
        }), takeUntilDestroyed(this.destroyRef)).subscribe({
          complete: () => {
            busy = false;
            if (this.destroyRef.destroyed) return;
            if (!pending) keep({ ...local(), unsent: undefined });
            schedule();
          },
          error: (error) => {
            busy = false;
            if (error.status === 409) {
              pending = false;
              keep({ have: [], buildId: buildId() });
              moved.set(true);
              return;
            }
            if (error.status === 404) forget();
            const words = error.status === 400 && error.error?.errors?.build?.[0];
            if (words) elsewhere.set(words);
            // A change made during the failed request can retry it. Otherwise wait for the next change.
            schedule();
          },
        });
      }, Math.max(0, nextWrite - Date.now()));
    };

    return {
      local: local.asReadonly(), accessible: accessible.asReadonly(), serverUpdate: serverUpdate.asReadonly(), moved,
      elsewhere: elsewhere.asReadonly(),
      clear: (id: string) => {
        clearTimeout(timer);
        timer = undefined;
        pending = false;
        identityRevision++;
        keep({ have: [], buildId: id });
        accessible.set(false);
      },
      refresh: (address: string) => {
        const revision = identityRevision;
        return this.api.me().pipe(map((me) => {
          if (revision === identityRevision) read(me, address);
          return me;
        }));
      },
      change(change: Partial<Progress>): void {
        const current = local();
        keep({ ...current, ...change, updated: Date.now(), unsent: true });
        pending = true;
        schedule();
      },
    };
  }
}

export function injectSavedProgress(source: ReturnType<typeof injectBuildSource>) {
  const api = inject(PlansApi);
  const progress = inject(SavedProgress);
  const route = inject(ActivatedRoute);
  const router = inject(Router);
  const destroyRef = inject(DestroyRef);
  const paid = computed(() => source.card()?.access === 'paid');
  const locked = computed(() => paid() && !!source.detail() && !source.detail()?.owned);
  const size = computed(() => {
    const result = source.result();
    return result && !locked() ? buildSize(result.plan, source.query()) : null;
  });
  const build = computed(() => {
    const identity = size();
    const result = source.result();
    return identity && result ? progress.forSize(progressKey(result, source.query()), identity, paid()) : null;
  });
  /** The save page: the email step, or "Change your build?" when the build is at another size. */
  const openSavePage = () => void router.navigate(['/', untracked(source.planId), 'build', 'save'], {
    queryParams: route.snapshot.queryParams, replaceUrl: true,
  });
  const lookedUp = signal<ReturnType<typeof build>>(null);
  const me = signal<Me | null>(null);
  const lookupFailed = signal(false);
  effect((cleanup) => {
    const current = build();
    const identity = size();
    lookedUp.set(null);
    me.set(null);
    lookupFailed.set(false);
    if (!current || !identity) return;
    const address = addressQuery(route.snapshot.queryParamMap, source.detail());
    const request = current.refresh(address).pipe(
      switchMap((value) => {
        const other = value.builds.find((b) => b.planId === identity.planId && !isAtSize(b, identity, address));
        if (!other) return of(value);
        const { have, done } = progressOf(other);
        if (have.length || done?.length) {
          openSavePage();
          return EMPTY;
        }
        // Nothing done yet: the build takes this size without a question (DF-010 Req 3).
        const spelled = source.spelledOut();
        const query = spelled ? buildSize({ id: identity.planId, version: identity.version }, spelled).query : identity.query;
        return api.changeBuild(other.buildId, { query }).pipe(
          tap(() => progress.clear(other.planId, other.buildId)),
          switchMap(() => {
            if (!route.snapshot.queryParamMap.has('version')) return current.refresh(address);
            // The change moved it to the newest version (DF-010), so the address stops naming one.
            const { version: _, ...params } = route.snapshot.queryParams;
            void router.navigate([], { relativeTo: route, queryParams: spelled ?? params, replaceUrl: true });
            return EMPTY;
          }),
        );
      }),
      takeUntilDestroyed(destroyRef),
    ).subscribe({
      next: (value) => {
        me.set(value);
        lookedUp.set(current);
      },
      error: (error) => {
        // Something was done on another device since the lookup: ask.
        if (error.status === 409) openSavePage();
        else if (current.accessible()) lookedUp.set(current);
        else lookupFailed.set(true);
      },
    });
    cleanup(() => request.unsubscribe());
  });
  const needsEmail = computed(() => {
    const current = build();
    return !paid() && !!current && lookedUp() === current && !current.accessible();
  });
  effect(() => {
    if (needsEmail()) openSavePage();
  });
  effect(() => {
    const current = build();
    if (!current?.moved()) return;
    current.moved.set(false);
    openSavePage();
  });
  /** A paid guide waits for the lookup too: a tick made while its build is still changing size would be lost. */
  const closed = computed(() => {
    const current = build();
    if (!current) return false;
    return paid() ? lookedUp() !== current && !lookupFailed() : !current.accessible();
  });
  const page = computed(() => {
    if (locked()) return 'missing' as const;
    return closed() && !lookupFailed() ? undefined : source.page();
  });
  /** Null too when the lookup failed on a device with no saved build: the page says it didn't load. */
  const result = computed(() => (closed() || locked() ? null : source.result()));
  return { build, page, result, me };
}
