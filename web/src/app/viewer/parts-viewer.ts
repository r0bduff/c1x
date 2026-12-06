import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';
import type { PartsScene } from './parts-scene';
import { ViewerBox, ViewerMode, ViewerPreset } from './viewer-box';

/**
 * Generic 3D parts viewer. Give it boxes; it draws, assembles and spins them.
 * PROOF OF CONCEPT: a port of docs/design/reference/parts-viewer.js, to be built out properly in M3.
 *
 * Usage: <app-parts-viewer [boxes]="boxes" [overallWidth]="114" mode="hero" label="3D model of ..." />
 * In mode="drag" parts can be clicked: (picked) reports the part's group; [selected] spotlights a group.
 */
@Component({
  selector: 'app-parts-viewer',
  template: `<canvas #canvas role="img" [attr.aria-label]="label()"></canvas>`,
  styles: `
    :host { display: block; width: 100%; height: 100%; }
    canvas { display: block; width: 100%; height: 100%; }
  `,
})
export class PartsViewer {
  readonly boxes = input.required<ViewerBox[]>();
  readonly overallWidth = input.required<number>();
  readonly mode = input<ViewerMode>('hero');
  /** Text for screen readers, since the canvas itself has no words. */
  readonly label = input('3D model');
  /** Sideways shift in inches. */
  readonly offsetX = input(0);
  /** Scale the model away, e.g. while the home switcher shows a plan that isn't ready. */
  readonly hidden = input(false);
  /** Drag mode: spotlight every part in this group (null = none). */
  readonly selected = input<string | null>(null);
  /** Drag mode: a part was clicked (its group), or empty space was (null). */
  readonly picked = output<string | null>();

  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private scene?: PartsScene;
  private destroyed = false;

  constructor() {
    const destroyRef = inject(DestroyRef);

    // afterNextRender: runs once, in the browser only, after the canvas exists in the page.
    afterNextRender(() => {
      const canvas = this.canvas().nativeElement;
      // Only download three.js when the viewer is near the screen.
      const nearScreen = new IntersectionObserver(
        async ([entry]) => {
          if (!entry.isIntersecting) return;
          nearScreen.disconnect();
          const { createPartsScene } = await import('./parts-scene');
          if (this.destroyed) return;
          const scene = createPartsScene(canvas, this.mode());
          scene.setBoxes(this.boxes(), this.overallWidth());
          scene.setOffsetX(this.offsetX());
          scene.setHidden(this.hidden());
          scene.setSelected(this.selected());
          scene.onPick((group) => this.picked.emit(group));
          this.scene = scene;
        },
        { rootMargin: '200px' },
      );
      nearScreen.observe(canvas);
      destroyRef.onDestroy(() => nearScreen.disconnect());
    });

    // Each effect re-runs when the inputs it reads change, and pushes the new value into the scene.
    effect(() => {
      const boxes = this.boxes();
      const width = this.overallWidth();
      this.scene?.setBoxes(boxes, width);
    });
    // Read the input before the `?.`: when the scene isn't loaded yet, `scene?.x(input())` never calls input(),
    // so the effect wouldn't subscribe to it and would never run again.
    effect(() => {
      const offsetX = this.offsetX();
      this.scene?.setOffsetX(offsetX);
    });
    effect(() => {
      const hidden = this.hidden();
      this.scene?.setHidden(hidden);
    });
    effect(() => {
      const selected = this.selected();
      this.scene?.setSelected(selected);
    });

    destroyRef.onDestroy(() => {
      this.destroyed = true;
      this.scene?.dispose();
    });
  }

  /** For the configurator's 3D / Front / Side buttons. */
  setView(preset: ViewerPreset): void {
    this.scene?.setView(preset);
  }
}
