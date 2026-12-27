import { Component, afterNextRender, computed, effect, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { PlanText } from '../../length/plan-text';
import { NextPlan } from '../../plans/next-plan';
import { NotFound } from '../not-found/not-found';
import { CodeTicket } from '../share-build/ticket';
import { boardRows, buyRows, counted, cutRows, lower, mailto, sheetRows, type BuyRow, type StepCard } from './build-data';
import { injectBuildSource } from './build-source';
import { injectSavedProgress } from './saved-progress';
import { StepPlayer } from './step-player';

/**
 * The build page of a plan whose steps describe their own pictures (PE-D40): `/:planId/build` with the checklist, the
 * cut list and the step player on one page. Every other plan keeps `BuildPage`. It names no plan.
 */
@Component({
  selector: 'app-drawn-build',
  imports: [CodeTicket, NextPlan, NotFound, PlanText, RouterLink, StepPlayer],
  templateUrl: './drawn-build.html',
  styleUrl: './drawn-build.css',
})
export class DrawnBuild {
  protected readonly source = injectBuildSource();
  private readonly progress = injectSavedProgress(this.source);
  private readonly player = viewChild(StepPlayer);

  protected readonly page = this.progress.page;
  protected readonly result = this.progress.result;
  protected readonly failedChecks = computed(() => (this.source.result() ? [] : (this.source.answer()?.checks ?? [])));
  protected readonly orderNumber = computed(() =>
    this.progress.me()?.plans.find((plan) => plan.planId === this.source.detail()?.id)?.orderNumber,
  );
  /** The plan's name, what it holds, its size and how long it takes. */
  protected readonly size = computed(() => {
    const r = this.result();
    const holds = r?.summary.find((v) => v.kind === 'single' && v.showInHolds);
    // The plan's own overall sizes: something it holds can stand taller.
    const overall = (r?.summary ?? []).flatMap((v) => (v.kind === 'single' && v.unit === 'in' ? [`${v.text} ${v.label.toLowerCase()}`] : [])).slice(0, 3);
    const people = Math.max(1, ...(r?.steps ?? []).map((s) => s.people ?? 1));
    return [
      this.source.name() + (holds?.kind === 'single' ? `, ${holds.text} ${holds.label.toLowerCase()}` : ''),
      overall.join(', '),
      (this.source.detail()?.time ?? '') + (people > 1 ? `, with ${people} people for some steps` : ''),
    ].filter(Boolean).map((s) => `${s}.`).join(' ');
  });

  protected readonly have = computed(() => new Set(this.progress.build()?.local().have));
  protected readonly done = computed(() => new Set(this.progress.build()?.local().done));
  protected readonly elsewhere = computed(() => this.progress.build()?.elsewhere());

  protected readonly lists = computed(() => {
    const rows = buyRows(this.result());
    const needed = (this.source.detail()?.tools ?? []).filter((t) => t.needed === 'required').map((t) => t.name);
    const tools: BuyRow[] = needed.length ? [{ id: 'tools', item: 'Tools', detail: needed.join(', '), qty: '' }] : [];
    return [
      { name: 'Lumber', rows: rows.filter((r) => r.id.startsWith('board:')) },
      { name: 'Hardware', rows: rows.filter((r) => r.id.startsWith('hardware:')) },
      { name: 'Tools', rows: tools },
    ].filter((list) => list.rows.length);
  });
  protected readonly ready = computed(() => {
    const rows = this.lists().flatMap((list) => list.rows);
    const got = rows.filter((r) => this.have().has(r.id)).length;
    return got === rows.length ? 'You have everything.' : `${got} of ${rows.length}`;
  });

  protected readonly cut = computed(() => cutRows(this.result()));
  protected readonly boards = computed(() => boardRows(this.result()));
  protected readonly sheets = computed(() => sheetRows(this.result()));
  protected readonly ripped = computed(() => this.boards().some((b) => b.rows.some((r) => r.pieces.some((p) => p.ripped))));
  protected readonly lit = signal<string | null>(null);
  protected readonly grain = signal<string | null>(null);

  protected readonly allDone = computed(() => !!this.result()?.steps.length && this.result()!.steps.every((s) => !s.caption || this.done().has(s.number)));
  /** The end of the page waits for the last step. */
  protected readonly ended = computed(() => {
    const last = this.result()?.steps.at(-1);
    return !last || this.done().has(last.number);
  });
  protected readonly offer = toSignal(this.source.plans.offer$, { initialValue: false });
  protected readonly counted = counted;
  protected readonly lower = lower;
  protected readonly address = () => window.location.href;

  constructor() {
    this.source.health.load();
    const title = inject(Title);
    effect(() => {
      const page = this.page();
      title.setTitle(page === 'missing' ? 'Page not found · Cut Once' : `${this.source.name() ? `Build guide: ${this.source.name()} · ` : ''}Cut Once`);
    });
    afterNextRender(async () => this.grain.set(`url(${(await import('../../ink/ink-style')).pineImage()})`));
  }

  protected toggle(id: string): void {
    const next = new Set(this.have());
    if (!next.delete(id)) next.add(id);
    this.progress.build()?.change({ have: [...next] });
  }

  protected finished(step: number): void {
    // The server refuses a position past the last step, and with it every later save.
    const last = Math.min(step + 1, this.result()!.steps.length);
    this.progress.build()?.change({ done: [...new Set([...this.done(), step])], last });
  }

  protected start(): void {
    this.player()?.resume();
  }

  protected toEnd(): void {
    const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
    setTimeout(() => document.getElementById('finish')?.scrollIntoView({ behavior: still ? 'instant' : 'smooth' }));
  }

  protected light(event: Event): void {
    this.lit.set((event.target as HTMLElement).closest<HTMLElement>('[data-letter]')?.dataset['letter'] ?? null);
  }

  protected readonly report = (step: Pick<StepCard, 'number' | 'title'>): string =>
    mailto(`${this.source.name()}, step ${step.number}`, `${this.address()}

Step ${step.number}: ${step.title}

What went wrong:
`);

  protected print(): void {
    window.print();
  }
}
