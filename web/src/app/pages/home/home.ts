import { Component, ElementRef, computed, inject, linkedSignal, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subject, catchError, forkJoin, map, of, switchMap } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import type { ConfigureResponse, PlanInput } from '../../api/models';
import { PlansService } from '../../core/plans.service';
import { PlanDrawing } from '../../drawing/plan-drawing';
import { Length } from '../../length/length';
import { PartsViewer } from '../../viewer/parts-viewer';
import { TIP_URL } from '../../about/tip-url';

type NumberInput = Extract<PlanInput, { type: 'number' }>;

/** The build on screen and the value of the resize input that made it. */
interface Shown {
  answer: ConfigureResponse;
  value: number;
}

/** A drag counts at least this many pixels to a step, so a build turned nearly edge-on can't make it jumpy. */
const MIN_STEP_PX = 24;
/** Pixels to a step when the viewer can't say (it isn't drawn). */
const FALLBACK_STEP_PX = 100;

/** The answer when it has a model to draw (MV-D5: an invalid or empty answer is no model). */
function buildOf(answer: ConfigureResponse | null): ConfigureResponse | null {
  return answer && answer.outcome === 'ok' && answer.parts.length > 0 && answer.extent ? answer : null;
}

interface ShopItem {
  letter: string;
  title: string;
  text: string;
}

/** An approved "Show us your build" submission. None exist yet, so the strip shows a "Be the first" card. */
export interface BuildStory {
  name: string; // "First name L."
  plan: string;
  size: string; // "5 × 5"
  quote: string;
  rating: number;
  photoUrl: string;
}

/**
 * Home page. The opener (EP-Home-and-About/ST-04) shows the first live plan's default build, drawn by the generic
 * viewer, with an orange handle on its right edge that resizes it: the plan's first number input in schema order
 * (the tote wall's Bays). Nothing here names a plan or an input; every name, limit and number comes from the plan's
 * description and the engine's answers.
 */
@Component({
  selector: 'app-home',
  imports: [RouterLink, PartsViewer, PlanDrawing, Length],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  private readonly api = inject(PlansApi);
  private readonly plans = inject(PlansService);

  /**
   * The first live plan, its description and its default build. Undefined while loading; null when the list is
   * empty or the default build can't be drawn. A description that didn't load only costs the handle.
   */
  protected readonly setup = toSignal(
    this.plans.plans$.pipe(
      switchMap((list) => {
        const plan = list.find((p) => p.status === 'live');
        return plan
          ? forkJoin({
              plan: of(plan),
              detail: this.api.get(plan.id).pipe(catchError(() => of(null))),
              first: this.plans.defaultBuild(plan.id).pipe(map(buildOf)),
            })
          : of(null);
      }),
      map((s) => (s?.first ? { plan: s.plan, detail: s.detail, first: s.first } : null)),
    ),
  );
  /** What the handle resizes: the plan's first number input in schema order. */
  protected readonly input = computed(
    () => this.setup()?.detail?.inputs.find((i): i is NumberInput => i.type === 'number') ?? null,
  );
  /** The build on screen. A new value only lands here once the engine has answered it. */
  protected readonly shown = linkedSignal((): Shown | null => {
    const setup = this.setup();
    const input = this.input();
    return setup ? { answer: setup.first, value: input ? Number(setup.first.inputs[input.key]) : NaN } : null;
  });
  /** The value last asked for, which runs ahead of `shown` while the engine answers. */
  private readonly want = linkedSignal(() => this.shown()?.value ?? NaN);
  private readonly asks = new Subject<number>();

  private readonly viewer = viewChild(PartsViewer);
  private readonly stage = viewChild.required<ElementRef<HTMLElement>>('stage');
  /** No 3D (EP-Drawings/ST-01 stands in): the plan's front view of its default build, when it declares one. */
  protected readonly drawing = computed(() => {
    const setup = this.setup();
    if (!setup || !this.viewer()?.cannotDraw()) return null;
    const views = setup.detail?.views ?? [];
    const view = views.find((v) => v.direction === 'front') ?? views[0];
    return view ? { view, answer: setup.first } : null;
  });
  /** The handle's slider values, while there is a model to resize. */
  protected readonly slider = computed(() => {
    const input = this.input();
    const shown = this.shown();
    if (!input || !shown || this.viewer()?.cannotDraw()) return null;
    const width = shown.answer.extent!.widthText.replace(/"$/, ' in'); // read out as inches
    return { input, value: shown.value, text: `${shown.value} ${input.label.toLowerCase()}, ${width} wide` };
  });

  /** The 3D model can't run: the flat drawing stands in. */
  protected readonly noGl = computed(() => !!this.viewer()?.cannotDraw());
  protected readonly hovered = signal(false);
  protected readonly focused = signal(false);
  private readonly dragging = signal(false);
  /** The sway holds still while the handle is in use. */
  protected readonly paused = computed(() => this.hovered() || this.focused() || this.dragging());
  private drag: { x: number; from: number; perStep: number } | null = null;
  /** The caption's lead: two spaces after the number, which a template would collapse to one. */
  protected readonly figure = 'Fig. 1  ';

  protected readonly shopItems: ShopItem[] = [
    {
      letter: 'A',
      title: 'Cut list',
      text: 'Every board, every length, to the nearest 1/16 in. Grouped so you make each saw setting once.',
    },
    {
      letter: 'B',
      title: 'Shopping list',
      text: 'How many 2x4s to buy at the lengths your store stocks.',
    },
    {
      letter: 'C',
      title: 'Build steps',
      text: 'Numbered assembly steps that match the model, part for part.',
    },
    {
      letter: 'D',
      title: 'Share link',
      text: 'Your settings live in the URL. Send it and they get your exact build.',
    },
  ];

  /** Approved builds only, from moderation (not built yet). Never seed fake reviews. */
  protected readonly builds: BuildStory[] = [];
  /** The strip scrolls once there are enough cards to fill a row; below that it shows "Be the first". */
  protected readonly rolling = this.builds.length >= 3;

  protected readonly tipUrl = TIP_URL;

  constructor() {
    // Each new value asks the shared data service for that build. switchMap keeps only the latest, so an older answer
    // that arrives late never replaces a newer one; a value already asked for comes straight from the service's copy.
    this.asks
      .pipe(
        switchMap((value) => this.buildFor(value).pipe(map((answer) => buildOf(answer)))),
        takeUntilDestroyed(),
      )
      .subscribe((answer) => {
        const input = this.input();
        // A failed or invalid answer leaves the build on screen and puts the handle's value back to match it.
        if (answer && input) this.shown.set({ answer, value: Number(answer.inputs[input.key]) });
        else this.want.set(this.shown()!.value);
      });
  }

  /** The build for a value of the resize input, the rest at their defaults. */
  private buildFor(value: number) {
    const { plan, first } = this.setup()!;
    const key = this.input()!.key;
    return value === Number(first.inputs[key])
      ? this.plans.defaultBuild(plan.id)
      : this.plans.buildWith(plan.id, { [key]: String(value) });
  }

  /** Asks for the nearest allowed value to `to`. */
  protected setValue(to: number, input: NumberInput): void {
    const snapped = input.min + Math.round((to - input.min) / input.step) * input.step;
    const value = Number(Math.min(input.max, Math.max(input.min, snapped)).toFixed(4));
    if (value === this.want()) return;
    this.want.set(value);
    this.asks.next(value);
  }

  protected key(e: KeyboardEvent, input: NumberInput): void {
    const at = this.want();
    const to = {
      ArrowRight: at + input.step,
      ArrowUp: at + input.step,
      ArrowLeft: at - input.step,
      ArrowDown: at - input.step,
      PageUp: at + 2 * input.step,
      PageDown: at - 2 * input.step,
      Home: input.min,
      End: input.max,
    }[e.key];
    if (to === undefined) return;
    e.preventDefault();
    this.setValue(to, input);
  }

  /** A drag counts one step for each bay width of the build on screen, measured when it starts. */
  protected down(e: PointerEvent): void {
    if (e.button !== 0) return;
    (e.currentTarget as HTMLElement).setPointerCapture(e.pointerId);
    const edge = this.viewer()?.edge();
    const bay = edge ? edge.width / (this.shown()!.value || 1) : FALLBACK_STEP_PX;
    this.drag = { x: e.clientX, from: this.want(), perStep: Math.max(bay, MIN_STEP_PX) };
    this.dragging.set(true);
  }

  protected move(e: PointerEvent, input: NumberInput): void {
    if (!this.drag) return;
    const steps = Math.round((e.clientX - this.drag.x) / this.drag.perStep);
    this.setValue(this.drag.from + steps * input.step, input);
  }

  protected release(): void {
    this.drag = null;
    this.dragging.set(false);
  }

  /** The width the no-3D drawing may use: the model area, up to a sensible size. */
  protected drawingWidth(): number {
    return Math.min(this.stage().nativeElement.clientWidth || 340, 560);
  }

  protected stars(rating: number): string {
    return '★'.repeat(rating);
  }
}
