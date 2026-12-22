import { Component, DestroyRef, ElementRef, computed, effect, inject, linkedSignal, signal, untracked, viewChild } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { money } from '../../shopping/shopping-state';
import { CoffeeCard } from '../../about/coffee-card';
import { STEPS_SAMPLE } from '../../drafts/samples/steps';
import { PartsViewer } from '../../viewer/parts-viewer';
import type { ViewerPreset } from '../../viewer/viewer-types';
import { NotFound } from '../not-found/not-found';
import { progressKey, stepCards } from '../build/build-data';
import { injectBuildSource } from '../build/build-source';
import { clearStored, injectGarage, readStored, updateStored } from '../build/progress';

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
  protected readonly money = money;
  private readonly source = injectBuildSource();
  private readonly viewer = viewChild(PartsViewer);
  private readonly player = viewChild<ElementRef<HTMLElement>>('player');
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
  private readonly key = computed(() => {
    const result = this.result();
    return result ? progressKey(result, this.query()) : null;
  });
  /** Step numbers finished on this device for this exact build; the build page shares them (ST-04 req 2). */
  private readonly done = linkedSignal<string | null, Set<number>>({
    source: this.key,
    computation: (key) => new Set(readStored(key).done ?? []),
  });
  private readonly firstUnfinished = computed(() => this.steps().findIndex((s) => !this.done().has(s.number)));
  /** The pick-up prompt: the first unfinished step, or null when nothing (or everything) is finished, or it was answered. */
  protected readonly resume = linkedSignal<unknown, number | null>({
    source: () => [this.steps(), this.key()],
    computation: () => {
      const first = untracked(this.firstUnfinished);
      return first >= 0 && untracked(this.doneCount) > 0 ? first : null;
    },
  });
  protected readonly doneCount = computed(() => this.steps().filter((s) => this.done().has(s.number)).length);
  protected readonly at = linkedSignal<unknown, number>({
    source: () => [this.steps(), this.key()],
    // With every step finished the player opens on the finished screen.
    computation: () => {
      const n = untracked(this.steps).length;
      return n && untracked(this.firstUnfinished) < 0 ? n : 0;
    },
  });
  protected readonly garage = injectGarage();
  protected readonly finished = computed(() => this.at() >= this.steps().length);
  protected readonly step = computed(() => this.steps()[this.at()]);
  protected readonly detail = this.source.detail;
  protected readonly ticked = computed(() => this.done().has(this.step()?.number ?? -1));
  /** An unticked anchoring step holds Next (ST-10); with the pick-up prompt open, Next only takes the offer. */
  protected readonly gated = computed(() => this.resume() === null && !!this.step()?.anchor && !this.ticked());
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
  protected readonly nextBuilds = this.source.nextBuilds;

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
        // A second request can land while the first is out: keep one lock, release the extra.
        .then((sentinel) => (this.gone || this.lock || document.visibilityState !== 'visible' ? void sentinel.release() : (this.lock = sentinel)))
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
    const at = Math.min(Math.max(to, 0), this.steps().length);
    this.at.set(at);
    this.resume.set(null);
    this.showAll.set(false);
    // Scrolled down to read the last step: start this one at its top (DF-007).
    const player = this.player()?.nativeElement;
    if (player && player.getBoundingClientRect().top < 0) player.scrollIntoView();
    const key = this.key();
    if (key) updateStored(key, { last: at });
  }

  /** Next finishes the step shown (req 2); with the pick-up prompt open it takes the offer instead. */
  protected next(): void {
    const prompt = this.resume();
    if (prompt !== null) return this.go(prompt);
    if (this.gated()) return;
    const step = this.step();
    if (step) this.finish(step.number, true);
    this.go(this.at() + 1);
  }

  protected finish(n: number, done: boolean): void {
    const next = new Set(this.done());
    if (done) next.add(n);
    else next.delete(n);
    this.done.set(next);
    const key = this.key();
    if (key) updateStored(key, { done: [...next] });
  }

  /** "Start over" (req 3): after a confirm, forget this build's progress and begin at step 1. */
  protected startOver(): void {
    if (!window.confirm('Clear the steps you have finished for this build and start at step 1?')) return;
    const key = this.key();
    if (key) clearStored(key);
    this.done.set(new Set());
    this.at.set(0);
    this.resume.set(null);
  }

  protected onKey(e: KeyboardEvent): void {
    if (e.altKey || e.ctrlKey || e.metaKey || !this.steps().length) return;
    if (e.target instanceof Element && e.target.closest('input, textarea, select')) return;
    if (e.key === 'ArrowRight') this.next();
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
    if (Math.abs(dx) >= SWIPE && Math.abs(dx) > 1.5 * Math.abs(e.clientY - from.y)) dx < 0 ? this.next() : this.go(this.at() - 1);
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
