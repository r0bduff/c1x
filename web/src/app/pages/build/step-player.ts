import { Component, DestroyRef, ElementRef, afterNextRender, computed, inject, input, linkedSignal, output, signal, untracked, viewChild } from '@angular/core';
import type { ConfigureResponse, StepPicture } from '../../api/models';
import { ToolStore } from '../../viewer/tool-store';
import type { Label, StepScene, Tag } from '../../ink/step-scene';
import { PlanText } from '../../length/plan-text';
import { counted, lower, stepCards, type StepCard, type UseRow } from './build-data';

/**
 * The build steps, one to a screen (EP-Plan-Engine PE-D40): the words at the side, the drawing going together behind
 * them. Only its buttons move it. It names no plan and works for any whose steps describe their pictures.
 */
@Component({
  selector: 'app-step-player',
  imports: [PlanText],
  templateUrl: './step-player.html',
  styleUrl: './step-player.css',
  host: {
    '(document:keydown)': 'keyed($event)',
    '(pointerover)': '$event.pointerType === "mouse" && light(letterAt($event))',
    '(pointerleave)': 'light("")',
    '(click)': 'tapped($event)',
  },
})
export class StepPlayer {
  readonly result = input.required<ConfigureResponse>();
  /** The numbers of the steps already done. */
  readonly done = input.required<ReadonlySet<number>>();
  /** The address that writes to support about a step. */
  readonly report = input.required<(step: Pick<StepCard, 'number' | 'title'>) => string>();
  readonly finished = output<number>();
  /** The last step's Finish. */
  readonly end = output<void>();

  protected readonly cards = computed(() => {
    const { steps, hardware } = this.result();
    const name = new Map(hardware.map((h) => [h.code, h.name]));
    return stepCards(this.result()).steps.map((card) => {
      const step = steps.find((s) => s.number === card.number)!;
      return {
        ...card,
        lines: step.lines ?? [],
        tip: step.tip,
        key: step.picture?.key,
        crosses: crosses(step.picture),
        uses: merged([...card.uses, ...props(step.picture, card.uses)])
          .map((u) => ({ letter: u.letter, text: counted(u.count, (u.letter ? lower(u.name) : u.name).replace(/ \d+$/, '')) })),
        screws: (step.hardwareCodes ?? []).map((code) => (name.get(code) ?? code) + (step.hardwareCounts?.[code] ? ` × ${step.hardwareCounts[code]}` : '')),
      };
    });
  });
  protected readonly phases = computed(() => {
    const cards = this.cards();
    return [...new Set(cards.map((c) => c.phaseLabel))].map((label) => {
      const mine = cards.filter((c) => c.phaseLabel === label);
      return { label, first: cards.indexOf(mine[0]), done: mine.every((c) => this.done().has(c.number)) };
    });
  });
  /** Which step is on the screen: the first one not done, to begin with. */
  protected readonly at = linkedSignal(() => {
    const cards = this.cards();
    return Math.max(0, cards.findIndex((c) => !untracked(this.done).has(c.number)));
  });
  protected readonly step = computed(() => this.cards()[this.at()]);
  /** A step that fastens the build to the wall goes on only once it's in the studs. */
  protected readonly inStuds = linkedSignal(() => !this.step().anchor || untracked(this.done).has(this.step().number));

  protected readonly tags = signal<Tag[]>([]);
  protected readonly labels = signal<Label[]>([]);
  protected readonly moving = signal(false);
  protected readonly crowded = signal(false);
  protected readonly lit = signal('');
  protected readonly noDrawing = signal(false);

  private readonly tools = inject(ToolStore);
  private readonly root = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly card = viewChild.required<ElementRef<HTMLElement>>('card');
  private readonly track = viewChild.required<ElementRef<HTMLElement>>('track');
  private readonly list = viewChild.required<ElementRef<HTMLDialogElement>>('list');
  private readonly still = matchMedia('(prefers-reduced-motion: reduce)').matches;
  private scene?: StepScene;
  private gone = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      this.scene?.dispose();
    });
    afterNextRender(() => {
      this.middle(true);
      void this.draw();
    });
  }

  private async draw(): Promise<void> {
    try {
      const { canDrawInk } = await import('../../ink/ink-stage');
      if (!canDrawInk()) throw new Error('no 3D');
      const { createStepScene } = await import('../../ink/step-scene');
      await document.fonts?.ready;
      if (this.gone) return;
      this.scene = createStepScene(this.canvas().nativeElement, this.result(), this.at(), {
        still: this.still,
        tool: (id) => this.tools.get(id),
        room: () => this.room(),
        rest: (at) => {
          this.moving.set(!at);
          if (at) this.crowded.set(this.scene!.crowded(this.at()));
          this.tags.set(at?.tags ?? []);
          this.labels.set(at?.labels ?? []);
        },
      });
      const { parts, steps } = this.result();
      await this.tools.loadAll([...parts, ...steps.flatMap((s) => s.picture?.props ?? [])]);
      if (!this.gone) this.scene.redraw();
    } catch {
      if (!this.gone) this.noDrawing.set(true);
    }
  }

  /** The drawing fills what the words leave free: beside them, or above the card on a phone. */
  private room() {
    const { clientWidth: w, clientHeight: h } = this.canvas().nativeElement;
    const card = this.card().nativeElement;
    if (innerWidth <= 900) return { l: 30, r: w - 30, t: 74, b: Math.max(200, h - card.offsetHeight - 26) };
    return { l: card.offsetLeft + card.offsetWidth + w * 0.05, r: w * 0.955, t: h * 0.15, b: h * 0.9 };
  }

  go(to: number): void {
    this.at.set(to);
    this.lit.set('');
    // The new words are in place before the drawing is fitted around them: a phone's card has its own height each step.
    setTimeout(() => {
      if (this.gone) return;
      this.card().nativeElement.scrollTop = 0;
      if (innerWidth <= 900) this.scene?.refit();
      this.scene?.go(to);
      this.crowded.set(this.scene?.crowded(to) ?? false);
      this.middle(false);
    });
    this.root.scrollIntoView({ behavior: this.still ? 'instant' : 'smooth' });
  }
  /** Where the builder left off. */
  resume(): void {
    this.go(Math.max(0, this.cards().findIndex((c) => !this.done().has(c.number))));
  }

  protected next(): void {
    if (!this.inStuds()) return;
    const last = this.at() === this.cards().length - 1;
    this.finished.emit(this.step().number);
    if (last) this.end.emit();
    else this.go(this.at() + 1);
  }

  /** No room for every phase: the row keeps the one you are on in the middle, and stops at its ends. */
  private middle(jump: boolean): void {
    const track = this.track().nativeElement;
    const now = track.querySelector<HTMLElement>('[aria-current]');
    if (now) track.scrollTo({ left: now.offsetLeft + now.offsetWidth / 2 - track.clientWidth / 2, behavior: jump || this.still ? 'instant' : 'smooth' });
    this.ends();
  }
  protected ends(): void {
    const track = this.track().nativeElement;
    const over = track.scrollWidth - track.clientWidth;
    track.style.setProperty('--l', track.scrollLeft > 1 ? '44px' : '0px');
    track.style.setProperty('--r', over - track.scrollLeft > 1 ? '44px' : '0px');
  }

  protected all(): void {
    this.list().nativeElement.showModal();
  }
  protected pick(to: number): void {
    this.list().nativeElement.close();
    this.go(to);
  }

  protected letterAt(event: Event): string {
    return (event.target as HTMLElement).closest<HTMLElement>('[data-letter]')?.dataset['letter'] ?? '';
  }
  protected light(letter: string): void {
    if (letter === this.lit()) return;
    this.lit.set(letter);
    this.scene?.light(letter);
  }
  /** Touch and the keyboard turn a letter on and off; a mouse only points at it. */
  protected tapped(event: Event): void {
    const letter = this.letterAt(event);
    const byMouse = (event as PointerEvent).pointerType === 'mouse' && (event as MouseEvent).detail > 0;
    if (!byMouse) this.light(letter && letter !== this.lit() ? letter : '');
  }
  protected keyed(event: Event): void {
    const { key, altKey, metaKey, ctrlKey } = event as KeyboardEvent;
    const { top, bottom } = this.root.getBoundingClientRect();
    if (altKey || metaKey || ctrlKey || top > 60 || bottom < innerHeight * 0.9 || this.list().nativeElement.open) return;
    if ((event.target as HTMLElement).closest('input, select, textarea')) return;
    if (key === 'ArrowRight') this.next();
    if (key === 'ArrowLeft' && this.at() > 0) this.go(this.at() - 1);
  }
}

/** Things with no letter and the same name are one row, such as two sizes of battery pack. */
const merged = (rows: UseRow[]) => rows.reduce<UseRow[]>((out, row) => {
  const same = row.letter ? undefined : out.find((o) => !o.letter && o.name === row.name);
  if (!same) return [...out, { ...row }];
  same.count += row.count;
  return out;
}, []);

/** Whether the lines a picture draws are all short, as crosses are. */
const crosses = (picture: StepPicture | null | undefined) =>
  !!picture?.marks.filter((m) => !m.measure && !m.dashed).every(({ from: a, to: b }) => Math.hypot(a.x - b.x, a.y - b.y, a.z - b.z) < 3);

/** The tools a picture brings for its step only, and any part the step doesn't name otherwise: a row for each kind. The rest is scenery. */
function props(picture: StepPicture | null | undefined, uses: UseRow[]) {
  const rows = new Map<string, { letter: string | null; name: string; count: number }>();
  for (const { letter = null, name, shape, stock } of picture?.props ?? []) {
    if (stock === 'drawn-only' && !letter) continue;
    if (shape !== 'tool' && (!letter || uses.some((u) => u.letter === letter))) continue;
    const row = rows.get(`${letter} ${name}`) ?? { letter, name, count: 0 };
    rows.set(`${letter} ${name}`, { ...row, count: row.count + 1 });
  }
  return rows.values();
}
