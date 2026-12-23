import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import type { ConfigureResponse } from '../api/models';
import { cutDiagrams } from './cut-diagrams';

/**
 * The cutting diagram (EP-Builds-and-Guide/ST-11): the build page's section and the home page's FIG_02. Scrolls sideways
 * in itself on a phone, so the labels stay readable.
 *
 * Usage: <app-cut-diagram [result]="response" />
 */
@Component({
  selector: 'app-cut-diagram',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { tabindex: '0', role: 'region', 'aria-label': 'Cutting diagram' },
  template: `
    @for (d of drawings(); track $index) {
      <div class="one">
        <p class="head">{{ d.head }}</p>
        <svg [attr.viewBox]="'0 0 640 ' + d.height" role="img" [attr.aria-label]="d.aria">
          <rect class="stock" [attr.x]="d.stock.x" [attr.y]="d.stock.y" [attr.width]="d.stock.w" [attr.height]="d.stock.h" />
          <path class="hatch" [attr.d]="d.hatch" />
          @for (b of d.boxes; track $index) {
            <rect class="piece" [class.treated]="d.treated" [attr.x]="b.x" [attr.y]="b.y" [attr.width]="b.w" [attr.height]="b.h" />
          }
          <path class="cut-line" [attr.d]="d.cuts" />
          @for (l of d.labels; track $index) {
            <text [attr.x]="l.x" [attr.y]="l.y" [attr.font-size]="l.size" [attr.transform]="l.turn ? 'rotate(-90 ' + l.x + ' ' + l.y + ')' : null">{{ l.text }}</text>
          }
          <path class="dim-line" [attr.d]="'M20 ' + d.dim.y + 'H620M16 ' + (d.dim.y + 4) + 'l8 -8M616 ' + (d.dim.y + 4) + 'l8 -8'" />
          <rect class="dim-gap" [attr.x]="d.dim.x - d.dim.text.length * 4 - 8" [attr.y]="d.dim.y - 8" [attr.width]="d.dim.text.length * 8 + 16" height="16" />
          <text class="dim" [attr.x]="d.dim.x" [attr.y]="d.dim.y" [attr.font-size]="d.dim.size">{{ d.dim.text }}</text>
        </svg>
      </div>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
      overflow-x: auto;
    }
    .one {
      flex: 0 0 auto;
      min-width: 480px;
      break-inside: avoid;
    }
    .head {
      margin: 0 0 var(--space-4);
      font: 500 12px/18px var(--font-mono);
      color: var(--graphite);
    }
    svg {
      display: block;
      width: 100%;
      height: auto;
      overflow: visible;
    }
    text {
      font-family: var(--font-mono);
      font-weight: 500;
      fill: var(--ink);
      text-anchor: middle;
      dominant-baseline: central;
    }
    .stock {
      fill: none;
      stroke: var(--blade);
      stroke-width: 1.25;
    }
    .piece {
      fill: var(--pine);
      stroke: var(--blade);
      stroke-width: 0.75;
    }
    .piece.treated {
      fill: var(--treated);
    }
    .hatch {
      stroke: var(--graphite);
      stroke-width: 0.75;
      opacity: 0.6;
    }
    .cut-line {
      fill: none;
      stroke: var(--cut-red);
      stroke-width: 1.5;
      stroke-dasharray: 6 4;
    }
    .dim-line {
      fill: none;
      stroke: var(--orange);
      stroke-width: 1.5;
    }
    .dim-gap {
      fill: var(--paper);
    }
    .dim {
      fill: var(--orange-ink);
    }
    @media print {
      :host {
        overflow: visible;
      }
      .one {
        min-width: 0;
      }
      .piece,
      .hatch {
        print-color-adjust: exact;
      }
    }
  `,
})
export class CutDiagram {
  readonly result = input.required<ConfigureResponse | null>();
  protected readonly drawings = computed(() => cutDiagrams(this.result()));
}
