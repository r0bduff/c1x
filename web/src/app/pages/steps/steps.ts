import { Component, DestroyRef, computed, effect, inject, linkedSignal, signal, untracked, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { CoffeeCard } from '../../about/coffee-card';
import { STEPS_SAMPLE } from '../../drafts/samples/steps';
import { PartsViewer } from '../../viewer/parts-viewer';
import type { ViewerPreset } from '../../viewer/viewer-types';
import { NotFound } from '../not-found/not-found';
import { stepCards } from '../build/build-data';
import { injectBuildSource } from '../build/build-source';

/** The browser's Screen Wake Lock, which the DOM typings here may not have. */
interface WakeLockSentinelLike {
  release(): Promise<void>;
}

/** A swipe is this far sideways (px), and clearly more sideways than up or down. */
const SWIPE = 50;

/**
 * The step player (EP-Builds-and-Guide/ST-03): `/:planId/build/steps`, one step of the configure response per screen with
 * the model at that step. It makes the build page's call from the same address and names no plan. Saving progress and
 * garage mode are ST-04.
 */
@Component({
  selector: 'app-steps',
  imports: [RouterLink, PartsViewer, NotFound, CoffeeCard],
  templateUrl: './steps.html',
  styleUrl: './steps.css',
})
export class StepsPage {
  private readonly source = injectBuildSource();
  private readonly viewer = viewChild(PartsViewer);
  protected readonly page = this.source.page;
  protected readonly result = this.source.result;
  protected readonly planId = this.source.planId;
  protected readonly name = this.source.name;
  protected readonly query = this.source.query;
  protected readonly stamp = this.source.stamp;

  /** The captioned steps in phases; outside production a response without captions shows the sample, as the build page does. */
  protected readonly guide = computed(() => {
    const live = stepCards(this.result());
    return live.steps.length || !this.source.health.showDrafts() ? live : stepCards(this.result(), STEPS_SAMPLE);
  });
  protected readonly steps = computed(() => this.guide().steps);
  /** Which step shows; one past the last is the finished screen. A new build starts again at the first. */
  protected readonly at = linkedSignal<unknown, number>({ source: this.steps, computation: () => 0 });
  protected readonly finished = computed(() => this.at() >= this.steps().length);
  protected readonly step = computed(() => this.steps()[this.at()]);
  /** "Show finished" is on: the whole build, not the build up to this step. */
  protected readonly showAll = signal(false);
  protected readonly parts = computed(() => (this.finished() || this.showAll() ? (this.result()?.parts ?? []) : (this.step()?.still ?? [])));
  protected readonly label = computed(() => `Step ${this.at() + 1} of ${this.steps().length}`);
  /** Said to screen readers each time the screen changes. */
  protected readonly announce = computed(() => (this.finished() ? `Finished: your ${this.name()}` : `${this.label()}: ${this.step()?.title}`));
  protected readonly phases = computed(() =>
    this.guide().phases.map((p) => {
      const first = this.steps().findIndex((s) => s.phaseId === p.id);
      const done = this.steps().filter((s, i) => s.phaseId === p.id && i < this.at()).length;
      return { ...p, first, done, current: this.step()?.phaseId === p.id };
    }),
  );
  protected readonly view = signal<ViewerPreset | null>(null);
  /** The viewer says it can't draw (no WebGL): the card still lists each step's parts. */
  protected readonly noModel = computed(() => !!this.viewer()?.cannotDraw());
  protected readonly nextBuilds = toSignal(
    this.source.plans.plans$.pipe(map((list) => list.filter((p) => p.status === 'live' && p.access === 'paid').slice(0, 2))),
    { initialValue: [] },
  );

  private lock?: WakeLockSentinelLike;
  private gone = false;
  private touch?: { x: number; y: number };
  private lastPointer = '';

  constructor() {
    const title = inject(Title);
    effect(() => {
      const page = this.page();
      title.setTitle(page === 'missing' ? 'Page not found · C1X' : this.name() ? `Step player: ${this.name()} · C1X` : 'C1X');
    });

    // A turntable that keeps spinning while someone reads is no use on a stand: start on the three-quarter view, still.
    let turned: PartsViewer | undefined;
    effect(() => {
      const viewer = this.viewer(); // there once the build has loaded
      if (viewer && viewer !== turned) untracked(() => viewer.setView('iso'));
      turned = viewer;
    });

    // Screen Wake Lock (req 5): held while the player shows and the tab is visible, let go otherwise. No support: nothing happens.
    const wakeLock = (navigator as Navigator & { wakeLock?: { request(type: 'screen'): Promise<WakeLockSentinelLike> } }).wakeLock;
    const hold = () => {
      if (!wakeLock || this.lock || this.gone || document.visibilityState !== 'visible' || !this.guide().steps.length) return;
      wakeLock
        .request('screen')
        .then((sentinel) => (this.gone || document.visibilityState !== 'visible' ? void sentinel.release() : (this.lock = sentinel)))
        .catch(() => undefined); // refused (low battery, say): the screen may dim, the player works
    };
    const letGo = () => {
      void this.lock?.release();
      this.lock = undefined;
    };
    const onVisible = () => (document.visibilityState === 'visible' ? hold() : letGo());
    document.addEventListener('visibilitychange', onVisible);
    effect(() => (this.guide().steps.length ? hold() : undefined));
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      document.removeEventListener('visibilitychange', onVisible);
      letGo();
    });
  }

  protected go(to: number): void {
    this.at.set(Math.min(Math.max(to, 0), this.steps().length));
    this.showAll.set(false);
  }

  protected onKey(e: KeyboardEvent): void {
    if (e.altKey || e.ctrlKey || e.metaKey || !this.steps().length) return;
    if (e.target instanceof Element && e.target.closest('input, textarea, select')) return;
    if (e.key === 'ArrowRight') this.go(this.at() + 1);
    else if (e.key === 'ArrowLeft') this.go(this.at() - 1);
  }

  protected swipeStart(e: PointerEvent): void {
    this.touch = { x: e.clientX, y: e.clientY };
  }

  protected swipeCancel(): void {
    this.touch = undefined;
  }

  protected swipeEnd(e: PointerEvent): void {
    const from = this.touch;
    this.touch = undefined;
    if (!from) return;
    const dx = e.clientX - from.x;
    if (Math.abs(dx) >= SWIPE && Math.abs(dx) > 1.5 * Math.abs(e.clientY - from.y)) this.go(this.at() + (dx < 0 ? 1 : -1));
  }

  protected show(preset: ViewerPreset | null): void {
    this.view.set(preset);
    this.viewer()?.setView(preset ?? 'iso');
  }

  /** "Show finished" holds while a mouse presses it and toggles for touch and the keyboard (req 3). */
  protected finishedDown(e: PointerEvent): void {
    this.lastPointer = e.pointerType;
    if (e.pointerType === 'mouse') this.showAll.set(true);
  }

  protected finishedUp(): void {
    if (this.lastPointer === 'mouse') this.showAll.set(false);
  }

  protected finishedClick(): void {
    if (this.lastPointer !== 'mouse') this.showAll.update((v) => !v);
    this.lastPointer = '';
  }
}
