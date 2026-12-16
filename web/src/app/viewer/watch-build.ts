import { Component, input } from '@angular/core';
import type { PartsViewer } from './parts-viewer';

/**
 * The "Watch it build" button and its caption (CR-16), for the page to put under its model: `<app-watch-build [viewer]="v" />`
 * with `v` the page's viewer. It shows only while that viewer has a 3D model with steps to play, reads "Skip to the end"
 * while the build plays, and says the step's caption. Its two parts join the page's flex row (the host adds no box of its
 * own); the page says how wide the caption is with `--watch-text` (a `flex` value; the default sits beside the button) and
 * where it goes in the row with `--watch-text-order`.
 */
@Component({
  selector: 'app-watch-build',
  template: `
    @if (viewer().canWatch()) {
      <button type="button" (click)="viewer().toggleWatch()">
        @if (!viewer().watching()) {
          <svg width="14" height="14" viewBox="0 0 14 14" aria-hidden="true"><path d="M3 1.5l9 5.5-9 5.5z" /></svg>
        }
        {{ viewer().watching() ? 'Skip to the end' : 'Watch it build' }}
      </button>
      <span class="type-body" aria-live="polite">{{ viewer().caption() }}</span>
    }
  `,
  styles: `
    :host {
      display: contents;
    }
    button {
      display: inline-flex;
      align-items: center;
      gap: var(--space-8);
      min-height: 44px;
      padding: 0 var(--space-24);
      border: 1px solid var(--ink);
      border-radius: var(--radius-pill);
      background: var(--paper);
      color: var(--ink);
      font: inherit;
      font-weight: 600;
      white-space: nowrap;
      cursor: pointer;
    }
    button:focus-visible {
      outline: 3px solid var(--ink);
      outline-offset: 3px;
    }
    path {
      fill: var(--ink);
    }
    span {
      flex: var(--watch-text, 1 1 220px);
      order: var(--watch-text-order, 0);
      min-height: 1lh; /* one line held, so the words appearing move nothing */
      color: var(--ink);
    }
  `,
})
export class WatchBuild {
  readonly viewer = input.required<PartsViewer>();
}
