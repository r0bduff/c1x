import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, Injector, afterNextRender, computed, effect, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of, switchMap } from 'rxjs';
import type { MeBuild, PlanSummary, SharePlan } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';
import { injectSpamCheck } from '../../core/spam-check';
import { formatMoney } from '../../core/format-money';
import { PlanPicture } from '../../plans/plan-picture';
import { olderVersion } from '../build/saved-progress';
import { NotFound } from '../not-found/not-found';
import { LINK_ON_THE_WAY } from '../resend/resend';
import { CodeTicket } from './ticket';
import { toJpeg } from './to-jpeg';

type View = 'loading' | 'missing' | 'failed' | 'none' | 'allSent' | 'form' | 'thanks';
type Field = 'planId' | 'photos' | 'rating' | 'story' | 'displayName' | 'mine' | 'mayShow';

/** In the page's order, so the first wrong one takes focus: each field's message and the control it is about. */
const fields: Record<Field, { id: string; needs: string }> = {
  planId: { id: 'sb-plan', needs: 'Choose which plan you built.' },
  photos: { id: 'sb-photo-0', needs: 'Add 1 to 3 photos.' },
  rating: { id: 'sb-star-1', needs: 'Choose a rating from 1 to 5 stars.' },
  story: { id: 'sb-story', needs: 'Tell us about your build.' },
  displayName: { id: 'sb-name', needs: 'Enter a name to show.' },
  mine: { id: 'sb-mine', needs: "Tick that you took these photos and they're yours to share." },
  mayShow: { id: 'sb-may', needs: 'Tick that Cut Once can show your photos, name and review.' },
};

/**
 * "Show us your build" (EP-Site-Shell/ST-17): photos and words about a finished build, sent to ST-16's endpoint for a plan
 * this device has. It names no plan. While the site lists no paid plan the page is the 404 (there is nothing to spend a
 * code on). ST-19's link carries `?plan=<id>&build=<the build page's address>`.
 */
@Component({
  selector: 'app-share-build',
  imports: [RouterLink, NotFound, PlanPicture, CodeTicket],
  templateUrl: './share-build.html',
  styleUrl: './share-build.css',
})
export class ShareBuild {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly doc = inject(DOCUMENT);
  private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
  private readonly check = viewChild<ElementRef<HTMLElement>>('check');
  private readonly spam = injectSpamCheck(this.check);

  protected readonly view = signal<View>('loading');
  protected readonly plans = signal<SharePlan[]>([]);
  protected readonly chosen = signal('');
  protected readonly photos = signal<{ jpeg: Blob; url: string }[]>([]);
  protected readonly reading = signal(0);
  protected readonly unreadable = signal(false);
  protected readonly rating = signal(0);
  protected readonly errors = signal<Partial<Record<Field, string>>>({});
  protected readonly sending = signal(false);
  protected readonly problem = signal('');
  protected readonly thanks = signal('');
  private builds: MeBuild[] = [];
  private listed: PlanSummary[] = [];

  /** "Your next build": up to two paid plans on sale that this device hasn't purchased. */
  protected readonly nextBuilds = computed(() => {
    const bought = this.plans().filter((p) => p.bought).map((p) => p.planId);
    return this.onSale().filter((p) => !bought.includes(p.id)).slice(0, 2);
  });
  private readonly onSale = signal<PlanSummary[]>([]);
  protected readonly money = formatMoney;
  private readonly service = inject(PlansService);
  protected path(plan: PlanSummary): string {
    return this.service.pagePath(plan);
  }

  protected readonly askState = signal<'ask' | 'sending' | 'done' | 'error'>('ask');
  protected readonly onTheWay = LINK_ON_THE_WAY;

  constructor() {
    this.service.plans$.pipe(
      switchMap((list) => {
        // The shared list is empty only when it failed: the site always has a plan.
        if (!list.length) return of('failed' as const);
        if (!list.some((p) => p.access === 'paid')) return of('missing' as const);
        this.listed = list;
        this.onSale.set(list.filter((p) => p.access === 'paid' && p.status === 'live' && p.released));
        return forkJoin({
          mine: this.api.shareYourBuild().pipe(map(({ plans }) => plans)),
          // Only for the saved build's address: without it the build goes with no link.
          builds: this.api.me().pipe(map(({ builds }) => builds), catchError(() => of<MeBuild[]>([]))),
        }).pipe(catchError(() => of('failed' as const)));
      }),
      takeUntilDestroyed(),
    ).subscribe((loaded) => {
      if (typeof loaded === 'string') {
        this.view.set(loaded);
        return;
      }
      const { mine, builds } = loaded;
      this.plans.set(mine);
      this.builds = builds;
      const open = mine.filter((p) => !p.sent);
      const asked = open.find((p) => p.planId === this.query.get('plan'));
      this.chosen.set(asked?.planId ?? (open.length === 1 ? open[0].planId : ''));
      this.view.set(!mine.length ? 'none' : !open.length ? 'allSent' : 'form');
    });

    // The check's slot is on the page only with the form.
    effect(() => {
      if (this.check()) this.spam.load();
    });
    this.destroyRef.onDestroy(() => this.photos().forEach((p) => URL.revokeObjectURL(p.url)));
  }

  protected choose(planId: string): void {
    this.chosen.set(planId);
    this.clear('planId');
  }

  protected rate(stars: number): void {
    this.rating.set(stars);
    this.clear('rating');
  }

  protected clear(name: string): void {
    this.errors.update((errors) => ({ ...errors, [name]: undefined }));
  }

  protected pick(input: HTMLInputElement): void {
    const files = [...(input.files ?? [])];
    input.value = '';
    void this.add(files, document.activeElement === input);
  }

  protected drop(event: DragEvent): void {
    event.preventDefault();
    void this.add([...(event.dataTransfer?.files ?? [])], false);
  }

  private async add(files: File[], refocus: boolean): Promise<void> {
    if (!files.length) return;
    this.unreadable.set(false);
    this.reading.update((n) => n + 1);
    for (const file of files) {
      if (this.photos().length >= 3) break;
      try {
        const jpeg = await toJpeg(file);
        if (this.destroyRef.destroyed) return;
        if (this.photos().length < 3) this.photos.update((all) => [...all, { jpeg, url: URL.createObjectURL(jpeg) }]);
        this.clear('photos');
      } catch {
        this.unreadable.set(true);
      }
    }
    this.reading.update((n) => n - 1);
    // The box that had focus is now a picture: go on to the next box, or the last picture's Remove.
    if (refocus) this.focus(this.photos().length < 3 ? `sb-photo-${this.photos().length}` : 'sb-remove-2');
  }

  protected remove(index: number): void {
    URL.revokeObjectURL(this.photos()[index].url);
    this.photos.update((all) => all.filter((_, i) => i !== index));
    this.focus(`sb-photo-${this.photos().length}`);
  }

  private focus(id: string): void {
    afterNextRender(() => this.doc.getElementById(id)?.focus(), { injector: this.injector });
  }

  protected send(event: Event): void {
    event.preventDefault();
    if (this.sending() || this.reading()) return;
    const data = new FormData(event.target as HTMLFormElement);
    const text = (name: string) => String(data.get(name) ?? '').trim();
    const missing: Record<Field, boolean> = {
      planId: !this.chosen(),
      photos: !this.photos().length,
      rating: !this.rating(),
      story: !text('story'),
      displayName: !text('displayName'),
      mine: !data.has('mine'),
      mayShow: !data.has('mayShow'),
    };
    const wrong = (Object.keys(fields) as Field[]).filter((f) => missing[f]);
    this.errors.set(Object.fromEntries(wrong.map((f) => [f, fields[f].needs])));
    if (wrong.length) return this.focus(fields[wrong[0]].id);

    this.photos().forEach((p, i) => data.append('photos', p.jpeg, `photo-${i + 1}.jpg`));
    const link = this.buildLink();
    if (link) data.set('buildLink', link);
    const token = this.spam.take();
    if (token) data.set('turnstileToken', token);
    this.sending.set(true);
    this.problem.set('');
    this.api.sendBuild(data).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ message }) => {
        this.spam.remove();
        this.thanks.set(message);
        this.view.set('thanks');
        this.focus('sb-title');
      },
      error: ({ status, error }: HttpErrorResponse) => {
        if (status === 403) {
          this.spam.remove();
          this.view.set('none');
          this.focus('sb-title');
          return;
        }
        this.problem.set(error?.detail ?? "That didn't send. Try again.");
        this.sending.set(false);
        this.spam.again(token);
      },
    });
  }

  /** The address ST-19's link brought, while its plan is chosen; otherwise this device's saved build of the chosen plan. */
  private buildLink(): string | null {
    const asked = this.chosen() === this.query.get('plan') ? this.query.get('build') : null;
    const saved = this.builds.find((b) => b.planId === this.chosen());
    // As My plans links it: a build older than the plan's newest version names its own (CR-13).
    const version = saved && olderVersion(saved, this.listed.find((p) => p.id === saved.planId)?.version);
    const query = saved && [saved.query, version && `version=${version}`].filter(Boolean).join('&');
    const address = asked ?? (saved ? `/${saved.planId}/build${query ? `?${query}` : ''}` : null);
    if (!address) return null;
    try {
      return new URL(address, this.doc.baseURI).href;
    } catch {
      return null;
    }
  }

  /** What /resend does: the same request, the same answer for any address, the same error. */
  protected askForPlans(event: Event, email: string): void {
    event.preventDefault();
    if (this.askState() === 'sending' || this.askState() === 'done') return;
    this.askState.set('sending');
    this.api.plansBack(email).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.askState.set('done'),
      error: (error) => this.askState.set(error.status === 0 ? 'error' : 'done'),
    });
  }
}
