import {
  Component,
  DestroyRef,
  computed,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import type { Part } from '../api/models';
import type { PartsScene } from './parts-scene';
import { ViewerMode, ViewerPreset } from './viewer-types';

/**
 * Generic 3D parts viewer: give it the API's part list and it draws, assembles and spins the build.
 * It knows nothing about any plan (ADR 1): every shape, place, turn and look comes from the parts' own fields.
 * With no parts, or when told the load failed, it shows a quiet message and never draws stand-in geometry (MV-D5).
 *
 * Usage: <app-parts-viewer [parts]="response.parts" mode="hero" label="3D model of ..." />
 */
@Component({
  selector: 'app-parts-viewer',
  template: `
    <canvas #canvas role="img" [attr.aria-label]="label()" [hidden]="empty()"></canvas>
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
  protected readonly empty = computed(
    () => this.failed() || this.cannotDraw() || this.parts().length === 0,
  );

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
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
    });

    // Each effect re-runs when the inputs it reads change, and pushes the new value into the scene.
    effect(() => {
      const parts = this.empty() ? [] : this.parts();
      if (!this.near()) return;
      if (this.scene) this.scene.setParts(parts);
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
      const scene = createPartsScene(this.canvas().nativeElement, this.mode());
      scene.setParts(this.empty() ? [] : this.parts()); // whatever the inputs are by now, not when we started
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

  /** For the configurator's 3D / Front / Side buttons. */
  setView(preset: ViewerPreset): void {
    this.preset = preset;
    this.scene?.setView(preset);
  }
}
