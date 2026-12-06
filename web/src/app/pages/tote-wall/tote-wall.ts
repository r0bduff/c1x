import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PartsViewer } from '../../viewer/parts-viewer';
import { demoToteWallBoxes } from '../../viewer/demo-tote-wall';

/**
 * PLACEHOLDER for the configurator (M3, docs/design/mockups/configurator.mockup.html).
 * For now it shows the demo model in drag mode, so the header's "Configure a plan" leads somewhere real.
 */
@Component({
  selector: 'app-tote-wall',
  imports: [RouterLink, PartsViewer],
  template: `
    <main class="page">
      <h1>Tote storage wall</h1>
      <p class="type-lead">The configurator is in the shop. Until it's ready, drag the model to turn it.</p>
      <div class="frame">
        <app-parts-viewer [boxes]="demo.boxes" [overallWidth]="demo.overallWidth" mode="drag" />
        <span class="type-label hint">Drag to turn</span>
      </div>
      <p class="type-dimension stats">114 in wide · 5 bays × 5 rows · 25 totes</p>
      <a routerLink="/" class="btn btn-black">Back to home</a>
    </main>
  `,
  styles: `
    .page {
      max-width: 1100px;
      margin: 0 auto;
      box-sizing: border-box;
      padding: var(--space-24) 32px var(--space-64);
    }
    h1 {
      margin: 0 0 var(--space-16);
      font-family: var(--font-display);
      font-weight: 700;
      font-size: 44px;
      line-height: 1;
    }
    .type-lead { margin: 0 0 var(--space-24); max-width: 34em; }
    .frame {
      position: relative;
      aspect-ratio: 16 / 10;
      background: var(--surface-raised);
      border: 1px solid var(--hairline);
      border-radius: var(--radius-lg);
      overflow: hidden;
      cursor: grab;
    }
    .hint { position: absolute; left: var(--space-24); top: 22px; color: var(--graphite); }
    .stats { color: var(--graphite); margin: var(--space-16) 0 var(--space-24); }
    @media (max-width: 899.98px) {
      .page { padding-inline: var(--space-24); }
    }
  `,
})
export class ToteWall {
  protected readonly demo = demoToteWallBoxes();
}
