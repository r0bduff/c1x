import { Component, DestroyRef, ElementRef, Injector, afterNextRender, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom, forkJoin } from 'rxjs';
import type { ConfigureResponse, PlanSummary } from '../../api/models';
import { formatMoney } from '../../core/format-money';
import { PlansService } from '../../core/plans.service';
import { PlanPicture } from '../../plans/plan-picture';
import { ToolStore } from '../../viewer/tool-store';

/** The plan the page's story is about, and its two sizes. The captions say them too. */
const STAR = 'tote-wall';
const SIZES: [Record<string, string>, Record<string, string>] = [{ bays: '4', rows: '5' }, { bays: '6', rows: '4' }];

const drawable = (answer: ConfigureResponse | null) => (answer?.outcome === 'ok' && answer.parts.length ? answer.parts : null);

/**
 * Home (EP-Home-and-About HA-D20): scrolling takes one ink-drawn tote wall through what a plan gives you, then steps back
 * to every plan on the site. Prices and names come from the plan list and every part from the engine. A browser that can't
 * draw it, or an answer that didn't come, gets the same words with pictures.
 */
@Component({
  selector: 'app-home',
  imports: [RouterLink, PlanPicture],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  private readonly plans = inject(PlansService);
  private readonly tools = inject(ToolStore);
  private readonly injector = inject(Injector);
  private readonly root = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** Every plan, the story's first. Empty when the list failed. */
  protected readonly list = toSignal(this.plans.plans$);
  protected readonly all = computed(() => [...(this.list() ?? [])].sort((a, b) => +(b.id === STAR) - +(a.id === STAR)));
  /** With one plan there is nothing to step back to, and no price to name. */
  protected readonly several = computed(() => this.all().length > 1);
  protected readonly lowest = computed(() => {
    const prices = this.all().flatMap((p) => (p.access === 'paid' && p.priceNowCents != null ? [p.priceNowCents] : []));
    return prices.length ? this.dollars(Math.min(...prices)) : '';
  });

  /** No drawing: the words and pictures, one under the other. */
  protected readonly plain = signal(false);
  /** The plans standing along the wall on the last slide, once each has its drawing. */
  protected readonly shelf = signal<PlanSummary[]>([]);
  private readonly at = signal(0);
  protected readonly middle = computed((): PlanSummary | undefined => this.shelf()[this.at()]);

  private scene?: ReturnType<typeof import('./home-scene').createHomeScene>;
  private gone = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      this.scene?.dispose();
    });
    afterNextRender(() => void this.draw());
  }

  protected path(plan: PlanSummary): string {
    return this.plans.pagePath(plan);
  }

  protected price(plan: PlanSummary): string {
    return plan.access === 'free' ? 'Free' : plan.priceNowCents == null ? '' : this.dollars(plan.priceNowCents);
  }

  /** "$5", and "$7.50" only when there are cents to say. */
  private dollars(cents: number): string {
    return formatMoney(cents).replace(/\.00$/, '');
  }

  private async draw(): Promise<void> {
    try {
      const { canDrawInk } = await import('../../ink/ink-stage');
      if (!canDrawInk()) throw new Error('no 3D');
      // The words are up already; the drawing's code and the engine's answers come together.
      const [{ createHomeScene }, list, answers] = await Promise.all([
        import('./home-scene'),
        firstValueFrom(this.plans.plans$),
        firstValueFrom(forkJoin(SIZES.map((inputs) => this.plans.buildWith(STAR, inputs)))),
      ]);
      const [first, second] = answers.map(drawable);
      if (this.gone) return;
      if (!first || !second || !list.length) throw new Error('no parts');
      this.scene = createHomeScene({
        root: this.root.querySelector<HTMLElement>('main')!,
        walls: [first, second],
        shelf: this.several(),
        still: matchMedia('(prefers-reduced-motion: reduce)').matches,
        near: () => void this.fillShelf(),
        name: (index) => this.at.set(index),
      });
    } catch {
      if (!this.gone) this.plain.set(true);
    }
  }

  /**
   * Fetches the other plans one after another, so a phone never builds them all at once. One that can't be drawn is left out.
   * shortcut: the last slide waits for all of them, split by nearness when the list passes about ten plans.
   */
  private async fillShelf(): Promise<void> {
    const all = this.all();
    const ready: PlanSummary[] = [];
    const builds: { parts: ConfigureResponse['parts']; tool: (id: string) => ReturnType<ToolStore['get']> }[] = [];
    for (const plan of all.slice(1)) {
      const parts = drawable(await firstValueFrom(this.plans.defaultBuild(plan.id)));
      if (!parts) continue;
      await Promise.all(parts.flatMap((p) => (p.shape === 'tool' && p.tool ? [this.tools.load(p.tool)] : [])));
      ready.push(plan);
      builds.push({ parts, tool: (id) => this.tools.get(id) });
    }
    if (this.gone || !ready.length) return;
    this.shelf.set([all[0], ...ready]);
    afterNextRender(() => this.scene?.addPlans(builds), { injector: this.injector });
  }
}
