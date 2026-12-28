import { Component, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { PlansService } from '../../core/plans.service';
import { PlanText } from '../../length/plan-text';
import { NextPlan } from '../../plans/next-plan';
import { SizeCard } from '../../settings/size-card';
import { Receipt } from '../../shopping/receipt';
import { counted, lower } from '../build/build-data';
import { NotFound } from '../not-found/not-found';
import { InkDrawing } from './ink-drawing';
import { PlanPage } from './plan';
import type { AssemblyRow } from './plan-top';
import { TakeIt } from './take-it';

/**
 * The plan page of a plan whose steps describe their own pictures (PE-D40, SS-D28): the same page as `PlanPage`, which
 * holds everything it does, drawn in ink. A paid plan shows its overall sizes, letters and shopping list before it is
 * purchased. It names no plan.
 */
@Component({
  selector: 'app-drawn-plan',
  imports: [InkDrawing, NextPlan, NotFound, PlanText, Receipt, RouterLink, SizeCard, TakeIt],
  templateUrl: './drawn-plan.html',
  styleUrl: './drawn-plan.css',
})
export class DrawnPlan extends PlanPage {
  private readonly allPlans = inject(PlansService);
  protected readonly big = viewChild<InkDrawing>('bigModel');
  private readonly sizeCard = viewChild<ElementRef<HTMLElement>>('size');
  private readonly named = viewChild<ElementRef<HTMLElement>>('named');
  private readonly body = viewChild<ElementRef<HTMLElement>>('body');
  /** Options are out of sight under the price. */
  protected readonly below = signal(false);

  protected readonly facts = computed(() => {
    const cell = (key: string) => this.glance().find((c) => c.key === key)?.value ?? '';
    return [this.priceText() ? `${this.priceText().replace(/\.00$/, '')} plan` : 'Free plan', cell('skill'), cell('time')].filter(Boolean).map((f) => f + '.').join(' ');
  });
  protected readonly numbers = computed(() => {
    const values = (this.result()?.summary ?? []).flatMap((v) => (v.kind === 'single' ? [v] : []));
    return [
      // Before a plan is purchased, only the plan's headline sizes.
      ...values.filter((v) => v.unit === 'in' && (v.isHeadline || !this.preview())).map((v) => ({ name: v.label, text: v.text })),
      ...values.filter((v) => v.showInHolds).map((v) => ({ name: 'Holds', text: `${v.text} ${v.label.toLowerCase()}` })),
    ];
  });
  /** The parts, those one sentence of the plan is about together. */
  protected readonly together = computed(() => {
    const groups = new Map<string, AssemblyRow[]>();
    for (const row of this.assembly()) groups.set(row.text ?? row.letter, [...(groups.get(row.text ?? row.letter) ?? []), row]);
    return [...groups.values()].map((rows) => ({ rows, text: rows[0].text, names: rows.map((r) => counted(r.count, lower(r.name))).join(', ') }));
  });
  /** What paying for the plan gives you, counted at this size. */
  protected readonly inside = computed(() => {
    const r = this.result();
    if (!r) return [];
    const bought = (kind: string) => r.buyList.filter((b) => b.kind === kind).reduce((n, b) => n + b.count, 0);
    const [sheets, boards] = [bought('sheet'), bought('board')];
    const layouts = [sheets && counted(sheets, 'sheet'), boards && counted(boards, 'board')].filter(Boolean).join(' and ');
    return [
      { figure: r.parts.filter((p) => p.role === 'cut').length, text: 'Parts to cut, lettered to the 3D model' },
      { figure: sheets + boards, text: `Cutting layouts, for ${layouts}` },
      { figure: r.steps.length, text: 'Build steps, in order, each one drawn' },
      { figure: 'PDF', text: 'All of it, ready to print' },
      { figure: 'Forever', text: 'Yours to keep, and resize anytime' },
    ];
  });
  /** The heights the plan's own front view marks, from the summary table it names. */
  protected readonly heights = computed(() => {
    const marks = this.views().find((v) => v.heightMarks)?.heightMarks;
    const table = (this.result()?.summary ?? []).find((v) => v.kind === 'table' && v.key === marks?.table);
    if (!marks || table?.kind !== 'table') return [];
    const column = table.columns.indexOf(marks.column);
    return table.rows.flatMap((row) => {
      const cell = row[column];
      return cell?.kind === 'number' ? [{ y: cell.value, text: cell.text }] : [];
    });
  });
  protected readonly lit = signal<string[]>([]);
  protected readonly saying = signal('');
  protected readonly copied = signal('');
  private readonly list = toSignal(this.allPlans.plans$, { initialValue: [] });
  protected readonly others = computed(() => this.list().filter((p) => p.status === 'live' && p.id !== this.planId()).slice(0, 3));

  constructor() {
    super();
    const title = inject(Title);
    effect(() => {
      if (this.page() !== 'missing' && this.name()) title.setTitle(`${this.name()} · Cut Once`);
    });
    effect((onCleanup) => {
      const body = this.body()?.nativeElement;
      if (!body || typeof ResizeObserver === 'undefined') return;
      const watch = new ResizeObserver(() => this.peek());
      watch.observe(body);
      watch.observe(body.firstElementChild!);
      onCleanup(() => watch.disconnect());
    });
  }

  protected peek(): void {
    const body = this.body()?.nativeElement;
    this.below.set(!!body && body.scrollHeight - body.clientHeight - body.scrollTop > 4);
  }

  protected point(rows: AssemblyRow[]): void {
    this.lit.set(rows.map((r) => r.letter));
  }

  /** The model fills what the name and the size card leave free. */
  protected readonly room = (host: HTMLElement) => {
    const { clientWidth: w, clientHeight: h } = host;
    const stage = host.getBoundingClientRect();
    const name = (this.named()?.nativeElement.getBoundingClientRect().bottom ?? stage.top) - stage.top;
    if (innerWidth <= 900) {
      const { top, heightText } = this.result()?.extent ?? {};
      return { l: 38 + 8 * (top?.text ?? heightText ?? '').length, r: w - 40, t: name + (top?.foot ? 48 : 16), b: h - 104 }; // the height's words stand to the left, a hung build's width above it
    }
    const card = (this.sizeCard()?.nativeElement.getBoundingClientRect().left ?? stage.right) - stage.left;
    return { l: Math.max(76, w * 0.075), r: card - Math.max(28, w * 0.035), t: Math.max(h * 0.32, name + 18), b: h - 128 };
  };

  protected async copy(): Promise<void> {
    try {
      const url = new URL(location.href);
      url.searchParams.delete('session_id');
      url.hash = '';
      await navigator.clipboard.writeText(url.href);
      this.copied.set('Copied');
    } catch {
      this.copied.set('Copy it from the address bar');
    }
    setTimeout(() => this.copied.set(''), 2200);
  }
}
