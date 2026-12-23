import { DestroyRef, Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { map, of, switchMap } from 'rxjs';
import type { components } from '../../api/schema';
import { PlansApi } from '../../api/plans-api';
import { DeviceKey } from '../../core/device-key';
import { progressKey } from './build-data';
import { injectBuildSource } from './build-source';
import { readStored, writeStored, type Stored } from './progress';

type Me = components['schemas']['MeDto'];
type BuildSize = { planId: string; version: number; query: string };
type Progress = Pick<Stored, 'have' | 'done' | 'last'>;

export function buildSize(plan: { id: string; version: number }, query: Record<string, string>): BuildSize {
  return { planId: plan.id, version: plan.version, query: canonicalQuery(new URLSearchParams(query)) };
}

function canonicalQuery(query: URLSearchParams): string {
  query.sort();
  return query.toString();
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

  private open(key: string, size: BuildSize, paid: boolean) {
    const local = signal(readStored(key));
    const buildId = computed(() => local().buildId);
    const accessible = signal(!!buildId() && !!this.device.read());
    const serverUpdate = signal(0);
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
    const read = (me: Me, addressQuery: string) => {
      const saved = me.builds.find((b) => {
        if (b.planId !== size.planId || b.version !== size.version) return false;
        const query = canonicalQuery(new URLSearchParams(b.query));
        return query === size.query || query === addressQuery;
      });
      if (!saved) {
        // A paid build can be created while this lookup is in flight.
        if (!busy) forget();
        return;
      }
      const updated = Date.parse(saved.updated);
      const current = local();
      // A build just saved is blank: it must not wipe ticks made before this device was linked to one.
      const unlinked = !current.buildId && !!(current.have.length || current.done?.length || current.last)
        && !(saved.progress.have.length || saved.progress.done.length || saved.progress.last);
      if (!unlinked && !busy && !pending && updated > (current.updated ?? -Infinity)) {
        keep({ ...saved.progress, updated, buildId: saved.buildId });
        serverUpdate.update((n) => n + 1);
      } else if (current.buildId !== saved.buildId) {
        keep({ ...current, buildId: saved.buildId });
      }
      pending ||= unlinked || (!busy && !!local().unsent);
      accessible.set(true);
      schedule();
    };

    const schedule = () => {
      if (busy || !pending || timer !== undefined || (!paid && !buildId())) return;
      timer = setTimeout(() => {
        timer = undefined;
        pending = false;
        busy = true;
        const id = buildId();
        const saved = id ? of(id) : this.api.saveBuild(size).pipe(map(({ buildId }) => {
          identityRevision++;
          keep({ ...local(), buildId });
          return buildId;
        }));
        saved.pipe(switchMap((id) => {
          const { have, done = [], last = 0 } = local();
          pending = false; // Changes made while creating the paid build are included here.
          nextWrite = Date.now() + 2000;
          return this.api.saveProgress(id, { have, done, last });
        }), takeUntilDestroyed(this.destroyRef)).subscribe({
          complete: () => {
            busy = false;
            if (this.destroyRef.destroyed) return;
            if (!pending) keep({ ...local(), unsent: undefined });
            schedule();
          },
          error: (error) => {
            busy = false;
            if (error.status === 404) forget();
            // A change made during the failed request can retry it. Otherwise wait for the next change.
            schedule();
          },
        });
      }, Math.max(0, nextWrite - Date.now()));
    };

    return {
      local: local.asReadonly(), accessible: accessible.asReadonly(), serverUpdate: serverUpdate.asReadonly(),
      refresh: (addressQuery: string) => {
        const revision = identityRevision;
        return this.api.me().pipe(map((me) => {
          if (revision === identityRevision) read(me, addressQuery);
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
  const lookedUp = signal<ReturnType<typeof build>>(null);
  const me = signal<Me | null>(null);
  const lookupFailed = signal(false);
  effect((cleanup) => {
    const current = build();
    lookedUp.set(null);
    me.set(null);
    lookupFailed.set(false);
    if (!current) return;
    // A saved link can include explicit defaults from the original address.
    const address = route.snapshot.queryParamMap;
    const query = new URLSearchParams();
    for (const { key } of source.detail()?.inputs ?? []) {
      const value = address.get(key);
      if (value?.trim()) query.set(key, value);
    }
    const request = current.refresh(canonicalQuery(query)).pipe(takeUntilDestroyed(destroyRef)).subscribe({
      next: (value) => {
        me.set(value);
        lookedUp.set(current);
      },
      error: () => (current.accessible() ? lookedUp.set(current) : lookupFailed.set(true)),
    });
    cleanup(() => request.unsubscribe());
  });
  const needsEmail = computed(() => {
    const current = build();
    return !paid() && !!current && lookedUp() === current && !current.accessible();
  });
  effect(() => {
    if (needsEmail()) void router.navigate(['/', untracked(source.planId), 'build', 'save'], {
      queryParams: route.snapshot.queryParams, replaceUrl: true,
    });
  });
  const closed = computed(() => !paid() && !!build() && !build()!.accessible());
  const page = computed(() => {
    if (locked()) return 'missing' as const;
    return closed() && !lookupFailed() ? undefined : source.page();
  });
  /** Null too when the lookup failed on a device with no saved build: the page says it didn't load. */
  const result = computed(() => (closed() || locked() ? null : source.result()));
  return { build, page, result, me };
}
