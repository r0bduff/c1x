import { Component, DestroyRef, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { EMPTY, type Observable, map, of, switchMap } from 'rxjs';
import type { ConfigureResponse } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { DeviceKey } from '../../core/device-key';
import { isEmail } from '../../core/email';
import { injectBuildSource } from '../build/build-source';
import { SavedProgress, addressQuery, buildSize, isAtSize, olderVersion, progressOf, type SavedBuild } from '../build/saved-progress';
import { NotFound } from '../not-found/not-found';

@Component({
  selector: 'app-save-build',
  imports: [RouterLink, NotFound],
  templateUrl: './save-build.html',
  styleUrls: ['../recovery.css', './save-build.css'],
})
export class SaveBuildPage {
  private readonly api = inject(PlansApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly device = inject(DeviceKey);
  private readonly progress = inject(SavedProgress);
  protected readonly source = injectBuildSource();
  protected readonly sending = signal(false);
  protected readonly invalid = signal(false);
  protected readonly error = signal('');
  /** This device's build of the plan, when it is at another size (DF-010): the page then asks instead of taking an email. */
  protected readonly other = signal<{ buildId: string; step: number; size: string; inputs: Record<string, string | number> } | null>(null);
  protected readonly looked = signal(false);
  protected readonly failed = signal(false);
  /** A paid plan never takes an email here: without a build to change there is no page. */
  protected readonly missing = computed(() => {
    const page = this.source.page();
    if (page === 'missing') return true;
    return this.source.card()?.access === 'paid' && !!page && !this.other() && (this.looked() || !this.source.result());
  });

  constructor() {
    effect((cleanup) => {
      const result = this.source.result();
      if (!result) return;
      const lookup = untracked(() => this.lookUp(result));
      cleanup(() => lookup.unsubscribe());
    });
  }

  private lookUp(result: ConfigureResponse) {
    // With no key this device holds no build, so there is nothing to ask the server.
    const me$: Observable<{ builds: SavedBuild[] } | null> = this.device.read() ? this.api.me() : of(null);
    return me$.pipe(
      switchMap((me) => {
        const build = me?.builds.find((b) => b.planId === result.plan.id);
        if (!build) return of(null);
        const address = addressQuery(this.route.snapshot.queryParamMap, this.source.detail());
        if (isAtSize(build, buildSize(result.plan, this.source.query()), address)) {
          this.openGuide(result);
          return EMPTY;
        }
        // A change of size goes to the newest version (CR-13): ask there, with that version's numbers.
        const spelled = this.source.spelledOut();
        if (spelled) {
          void this.router.navigate([], { relativeTo: this.route, queryParams: spelled, replaceUrl: true });
          return EMPTY;
        }
        const inputs = Object.fromEntries(new URLSearchParams(build.query));
        const step = Math.max(1, progressOf(build).last ?? 0);
        const version = olderVersion(build, this.source.card()?.version);
        return this.source.plans.sizeLine(build.planId, inputs, version).pipe(
          map((size) => ({ buildId: build.buildId, step, size, inputs: { ...inputs, ...(version ? { version } : {}) } })),
        );
      }),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      next: (other) => {
        this.other.set(other);
        this.looked.set(true);
      },
      error: () => this.failed.set(true),
    });
  }

  private openGuide(result: ConfigureResponse): void {
    void this.router.navigate(['/', result.plan.id, 'build'], { queryParams: this.route.snapshot.queryParams, replaceUrl: true });
  }

  protected change(buildId: string): void {
    const result = this.source.result();
    if (this.sending() || !result) return;
    this.error.set('');
    this.sending.set(true);
    const { query } = buildSize(result.plan, this.source.query());
    this.api.changeBuild(buildId, { query, startOver: true }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.progress.clear(result.plan.id, buildId);
        this.openGuide(result);
      },
      error: () => {
        this.sending.set(false);
        this.error.set('Your build couldn’t be changed. Try again.');
      },
    });
  }

  protected clearError(): void {
    this.invalid.set(false);
    this.error.set('');
  }

  protected save(event: Event, address: string): void {
    event.preventDefault();
    const result = this.source.result();
    if (this.sending() || !result || this.source.card()?.access !== 'free') return;
    const email = address.trim();
    this.clearError();
    if (!isEmail(email)) {
      this.invalid.set(true);
      this.error.set('Enter your email first, like name@example.com. The build guide needs it.');
      return;
    }

    this.sending.set(true);
    this.api.saveBuild({ ...buildSize(result.plan, this.source.query()), email }).pipe(
      // The device interceptor has stored any key by now, so /me answers for this device.
      switchMap(({ buildId }) => this.api.me().pipe(map((me) => me.builds.some((b) => b.buildId === buildId)))),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      next: (opens) => {
        if (opens) return this.openGuide(result);
        // Saved from another device: only its emailed link opens it here (PA-D18), and the guide would send them back.
        this.sending.set(false);
        this.error.set('This build is already saved with that email. We’ve just sent you a new link. Check your inbox and open it here.');
      },
      error: (error) => {
        this.sending.set(false);
        this.error.set(error.status === 429 ? 'Too many tries. Try again in an hour.' : 'Your build couldn’t be saved. Try again.');
      },
    });
  }
}
