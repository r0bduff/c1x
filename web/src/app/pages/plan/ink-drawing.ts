import { Component, DestroyRef, ElementRef, afterNextRender, computed, effect, inject, input, output, signal, viewChild } from '@angular/core';
import type { ConfigureResponse } from '../../api/models';
import type { Kind, ModelScene, Place } from '../../ink/model-scene';
import type { StepScene } from '../../ink/step-scene';
import { PlanText } from '../../length/plan-text';
import { ToolStore } from '../../viewer/tool-store';
import type { Shot } from '../../ink/ink-stage';
import { canDrawInk } from '../../ink/can-draw-ink';

type Area = Pick<Shot, 'l' | 'r' | 't' | 'b'>;

/** One step while the build plays, and how long it rests at the end. */
const WATCH_MS = 1000;
const REST_MS = 1400;

/** A build in ink on the plan page: the big model, the front view with its measurements, or the parts pulled apart. It names no plan. */
@Component({
  selector: 'app-ink-drawing',
  imports: [PlanText],
  template: `
    <div class="canvas" #canvas role="img" [attr.aria-label]="label()"></div>
    @if (noDrawing()) {
      <p class="none">This browser can't draw in 3D. Every number on this page is still right.</p>
    }
    @if (!watching()) {
      @for (p of places(); track p.key) {
        @if (p.letter) {
          <span class="bub" [class.on]="lit().includes(p.text)" [style.left.px]="p.x" [style.top.px]="p.y" aria-hidden="true">{{ p.text }}</span>
        } @else {
          <span class="lab" [class]="p.side" [style.left.px]="p.x" [style.top.px]="p.y"><app-plan-text [text]="p.text" /></span>
        }
      }
    }
  `,
  styles: `
    :host { display: block; position: relative; overflow: hidden; }
    .canvas { position: absolute; inset: 0; }
    :host(.turns) .canvas { touch-action: pan-y; cursor: grab; }
    :host(.turns) .canvas:active { cursor: grabbing; }
    .none { position: absolute; left: 24px; right: 24px; top: 45%; text-align: center; }
    .lab { position: absolute; z-index: 2; font-weight: 600; font-size: clamp(13px, 1.2vw, 18px); white-space: nowrap; pointer-events: none; }
    :host(.big) .lab { font-size: clamp(17px, 1.5vw, 24px); }
    .above { transform: translate(-50%, calc(-100% - 4px)); }
    .below { transform: translate(-50%, 7px); }
    .left { transform: translate(calc(-100% - 6px), -50%); }
    .right { transform: translate(8px, -50%); }
    .bub { position: absolute; z-index: 2; width: 30px; height: 30px; margin: -15px 0 0 -15px; border-radius: 50%; background: var(--ink); color: var(--paper); font: 600 15px/30px var(--text); text-align: center; pointer-events: none; }
    .bub.on { background: var(--orange); color: var(--on-orange); }
  `,
  host: { '[class.turns]': 'kind() !== "front"', '[class.big]': 'kind() === "size"' },
})
export class InkDrawing {
  readonly kind = input.required<Kind>();
  readonly answer = input.required<ConfigureResponse>();
  readonly label = input.required<string>();
  /** Height marks for the front view. */
  readonly heights = input<{ y: number; text: string }[]>([]);
  /** The part letters being pointed at beside the drawing. */
  readonly lit = input<string[]>([]);
  /** The part of the drawing the build may fill; left out, most of it. */
  readonly room = input<(host: HTMLElement) => Area>();
  /** What the drawing is showing, in words, while the build plays. */
  readonly says = output<string>();

  protected readonly places = signal<Place[]>([]);
  protected readonly noDrawing = signal(false);
  readonly ready = signal(false);
  readonly apart = signal(false);
  readonly watching = signal(false);
  readonly zoom = signal(1);
  readonly moved = signal(false);
  /** The steps with a picture: a paid plan's preview has only a few. */
  private readonly shown = computed(() => this.answer().steps.filter((s) => s.picture));
  /** The first step that puts a part of the build in place: watching starts there, past the measuring and cutting. */
  readonly firstStep = computed(() => {
    const { parts } = this.answer();
    return this.shown().findIndex((s) => parts.some((p) => p.step === s.number));
  });

  private readonly tools = inject(ToolStore);
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly still = matchMedia('(prefers-reduced-motion: reduce)').matches;
  private scene?: ModelScene;
  private steps?: StepScene;
  private timer?: ReturnType<typeof setTimeout>;
  private gone = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      this.stop();
      this.scene?.dispose();
    });
    afterNextRender(() => void this.open());
    effect(() => {
      const [answer, heights] = [this.answer(), this.heights()];
      if (!this.ready() || !answer.extent) return;
      this.stop();
      this.scene!.set(answer, heights);
      // Its tools' own files are slower: the build is drawn first.
      if (answer.parts.some((p) => p.tool && !this.tools.get(p.tool))) {
        void this.tools.loadAll(answer.parts).then(() => {
          if (!this.gone && answer === this.answer()) this.scene!.set(answer, heights);
        });
      }
    });
  }

  private async open(): Promise<void> {
    try {
      if (!canDrawInk()) throw new Error('no 3D');
      const { createModelScene } = await import('../../ink/model-scene');
      await document.fonts?.ready;
      if (this.gone) return;
      this.scene = createModelScene(this.canvas().nativeElement, {
        kind: this.kind(),
        still: this.still,
        tool: (id) => this.tools.get(id),
        room: () => this.area(),
        drawn: ({ places, zoom, moved }) => {
          this.places.set(this.kept(places));
          this.zoom.set(zoom);
          this.moved.set(moved);
        },
      });
      this.ready.set(true);
    } catch {
      if (!this.gone) this.noDrawing.set(true);
    }
  }

  private area(): Area {
    const host = this.canvas().nativeElement;
    const room = this.room();
    if (room) return room(host);
    const { clientWidth: w, clientHeight: h } = host;
    if (this.kind() === 'apart') return { l: w * 0.07, r: w * 0.93, t: h * 0.08, b: h * 0.92 };
    const small = w < 520;
    return { l: small ? 86 : w * 0.15, r: w - (small ? 80 : w * 0.15), t: h * 0.08, b: h - (small ? 50 : 74) };
  }

  /** The big model's words turn and zoom with it: ones that leave the drawing are left out. */
  private kept(places: Place[]): Place[] {
    if (this.kind() !== 'size') return places;
    const w = this.canvas().nativeElement.clientWidth;
    return places.flatMap((p) => (p.x < 20 || p.x > w - 20 ? [] : [{ ...p, x: p.side === 'left' ? Math.max(p.x, 26 + 8 * p.text.length) : p.side === 'right' ? Math.min(p.x, w - 90) : p.x }]));
  }

  refit(): void {
    this.scene?.refit();
  }
  toggleApart(): void {
    this.stop();
    this.apart.update((a) => !a);
    this.scene?.apart(this.apart());
  }
  zoomBy(k: number): void {
    this.scene?.zoomBy(k);
  }
  reset(): void {
    this.scene?.reset();
  }

  /** "Watch it build": the build steps' own pictures, one after another, in the model's place. */
  async watch(): Promise<void> {
    if (this.watching()) return this.stop();
    const { createStepScene } = await import('../../ink/step-scene');
    if (this.gone || !this.scene) return;
    this.reset();
    if (this.apart()) this.toggleApart();
    this.watching.set(true);
    this.scene.hide(true);
    const first = this.shown().slice(this.firstStep());
    // A page with nothing on it comes before the first step, so its parts fly in like every other step's.
    const bare = { ...first[0], number: 0, worksOn: [], picture: { ...first[0].picture!, moves: [], marks: [], props: [], hides: [] } };
    const steps = [bare, ...first];
    let at = 1;
    const say = () => this.says.emit(`Step ${steps[at].number}. ${steps[at].title}`);
    this.steps = createStepScene(this.canvas().nativeElement, { ...this.answer(), steps }, 0, {
      still: this.still,
      tool: (id) => this.tools.get(id),
      ms: WATCH_MS,
      room: () => this.area(),
      rest: (there) => {
        if (!there) return;
        clearTimeout(this.timer);
        const last = at === steps.length - 1;
        this.timer = setTimeout(() => {
          if (last) {
            this.stop();
            if (this.answer().locked) this.says.emit('Get the plan for the instructions.');
            return;
          }
          at++;
          say();
          this.steps?.go(at);
        }, last || this.still ? REST_MS : 150);
      },
    });
    say();
    this.steps.go(at);
  }

  stop(): void {
    clearTimeout(this.timer);
    if (!this.steps) return;
    this.steps.dispose();
    this.steps = undefined;
    this.watching.set(false);
    if (!this.gone) {
      this.says.emit('');
      this.scene?.hide(false);
    }
  }
}
