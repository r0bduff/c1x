import { Component, input } from '@angular/core';

/**
 * The picture on a card for a plan that isn't built yet (EP-Home-and-About/ST-01, requirement 5). Two ids have a
 * drawing, taken from the finished design; any other id gets the grid panel with the plan's name. These two are the
 * only plan-specific pictures in the front end: delete each when its plan is built and its card shows the 3D model.
 */
@Component({
  selector: 'app-shop-drawing',
  template: `
    @switch (id()) {
      @case ('drill-battery-wall') {
        <svg viewBox="0 0 320 200" role="img" aria-label="Line drawing of a wall rack with a battery shelf on top and drills hanging in slots below">
          <rect class="wood" x="40" y="20" width="240" height="8" />
          <rect class="wood" x="40" y="60" width="240" height="10" />
          @for (x of batteryColumns; track x) {
            <g [attr.transform]="'translate(' + x + ' 0)'">
              <rect class="dark" x="0" y="44" width="22" height="16" rx="2" />
              <rect class="lid" x="0" y="44" width="22" height="4" />
            </g>
          }
          <rect class="wood" x="40" y="110" width="240" height="10" />
          @for (x of drillColumns; track x) {
            <g [attr.transform]="'translate(' + x + ' 0)'">
              <rect class="dark" x="0" y="96" width="40" height="14" rx="3" />
              <rect class="dark" x="14" y="120" width="12" height="34" rx="2" />
              <rect class="lid" x="11" y="152" width="18" height="10" rx="2" />
            </g>
          }
          <rect class="wood" x="40" y="20" width="6" height="100" />
          <rect class="wood" x="274" y="20" width="6" height="100" />
        </svg>
      }
      @case ('file-cabinet-workbench') {
        <svg viewBox="0 0 320 200" role="img" aria-label="Line drawing of a workbench top resting on two three-drawer file cabinets">
          <rect class="wood" x="30" y="60" width="260" height="14" />
          @for (x of cabinetColumns; track x) {
            <g [attr.transform]="'translate(' + x + ' 0)'">
              <rect class="cabinet" x="0" y="74" width="74" height="106" />
              @for (y of drawerRows; track y) {
                <rect class="drawer" x="4" [attr.y]="y" width="66" height="30" />
                <rect class="lid" x="27" [attr.y]="y + 12" width="20" height="4" rx="2" />
              }
            </g>
          }
          <rect class="wood" x="114" y="150" width="92" height="8" />
          <line class="floor" x1="20" y1="180" x2="300" y2="180" />
        </svg>
      }
      @default {
        <p class="generic">{{ name() }}</p>
      }
    }
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      height: 100%;
    }
    svg {
      display: block;
      width: 100%;
      height: 100%;
    }
    .wood {
      fill: var(--pine);
      stroke: var(--blade);
      stroke-width: 1.25;
    }
    .cabinet {
      fill: var(--paper);
      stroke: var(--blade);
      stroke-width: 1.25;
    }
    .dark {
      fill: var(--blade);
    }
    .lid {
      fill: var(--orange);
    }
    .drawer {
      fill: none;
      stroke: var(--graphite);
      stroke-width: 1;
    }
    .floor {
      stroke: var(--graphite);
    }
    .generic {
      display: grid;
      place-items: center;
      height: 100%;
      margin: 0;
      padding: var(--space-16);
      box-sizing: border-box;
      text-align: center;
      font-family: var(--font-display);
      font-weight: 800;
      font-size: 28px;
      line-height: 1;
      text-transform: uppercase;
      color: var(--graphite);
    }
  `,
})
export class ShopDrawing {
  /** The plan's id: picks the drawing. */
  readonly id = input.required<string>();
  /** Shown on the grid panel when the id has no drawing. */
  readonly name = input.required<string>();

  protected readonly batteryColumns = [52, 90, 128, 166, 204, 242];
  protected readonly drillColumns = [60, 118, 176, 234];
  protected readonly cabinetColumns = [40, 206];
  protected readonly drawerRows = [78, 112, 146];
}
