import {
  Component,
  DestroyRef,
  computed,
  contentChild,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  linkedSignal,
  signal,
  untracked,
  viewChild,
  viewChildren,
} from '@angular/core';
import type { AssemblyStep, Axis, Extent, Part, Pivot, Slide, Vec3 } from '../api/models';
import { Length } from '../length/length';
import type { Dimension } from './framing';
import { MAX_ZOOM, MIN_ZOOM } from './orbit';
import type { PartsScene } from './parts-scene';
import { ToolStore } from './tool-store';
import { Move, ViewerLimit, ViewerMode, ViewerPose, ViewerPreset } from './viewer-types';

/** What the pop-up says about a pulled-out container: its name and its three sizes, as the API's texts. */
interface Popup {
  name: string;
  wide: string;
  deep: string;
  tall: string;
}

/**
 * Generic 3D parts viewer: give it the API's part list and it draws, assembles and spins the build.
 * It knows nothing about any plan (ADR 1): every shape, place, turn and look comes from the parts' own fields.
 * With no parts, or when told the load failed, it shows a quiet message and never draws stand-in geometry (MV-D5).
 *
 * The camera and the orange dimension lines follow the response's `extent` (the finished parts' overall size), and
 * each line is labelled with the extent's text for it (ST-06, ST-09): `hero` mode draws just the floor width line,
 * `drag` mode all three by view. The viewer does no size maths of its own.
 *
 * Give it new `parts` and `extent` and it changes in place (ST-07): parts are matched by id, kept ones move and
 * resize, new ones arrive, gone ones fade, and the camera eases to centre and fit the new extent, keeping the
 * user's spin. With reduced motion the change lands in one frame.
 *
 * Usage: <app-parts-viewer [parts]="response.parts" [extent]="response.extent" mode="hero" label="3D model of ..." />
 */
@Component({
  selector: 'app-parts-viewer',
  imports: [Length],
  template: `
    <canvas #canvas role="img" [attr.aria-label]="label()" [hidden]="empty() || !!picture()"></canvas>
    <!-- A still (card pictures) is kept as this image once drawn, and its canvas is hidden with the drawing surface freed. -->
    @if (picture(); as still) {
      @if (still.letters.length) {
        <div class="still-frame">
          <div class="labelled-still" [style.--still-ratio]="still.ratio">
            <img class="still" [src]="still.src" [alt]="label()" />
            @for (part of still.letters; track part.letter) {
              <span class="part-letter" aria-hidden="true" [style.left.%]="part.x" [style.top.%]="part.y">{{ part.letter }}</span>
            }
          </div>
        </div>
      } @else {
        <img class="still" [src]="still.src" [alt]="label()" />
      }
    }
    <!-- The scene moves each onto its dimension line (width, height, depth, in that order) and hides the ones
         that aren't showing. Hidden from screen readers: the page's summary says the same. -->
    @for (d of dimensions; track d) {
      <span #dimension class="dimension type-dimension" aria-hidden="true" [hidden]="empty() || mode() === 'still'"><app-length [text]="text(d)" /></span>
    }
    <!-- ST-08: the width (x) then height (y) limit labels, in the engine's words; the scene puts each on its edge. -->
    @for (a of limitAxes; track a) {
      <span #limitLabel class="limit type-dimension" aria-hidden="true" [class.failed]="limit(a)?.failed" [hidden]="empty() || !limit(a)"
        >{{ limit(a)?.label }} <app-length [text]="limit(a)?.valueText ?? ''"
      /></span>
    }
    <!-- ST-10: what a tapped container is. The scene places it beside the part (a bottom sheet on phones, by CSS). -->
    <div #popup class="popup" role="dialog" [attr.aria-label]="open()?.name" [hidden]="!open()">
      <div class="popup-text">
        <b class="type-body">{{ open()?.name }}</b>
        @if (showPartDimensions()) {
          <span class="type-dimension"
            ><app-length [text]="open()?.wide ?? ''" /> wide × <app-length [text]="open()?.deep ?? ''" /> deep ×
            <app-length [text]="open()?.tall ?? ''" /> tall</span
          >
        }
      </div>
      <button type="button" class="popup-close" aria-label="Close" (click)="close()">&times;</button>
    </div>
    @if (mode() === 'drag' && drawn() && !empty() && !zoomHidden()) {
      <div #zoomGroup class="zoom" role="group" aria-label="Zoom">
        <button type="button" aria-label="Zoom in" [disabled]="zoomTarget() <= minZoom"
          [attr.aria-disabled]="zoomTarget() <= minZoom" (click)="zoomBy(0.8)">
          <svg viewBox="0 0 18 18" aria-hidden="true"><path d="M3 9h12M9 3v12" /></svg>
        </button>
        <button type="button" aria-label="Zoom out" [disabled]="zoomTarget() >= maxZoom"
          [attr.aria-disabled]="zoomTarget() >= maxZoom" (click)="zoomBy(1.25)">
          <svg viewBox="0 0 18 18" aria-hidden="true"><path d="M3 9h12" /></svg>
        </button>
        @if (cameraStep() === null) {
          <button type="button" aria-label="Reset view" (click)="resetView()">
            <svg viewBox="0 0 18 18" aria-hidden="true"><path d="M2 3v5h5M2.3 8a6.7 6.7 0 1 1 1.3 5.2" /></svg>
          </button>
        }
      </div>
    }
    <!-- Whatever the page puts inside: an element named #follow rides the build's right edge (see below). -->
    <ng-content />
    @if (empty()) {
      <p class="empty type-body">The model is taking a break. Try again in a moment.</p>
    }
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      height: 100%;
      position: relative;
    }
    canvas {
      display: block;
      width: 100%;
      height: 100%;
    }
    canvas[hidden] {
      display: none;
    }
    .still {
      display: block;
      width: 100%;
      height: 100%;
      object-fit: contain;
    }
    .still-frame {
      position: absolute;
      inset: 0;
      container-type: size;
      display: grid;
      place-items: center;
    }
    .labelled-still {
      position: relative;
      width: min(100cqw, calc(var(--still-ratio) * 100cqh));
      aspect-ratio: var(--still-ratio);
    }
    .part-letter {
      position: absolute;
      display: grid;
      place-items: center;
      min-width: 24px;
      height: 24px;
      border-radius: var(--radius-pill);
      background: var(--blade);
      color: var(--paper);
      font: 13px var(--font-mono);
      transform: translate(-50%, -50%);
      pointer-events: none;
    }
    .dimension,
    .limit {
      position: absolute;
      top: 0;
      left: 0;
      opacity: 0; /* the scene shows it once it has placed it */
      pointer-events: none;
      white-space: nowrap;
      color: var(--orange-ink);
      /* A label can sit over the rack (and the home one shows even behind it), so it carries its own backing. */
      background: var(--surface-raised);
      border: 1px solid var(--hairline);
      border-radius: var(--radius-pill);
      padding: 0 var(--space-8);
    }
    .dimension[hidden],
    .limit[hidden] {
      display: none;
    }
    .limit {
      color: var(--graphite);
    }
    .limit.failed {
      color: var(--error-ink);
      border-color: var(--cut-red);
    }
    .popup {
      position: absolute;
      top: 0;
      left: 0;
      transform: translate(var(--popup-x, 0), var(--popup-y, 0));
      display: flex;
      align-items: center;
      gap: var(--space-8);
      max-width: min(420px, calc(100% - 2 * var(--space-8))); /* the size fits on one line */
      padding: var(--space-8) var(--space-8) var(--space-8) var(--space-16);
      color: var(--ink);
      background: var(--surface-raised);
      border: 1px solid var(--hairline);
      border-radius: var(--radius-md);
      box-shadow: 0 4px 16px color-mix(in srgb, var(--ink) 12%, transparent);
    }
    .popup[hidden] {
      display: none;
    }
    .popup-text {
      display: flex;
      flex-direction: column;
      min-width: 0;
    }
    .popup-close {
      flex: none;
      width: 44px;
      height: 44px;
      border: 0;
      border-radius: var(--radius-pill);
      background: transparent;
      color: inherit;
      font-size: 24px;
      line-height: 1;
      cursor: pointer;
    }
    .popup-close:hover {
      background: var(--hairline);
    }
    .zoom {
      position: absolute;
      top: var(--space-12);
      right: var(--space-12);
      display: flex;
      flex-direction: column;
      gap: var(--space-8);
    }
    .zoom button {
      display: grid;
      place-items: center;
      width: 44px;
      height: 44px;
      padding: 0;
      border: 1px solid var(--hairline);
      border-radius: var(--radius-pill);
      background: var(--paper-tint);
      color: var(--ink);
      cursor: pointer;
    }
    .zoom button:enabled:hover {
      background: var(--surface-raised);
    }
    .zoom button:disabled {
      opacity: 0.45;
      cursor: not-allowed;
    }
    .zoom svg {
      width: 18px;
      height: 18px;
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
    @media (min-width: 900px) {
      .zoom { flex-direction: row; }
    }
    @media print {
      .zoom { display: none; }
    }
    /* A phone: a bottom sheet over the lower canvas, inside a 360 px screen. */
    @media (max-width: 599.98px) {
      .popup {
        transform: none;
        top: auto;
        left: var(--space-8);
        right: var(--space-8);
        bottom: var(--space-8);
        max-width: none;
        justify-content: space-between;
      }
    }
    .empty {
      position: absolute;
      inset: 0;
      display: grid;
      place-items: center;
      margin: 0;
      padding: 16px;
      text-align: center;
      color: var(--graphite);
    }
  `,
})
export class PartsViewer {
  readonly parts = input.required<Part[]>();
  /** The build's overall size from the engine, from the same response as the parts. Null shows the quiet message. */
  readonly extent = input.required<Extent | null>();
  /** True when the parts couldn't be loaded: shows the quiet message instead of the model. */
  readonly failed = input(false);
  readonly mode = input<ViewerMode>('hero');
  readonly direction = input<Vec3 | null>(null);
  private readonly drawDirection = computed(() => this.direction(), {
    equal: (a, b) => a?.x === b?.x && a?.y === b?.y && a?.z === b?.z,
  });
  /** A step player stays on its view until a drag or the next step. */
  readonly cameraStep = input<number | null>(null);
  readonly zoomHidden = input(false);
  readonly pose = input<ViewerPose>('assembled');
  readonly labelParts = input(false);
  private readonly hasOffsets = computed(() => this.parts().some((part) => part.explode != null));
  protected readonly activePose = linkedSignal<ViewerPose>(() => this.hasOffsets() ? this.pose() : 'assembled');
  readonly exploded = computed(() => this.activePose() === 'exploded');
  readonly canExplode = computed(() => this.drawn() && !this.empty() && this.hasOffsets() && !this.watching());
  /** Text for screen readers, since the canvas itself has no words. */
  readonly label = input('3D model');
  /** Sideways shift in inches. */
  readonly offsetX = input(0);
  /** Scale the model away, e.g. while the home switcher shows a plan that isn't ready. */
  readonly hidden = input(false);
  /** Holds the hero's sway still (the page's handle is hovered, focused or being dragged). */
  readonly paused = input(false);
  /**
   * Content the page puts inside the viewer and names `#follow` is kept on the build's right edge at mid-height as the
   * model turns and resizes (EP-Home-and-About/ST-04). The page styles and runs it; the viewer only places it.
   */
  private readonly follow = contentChild<ElementRef<HTMLElement>>('follow');
  /** Size limits to draw as a box around the model, with the engine's words (ST-08). None draws no box. */
  readonly limits = input<ViewerLimit[]>([]);
  /** The build's steps, from the same response as the parts. With them the page can offer Watch it build (CR-16). */
  readonly steps = input<AssemblyStep[]>([]);
  /** Draw as soon as the page is up instead of when the canvas nears the screen (the build page's stills, so they print). */
  readonly eager = input(false);
  /** The page has a build guide to point to: with reduced motion the caption says where every step is (ST-02 req 5). */
  readonly guide = input(false);
  readonly showPartDimensions = input(true);
  /** The response's pivots and slides (CR-17). With any, the page can offer Open and Close. */
  readonly pivots = input<Pivot[]>();
  readonly slides = input<Slide[]>();
  private readonly moves = computed<Move[]>(() => [...(this.pivots() ?? []), ...(this.slides() ?? [])]);
  /** The moving parts are open, or opening. */
  readonly opened = signal(false);
  /** Watch it build plays only this many steps, then says to buy the plan for the rest (CR-14); null plays them all. */
  readonly watchLimit = input<number | null>(null);
  /** The last play stopped short at `watchLimit`, so the line after it says why. */
  private limited = false;

  /** A build is playing by its steps. */
  readonly watching = signal(false);
  /** The step's caption while a build plays; after a press with reduced motion, the line saying nothing plays. */
  readonly caption = signal('');
  protected readonly drawn = signal(false);
  protected readonly minZoom = MIN_ZOOM;
  protected readonly maxZoom = MAX_ZOOM;
  protected readonly zoomTarget = signal(1);
  /** The 3D model is up and has steps to show: the page may offer Watch it build. */
  readonly canWatch = computed(() => this.drawn() && !this.empty() && this.steps().length > 0);
  /** The 3D model is up and has parts that move: the page may offer Open and Close (CR-17). */
  readonly canOpen = computed(() => this.drawn() && !this.empty() && this.moves().length > 0 && !this.watching());

  /** `still` mode: the finished drawing as an image, once it has been taken. */
  protected readonly picture = signal<{
    src: string;
    ratio: number;
    letters: { letter: string; x: number; y: number }[];
    direction: Vec3;
  } | null>(null);
  private readonly noDrawing = signal(false);
  /**
   * The drawing couldn't start (no WebGL, or three.js didn't download) or was lost: the same quiet message, and a page
   * that has a flat drawing to fall back on shows it.
   */
  readonly cannotDraw = this.noDrawing.asReadonly();
  /** The extent the labels read: the input's, until a browser test hands the model another through the event below. */
  private readonly labelled = linkedSignal(() => this.extent());
  protected readonly empty = computed(
    () => this.failed() || this.cannotDraw() || this.parts().length === 0 || !this.extent(),
  );

  /** The container pulled out right now, as the pop-up words it (ST-10). */
  protected readonly open = signal<Popup | null>(null);

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private readonly popup = viewChild.required<ElementRef<HTMLElement>>('popup');
  private readonly zoomGroup = viewChild<ElementRef<HTMLElement>>('zoomGroup');
  protected readonly dimensions: Dimension[] = ['width', 'height', 'depth'];
  private readonly dimension = viewChildren<ElementRef<HTMLElement>>('dimension');
  protected readonly limitAxes = ['x', 'y'] as const;
  private readonly limitLabel = viewChildren<ElementRef<HTMLElement>>('limitLabel');
  private scene?: PartsScene;
  private readonly tools = inject(ToolStore);
  private preset?: ViewerPreset;
  private starting = false;
  private destroyed = false;
  /** Set once the canvas is within 200px of the screen: three.js is only downloaded then. */
  private readonly near = signal(false);

  constructor() {
    const destroyRef = inject(DestroyRef);

    // afterNextRender: runs once, in the browser only, after the canvas exists in the page.
    afterNextRender(() => {
      // An eager viewer draws at once: a page that prints its stills can't wait for them to scroll into view.
      if (this.eager()) this.near.set(true);
      const nearScreen = new IntersectionObserver(
        (entries) => {
          if (!entries.some((e) => e.isIntersecting)) return; // several changes can arrive at once
          nearScreen.disconnect();
          this.near.set(true);
        },
        { rootMargin: '200px' },
      );
      nearScreen.observe(this.canvas().nativeElement);
      destroyRef.onDestroy(() => nearScreen.disconnect());

      // For browser tests only: no page can change the model yet (ST-08 and EP-Configurator will, through
      // the inputs above), so a test hands the drawn model a new build with this event (ST-07.AC5).
      this.canvas().nativeElement.addEventListener('c1x:set-model', (e) => {
        const detail = (e as CustomEvent<{ parts: Part[]; extent: Extent | null } | null>).detail;
        if (!Array.isArray(detail?.parts)) return;
        this.labelled.set(detail.extent);
        this.close();
        this.opened.set(false);
        this.scene?.setParts(detail.parts, detail.extent);
      });
      // For browser tests only: the 3D / Front / Side buttons are gone from the page (EP-Plan-Page/ST-01), so a
      // test turns the model to a preset with this event ('iso', 'front' or 'side').
      this.canvas().nativeElement.addEventListener('c1x:set-view', (e) => {
        const preset = (e as CustomEvent<ViewerPreset>).detail;
        if (['iso', 'front', 'side', 'top'].includes(preset)) this.setView(preset);
      });
      // For browser tests only: says where a part is on screen, so a test can tap it (ST-10).
      this.canvas().nativeElement.addEventListener('c1x:locate', (e) => {
        const at = this.scene?.screenPointOf((e as CustomEvent<string>).detail);
        this.canvas().nativeElement.dataset['at'] = at ? `${at.x},${at.y}` : '';
      });

      // For browser tests: the direction actually drawn, including for a still whose scene has been freed.
      this.canvas().nativeElement.addEventListener('c1x:camera', () => {
        const direction = this.scene?.cameraDirection() ?? this.picture()?.direction;
        this.canvas().nativeElement.dataset['direction'] = direction ? JSON.stringify(direction) : '';
        const distance = this.scene?.cameraDistance();
        if (distance) this.canvas().nativeElement.dataset['distance'] = JSON.stringify(distance);
      });

      // Anything outside the model and its pop-up closes the pop-up; so does Escape. (A tap inside the model is the scene's.)
      const away = (e: PointerEvent) => {
        const target = e.target as Node;
        if (this.open() && target !== this.canvas().nativeElement && !this.popup().nativeElement.contains(target)
          && !this.zoomGroup()?.nativeElement.contains(target)) this.close();
      };
      const escape = (e: KeyboardEvent) => e.key === 'Escape' && this.open() && this.close();
      document.addEventListener('pointerdown', away);
      document.addEventListener('keydown', escape);
      destroyRef.onDestroy(() => {
        document.removeEventListener('pointerdown', away);
        document.removeEventListener('keydown', escape);
      });
    });

    // Each effect re-runs when the inputs it reads change, and pushes the new value into the scene.
    effect(() => {
      const parts = this.empty() ? [] : this.parts();
      const extent = this.extent(); // read before the guard so an extent change always re-runs this
      const moves = this.moves();
      if (!this.near()) return;
      untracked(() => void this.loadTools(parts));
      if (this.picture()) return; // shortcut: a still isn't redrawn; no card changes its build, so give it a new viewer if one ever does
      if (this.scene) this.scene.setParts(parts, extent, moves);
      else if (parts.length > 0) void this.start();
    });
    // A new build replaces the parts, so whatever was pulled out goes back (ST-10).
    effect(() => {
      this.parts();
      this.extent();
      this.steps();
      untracked(() => {
        this.close();
        this.shut(); // and closes what was open (CR-17)
        this.watching.set(false); // a new build ends play: the scene has already put every part in place
        this.limited = false; // a build changed mid-play isn't "stopped short"
        this.caption.set('');
      });
    });
    effect(() => {
      const direction = this.drawDirection();
      const step = this.cameraStep();
      this.preset = undefined;
      // A configurator response can update the default used by Reset without turning the user's camera.
      if (this.mode() !== 'drag' || step !== null) this.scene?.setDirection(direction, step !== null);
    });
    effect(() => {
      const pose = this.activePose();
      untracked(() => {
        this.close();
        this.scene?.setPose(pose);
      });
    });
    effect(() => this.scene?.setOffsetX(this.offsetX()));
    effect(() => this.scene?.setHidden(this.hidden()));
    effect(() => this.scene?.setPaused(this.paused()));
    effect(() => this.scene?.setFollow(this.follow()?.nativeElement ?? null));
    effect(() => this.scene?.setLimits(this.limits()));

    destroyRef.onDestroy(() => {
      this.destroyed = true;
      this.scene?.dispose();
    });
  }

  private async start(): Promise<void> {
    if (this.starting) return;
    this.starting = true;
    try {
      const { createPartsScene } = await import('./parts-scene');
      // A still is drawn once, so its tools' files have to be in first.
      if (this.mode() === 'still') await this.loadTools(this.parts());
      if (this.destroyed) return;
      const labels = Object.fromEntries(
        this.dimensions.map((d, i) => [d, this.dimension()[i].nativeElement]),
      ) as Record<Dimension, HTMLElement>;
      const [x, y] = this.limitLabel().map((l) => l.nativeElement);
      const scene = createPartsScene(
        this.canvas().nativeElement,
        this.mode(),
        labels,
        {
          popup: this.popup().nativeElement,
          picked: (id) => {
            this.open.set(id ? this.describe(id) : null);
            if (id && !this.open()) scene.putBack(); // nothing to say about it: don't leave it sitting out
          },
          caption: (text) => {
            this.watching.set(text !== null);
            this.caption.set(text ?? (this.limited ? 'Buy the plan to see every step.' : ''));
          },
          lost: () => this.noDrawing.set(true),
        },
        { x, y },
        this.cameraStep() !== null,
        (id) => this.tools.get(id),
        this.mode() === 'drag' ? {
          element: () => this.zoomGroup()?.nativeElement,
          changed: (target) => this.zoomTarget.set(target),
        } : undefined,
      );
      // Whatever the inputs are by now, not when we started.
      scene.setDirection(this.direction());
      scene.setPose(this.activePose(), false);
      scene.setParts(this.empty() ? [] : this.parts(), this.extent(), this.moves());
      scene.setOffsetX(this.offsetX());
      scene.setHidden(this.hidden());
      scene.setPaused(this.paused());
      scene.setFollow(this.follow()?.nativeElement ?? null);
      scene.setLimits(this.limits());
      if (this.preset) scene.setView(this.preset); // a button pressed while three.js was downloading
      if (this.mode() === 'still') {
        // Nothing waits between creating the scene and freeing it, so a page of stills holds one drawing surface at a time.
        try {
          const canvas = this.canvas().nativeElement;
          const src = scene.snapshot();
          const letters = new Map<string, { letter: string; x: number; y: number }>();
          if (this.labelParts()) {
            for (const { letter, role, min, size, explode } of this.parts()) {
              if (!letter || role !== 'cut' || letters.has(letter)) continue;
              const offset = this.exploded() ? explode : null;
              const at = scene.project({
                x: min.x + size.x / 2 + (offset?.x ?? 0),
                y: min.y + size.y / 2 + (offset?.y ?? 0),
                z: min.z + size.z / 2 + (offset?.z ?? 0),
              });
              letters.set(letter, { letter, ...at });
            }
          }
          this.picture.set({
            src,
            ratio: (canvas.clientWidth || 1) / (canvas.clientHeight || 1),
            letters: [...letters.values()],
            direction: scene.cameraDirection(),
          });
        } finally {
          scene.dispose();
        }
      } else {
        this.scene = scene;
      }
      this.canvas().nativeElement.dataset['ready'] = ''; // for browser tests: the model is up
      this.drawn.set(this.mode() !== 'still');
    } catch {
      // shortcut: no retry, since a missing WebGL won't fix itself; a reload tries again.
      this.noDrawing.set(true);
    } finally {
      this.starting = false;
    }
  }

  private loadTools(parts: Part[]): Promise<unknown> {
    return Promise.all(parts.flatMap((p) => (p.tool ? [this.tools.load(p.tool)] : [])));
  }

  /** The API's text for a dimension, with " in" added if it came without a unit. */
  protected text(d: Dimension): string {
    const e = this.labelled();
    const t = e ? { width: e.widthText, height: e.heightText, depth: e.depthText }[d] : '';
    return /\d$/.test(t) ? `${t} in` : t;
  }

  protected limit(axis: 'x' | 'y'): ViewerLimit | undefined {
    return this.limits().find((l) => l.axis === axis);
  }

  /** The part's name, and its size across the world's X (wide), Z (deep) and Y (tall) from the API's own texts. */
  private describe(id: string): Popup | null {
    const part = this.parts().find((p) => p.id === id);
    if (!part) return null;
    const text = { length: part.lengthText, width: part.widthText, thickness: part.thicknessText };
    const along = (axis: Axis) => text[part.orientation[axis]];
    return { name: part.name, wide: along('x'), deep: along('z'), tall: along('y') };
  }

  /**
   * The page's Watch it build button (CR-16): plays the build by its steps, or ends play with everything in place. With
   * reduced motion nothing plays: the finished model stays and the caption says so.
   */
  toggleWatch(): void {
    if (this.watching()) return this.scene?.endWatch();
    if (!this.canWatch()) return;
    this.shut(); // the build starts from closed (CR-17)
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      this.caption.set(`Reduced motion is on, so this shows the finished build.${this.guide() ? ' Every step is in the build guide.' : ''}`);
      return;
    }
    this.close();
    this.activePose.set('assembled');
    this.caption.set('');
    const limit = this.watchLimit();
    this.limited = limit !== null && limit < this.steps().length;
    this.scene?.watch(this.limited ? this.steps().slice(0, limit!) : this.steps(), this.steps().length);
  }

  togglePose(): void {
    if (!this.canExplode()) return;
    this.shut(); // the exploded view starts from closed (CR-17); the scene waits for it
    this.activePose.update((pose) => pose === 'assembled' ? 'exploded' : 'assembled');
  }

  /** The page's Open and Close button (CR-17): every pivot and slide together. */
  toggleOpen(): void {
    if (!this.canOpen()) return;
    const open = !this.opened();
    this.close();
    if (open) this.activePose.set('assembled');
    this.opened.set(open);
    this.scene?.setOpen(open);
  }

  private shut(): void {
    this.opened.set(false);
    this.scene?.setOpen(false);
  }

  /** Closes the pop-up and slides what was pulled out back in. */
  protected close(): void {
    this.open.set(null);
    this.scene?.putBack();
  }

  /** The build's right edge at mid-height and its width, in pixels on the canvas; null until the model is drawn. */
  edge(): { x: number; y: number; width: number } | null {
    return this.scene?.edge() ?? null;
  }

  /** Turns the model to a preset view (a browser test does it through the canvas's c1x:set-view event). */
  setView(preset: ViewerPreset | null): void {
    this.preset = preset ?? undefined;
    this.close();
    if (preset) this.scene?.setView(preset);
    else this.resetView();
  }

  protected resetView(): void {
    this.scene?.resetView(this.direction());
  }

  protected zoomBy(factor: number): void {
    this.scene?.zoomBy(factor);
  }
}
