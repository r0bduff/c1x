import { Component, computed, input } from '@angular/core';
import type { Check, Extent, Part, PlanView, SummaryValue } from '../api/models';
import { canDraw, layoutDrawing } from './drawing-layout';

/**
 * One flat, to-scale drawing of a build's parts, seen as a plan's view declares (EP-Drawings/ST-01).
 * It knows nothing about any plan (ADR 1): shapes come from the parts' own fields and the view's direction,
 * so it never disagrees with the 3D model. Pixels are real pixels: `width` is the room it may use, the
 * SVG is exactly that wide, and lines stay 1 px at every size. A view the drawing can't draw yet draws nothing.
 *
 * Usage: <app-plan-drawing [parts]="answer.parts" [view]="plan.views[0]" [extent]="answer.extent"
 *          [summary]="answer.summary" [checks]="answer.checks" [width]="343" />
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
          @for (dim of d.dimensions; track $index) {
            <g [class]="dim.kind">
              @for (l of dim.lines; track $index) {
                <line [attr.x1]="l[0]" [attr.y1]="l[1]" [attr.x2]="l[2]" [attr.y2]="l[3]" />
              }
              @if (dim.label; as t) {
                @if (t.gap; as g) {
                  <rect class="gap" [attr.x]="g.x" [attr.y]="g.y" [attr.width]="g.width" [attr.height]="g.height" />
                }
                <text
                  text-anchor="middle"
                  dominant-baseline="central"
                  [attr.x]="t.x"
                  [attr.y]="t.y"
                  [attr.transform]="t.turned ? 'rotate(-90 ' + t.x + ' ' + t.y + ')' : null"
                >@if (t.frac; as f) {{{ f.before }}<tspan class="g">{{ f.gap }}</tspan><tspan class="n" dy="-4">{{ f.num }}</tspan><tspan class="s" dy="4">/</tspan><tspan class="n" dy="3">{{ f.den }}</tspan><tspan dy="-3">"{{ f.after }}</tspan>} @else {{{ t.text }}}</text>
              }
            </g>
          }
        </svg>
        @for (note of d.slopeNotes; track note) {
          <p class="slope-note">{{ note }}</p>
        }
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
    /* Dimension lines are solid orange 1.5 px; only limit lines and reference outlines are dashed. */
    .size line,
    .mark line {
      stroke: var(--orange);
      stroke-width: 1.5px;
    }
    .limit line,
    .over line {
      stroke-width: 1.5px;
      stroke-dasharray: 6 4;
    }
    .over line {
      stroke: var(--cut-red);
    }
    .gap {
      fill: var(--paper);
    }
    text {
      font: 500 12px/1 var(--font-mono);
      font-variant-numeric: tabular-nums;
    }
    /* A built-up fraction, as ST-07 draws it in the page: small raised numerator, slash, small lowered denominator. */
    tspan.n {
      font-size: 0.7em;
    }
    tspan.g {
      font-size: 0; /* the space before the fraction is kept for copying, not drawn */
    }
    tspan.s {
      font-size: 0.8em;
    }
    .size text,
    .mark text {
      fill: var(--orange-ink);
    }
    .limit text {
      fill: var(--graphite);
    }
    .over text {
      fill: var(--error-ink);
    }
    .slope-note {
      margin: 0 0 4px;
      font: 12px/16px var(--font-mono);
      color: var(--graphite);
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
  /** The answer's summary tables, for the view's height marks. Without them no marks are drawn. */
  readonly summary = input<SummaryValue[]>([]);
  /** The answer's checks: each one that carries a size limit is drawn as a line. */
  readonly checks = input<Check[]>([]);
  /** The room the drawing may use, in pixels: the page measures it and passes the new value when it changes. */
  readonly width = input.required<number>();

  protected readonly drawable = computed(() => canDraw(this.view()));
  protected readonly drawing = computed(() =>
    layoutDrawing(this.parts(), this.view(), this.extent(), this.width(), { summary: this.summary(), checks: this.checks() }),
  );
  /** Text for screen readers: the view's title, the extent's own texts and the height marks, e.g. `Front elevation, 91 1/2" wide by 84 1/2" tall, rail tops at 15 7/8", 31 7/8"`. */
  protected readonly name = computed(() => {
    const extent = this.extent();
    const base = extent ? `${this.view().title}, ${extent.widthText} wide by ${extent.heightText} tall` : this.view().title;
    const marks = (this.drawing()?.dimensions ?? []).flatMap((d) => (d.kind === 'mark' && d.label ? [d.label.text] : []));
    const column = this.view().heightMarks?.column.toLowerCase();
    return marks.length && column ? `${base}, ${column}s at ${marks.join(', ')}` : base;
  });
}
