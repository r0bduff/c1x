import { Component, computed, input } from '@angular/core';
import type { Extent, Part, PlanView } from '../api/models';
import { canDraw, layoutDrawing } from './drawing-layout';

/**
 * One flat, to-scale drawing of a build's parts, seen as a plan's view declares (EP-Drawings/ST-01).
 * It knows nothing about any plan (ADR 1): shapes come from the parts' own fields and the view's direction,
 * so it never disagrees with the 3D model. Pixels are real pixels: `width` is the room it may use, the
 * SVG is exactly that wide, and lines stay 1 px at every size. A view the drawing can't draw yet draws nothing.
 *
 * Usage: <app-plan-drawing [parts]="answer.parts" [view]="plan.views[0]" [extent]="answer.extent" [width]="343" />
 */
@Component({
  selector: 'app-plan-drawing',
  template: `
    @if (drawable()) {
      @if (drawing(); as d) {
        <svg
          role="img"
          [attr.aria-label]="name()"
          [attr.width]="d.width"
          [attr.height]="d.height"
          [attr.viewBox]="'0 0 ' + d.width + ' ' + d.height"
        >
          <line class="floor" [attr.x1]="d.left - 8" [attr.x2]="d.right + 8" [attr.y1]="d.floor" [attr.y2]="d.floor" />
          @for (s of d.shapes; track s.id) {
            <polygon [class]="s.paint" [attr.points]="s.points.join(' ')" />
          }
        </svg>
      } @else {
        <p class="empty">Nothing to draw yet.</p>
      }
    }
  `,
  styles: `
    :host {
      display: block;
    }
    svg {
      display: block;
    }
    /* Every line is 1 px on screen, even if the SVG is ever scaled. */
    line,
    polygon {
      stroke: var(--graphite);
      stroke-width: 1px;
      vector-effect: non-scaling-stroke;
    }
    polygon {
      stroke-linejoin: round;
    }
    .lumber {
      fill: var(--pine);
    }
    /* Pressure-treated wood is greenish; the 3D model tints its pine the same way. */
    .lumber-treated {
      fill: color-mix(in srgb, var(--pine) 88%, green);
    }
    .sheet {
      fill: color-mix(in srgb, var(--pine) 55%, var(--surface-raised));
    }
    .reference {
      fill: none;
      stroke-dasharray: 4 3;
    }
    .empty {
      margin: 0;
      font: 12px/16px var(--font-mono); /* the figures' text style: 12 px at every size */
      color: var(--graphite);
    }
  `,
})
export class PlanDrawing {
  readonly parts = input.required<Part[]>();
  /** One of the plan's declared views (the plan's `views`). */
  readonly view = input.required<PlanView>();
  /** The build's overall size from the same answer as the parts. Null draws nothing. */
  readonly extent = input.required<Extent | null>();
  /** The room the drawing may use, in pixels: the page measures it and passes the new value when it changes. */
  readonly width = input.required<number>();

  protected readonly drawable = computed(() => canDraw(this.view()));
  protected readonly drawing = computed(() => layoutDrawing(this.parts(), this.view(), this.extent(), this.width()));
  /** Text for screen readers: the view's title and the extent's own texts, e.g. `Front elevation, 91 1/2" wide by 84 1/2" tall`. */
  protected readonly name = computed(() => {
    const extent = this.extent();
    return extent ? `${this.view().title}, ${extent.widthText} wide by ${extent.heightText} tall` : this.view().title;
  });
}
