import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  viewChild,
} from '@angular/core';
import type { PartsScene } from './parts-scene';
import { ViewerBox, ViewerMode, ViewerPreset } from './viewer-box';

/**
 * Generic 3D parts viewer. Give it boxes; it draws, assembles and spins them.
 * PROOF OF CONCEPT: a port of docs/design/reference/parts-viewer.js, to be built out properly in M3.
 *
 * Usage: <app-parts-viewer [boxes]="boxes" [overallWidth]="114" mode="scroll" />
 */
@Component({
  selector: 'app-parts-viewer',
  template: `<canvas #canvas aria-hidden="true"></canvas>`,
  styles: `
    :host { display: block; width: 100%; height: 100%; }
    canvas { display: block; width: 100%; height: 100%; touch-action: pan-y; }
  `,
})
export class PartsViewer {
  readonly boxes = input.required<ViewerBox[]>();
  readonly overallWidth = input.required<number>();
  readonly mode = input<ViewerMode>('scroll');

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
          this.scene = createPartsScene(canvas, this.mode());
          this.scene.setBoxes(this.boxes(), this.overallWidth());
        },
        { rootMargin: '200px' },
      );
      nearScreen.observe(canvas);
      destroyRef.onDestroy(() => nearScreen.disconnect());
    });

    // Redraw when the inputs change (e.g. the configurator sends a new part list).
    effect(() => {
      const boxes = this.boxes();
      const width = this.overallWidth();
      this.scene?.setBoxes(boxes, width);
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
