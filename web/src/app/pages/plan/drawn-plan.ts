import { Component, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { PlansService } from '../../core/plans.service';
import { PlanText } from '../../length/plan-text';
import { NextPlan } from '../../plans/next-plan';
import { SizeCard } from '../../settings/size-card';
import { Receipt } from '../../shopping/receipt';
import { counted } from '../build/build-data';
import { NotFound } from '../not-found/not-found';
import { InkDrawing } from './ink-drawing';
import { PlanPage } from './plan';
import { TakeIt } from './take-it';

/**
 * The plan page of a plan whose steps describe their own pictures (PE-D40, SS-D28): the same page as `PlanPage`, which
 * holds everything it does, drawn in ink. It names no plan.
 * shortcut: it has no buying yet (every plan here so far is free); add it when a paid plan gets pictures.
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

  protected readonly facts = computed(() => {
    const cell = (key: string) => this.glance().find((c) => c.key === key)?.value ?? '';
    return [this.priceText() ? '' : 'Free plan', cell('skill'), cell('time')].filter(Boolean).map((f) => f + '.').join(' ');
  });
  protected readonly numbers = computed(() => {
    const [r, e] = [this.result(), this.result()?.extent];
    const holds = (r?.summary ?? []).flatMap((v) => (v.kind === 'single' && v.showInHolds ? [{ name: 'Holds', text: `${v.text} ${v.label.toLowerCase()}` }] : []));
    return e ? [{ name: 'Wide', text: e.widthText }, { name: 'Tall', text: e.heightText }, { name: 'Deep', text: e.depthText }, ...holds] : [];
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
  protected readonly lit = signal<string | null>(null);
  protected readonly saying = signal('');
  protected readonly copied = signal('');
  protected readonly counted = counted;
  private readonly list = toSignal(this.allPlans.plans$, { initialValue: [] });
  protected readonly others = computed(() => this.list().filter((p) => p.status === 'live' && p.id !== this.planId()).slice(0, 3));

  constructor() {
    super();
    const title = inject(Title);
    effect(() => {
      if (this.page() !== 'missing' && this.name()) title.setTitle(`${this.name()} · Cut Once`);
    });
  }

  /** The model fills what the name and the size card leave free. */
  protected readonly room = (host: HTMLElement) => {
    const { clientWidth: w, clientHeight: h } = host;
    const stage = host.getBoundingClientRect();
    const name = (this.named()?.nativeElement.getBoundingClientRect().bottom ?? stage.top) - stage.top;
    if (innerWidth <= 900) return { l: 62, r: w - 40, t: name + 16, b: h - 92 };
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
