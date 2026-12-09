import {
  Component,
  DestroyRef,
  computed,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  linkedSignal,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import type { Extent, Part } from '../api/models';
import type { Dimension } from './framing';
import type { PartsScene } from './parts-scene';
import { ViewerMode, ViewerPreset } from './viewer-types';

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
  template: `
    <canvas #canvas role="img" [attr.aria-label]="label()" [hidden]="empty()"></canvas>
    <!-- The scene moves each onto its dimension line (width, height, depth, in that order) and hides the ones
         that aren't showing. Hidden from screen readers: the page's summary says the same. -->
    @for (d of dimensions; track d) {
      <span #dimension class="dimension type-dimension" aria-hidden="true" [hidden]="empty()">{{ text(d) }}</span>
    }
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
    .dimension {
      position: absolute;
      top: 0;
      left: 0;
      opacity: 0; /* the scene shows it once it has placed it */
      pointer-events: none;
      white-space: nowrap;
      color: var(--orange-ink);
      /* The line can run behind the rack, so the text carries its own backing to stay readable over any part. */
      background: var(--surface-raised);
      border: 1px solid var(--hairline);
      border-radius: var(--radius-pill);
      padding: 0 var(--space-8);
    }
    .dimension[hidden] {
      display: none;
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
  /** Text for screen readers, since the canvas itself has no words. */
  readonly label = input('3D model');
  /** Sideways shift in inches. */
  readonly offsetX = input(0);
  /** Scale the model away, e.g. while the home switcher shows a plan that isn't ready. */
  readonly hidden = input(false);

  /** The drawing couldn't start (no WebGL, or three.js didn't download): the same quiet message. */
  private readonly cannotDraw = signal(false);
  /** The extent the labels read: the input's, until a browser test hands the model another through the event below. */
  private readonly labelled = linkedSignal(() => this.extent());
  protected readonly empty = computed(
    () => this.failed() || this.cannotDraw() || this.parts().length === 0 || !this.extent(),
  );

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  protected readonly dimensions: Dimension[] = ['width', 'height', 'depth'];
  private readonly dimension = viewChildren<ElementRef<HTMLElement>>('dimension');
  private scene?: PartsScene;
  private preset?: ViewerPreset;
  private starting = false;
  private destroyed = false;
  /** Set once the canvas is within 200px of the screen: three.js is only downloaded then. */
  private readonly near = signal(false);

  constructor() {
    const destroyRef = inject(DestroyRef);

    // afterNextRender: runs once, in the browser only, after the canvas exists in the page.
    afterNextRender(() => {
      const nearScreen = new IntersectionObserver(
        ([entry]) => {
          if (!entry.isIntersecting) return;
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
        this.scene?.setParts(detail.parts, detail.extent);
      });
    });

    // Each effect re-runs when the inputs it reads change, and pushes the new value into the scene.
    effect(() => {
      const parts = this.empty() ? [] : this.parts();
      const extent = this.extent(); // read before the guard so an extent change always re-runs this
      if (!this.near()) return;
      if (this.scene) this.scene.setParts(parts, extent);
      else if (parts.length > 0) void this.start();
    });
    effect(() => this.scene?.setOffsetX(this.offsetX()));
    effect(() => this.scene?.setHidden(this.hidden()));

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
      if (this.destroyed) return;
      const labels = Object.fromEntries(
        this.dimensions.map((d, i) => [d, this.dimension()[i].nativeElement]),
      ) as Record<Dimension, HTMLElement>;
      const scene = createPartsScene(this.canvas().nativeElement, this.mode(), labels);
      // Whatever the inputs are by now, not when we started.
      scene.setParts(this.empty() ? [] : this.parts(), this.extent());
      scene.setOffsetX(this.offsetX());
      scene.setHidden(this.hidden());
      if (this.preset) scene.setView(this.preset); // a button pressed while three.js was downloading
      this.scene = scene;
      this.canvas().nativeElement.dataset['ready'] = ''; // for browser tests: the model is up
    } catch {
      // shortcut: no retry, since a missing WebGL won't fix itself; a reload tries again.
      this.cannotDraw.set(true);
    } finally {
      this.starting = false;
    }
  }

  /** The API's text for a dimension, with " in" added if it came without a unit. */
  protected text(d: Dimension): string {
    const e = this.labelled();
    const t = e ? { width: e.widthText, height: e.heightText, depth: e.depthText }[d] : '';
    return /\d$/.test(t) ? `${t} in` : t;
  }

  /** For the configurator's 3D / Front / Side buttons. */
  setView(preset: ViewerPreset): void {
    this.preset = preset;
    this.scene?.setView(preset);
  }
}
