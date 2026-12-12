import { Component, DestroyRef, ElementRef, afterNextRender, inject, input, signal, viewChild } from '@angular/core';

/**
 * The sheet a figure sits on (EP-Drawings/ST-03): drafting grid behind the drawing, a vertical `FIG_nn` tag at the
 * left and a caption under it. It knows nothing about what it frames, so the Home page can put its own drawing in it.
 * It measures the room the drawing may use; the drawing's owner reads `width()` through a template reference:
 *
 *   <app-figure-frame #f [number]="1" caption="Front elevation">
 *     @if (f.width() > 0) { <app-plan-drawing [width]="f.width()" ... /> }
 *   </app-figure-frame>
 */
@Component({
  selector: 'app-figure-frame',
  template: `
    <figure [class.dimmed]="dimmed()">
      <span class="tag">{{ tag() }}</span>
      <div class="body">
        <div #room class="room"><ng-content /></div>
        <figcaption>{{ tag() }} · {{ caption() }}</figcaption>
      </div>
    </figure>
  `,
  styles: `
    :host {
      display: block;
    }
    figure {
      display: flex;
      box-sizing: border-box;
      margin: 0;
      border: 1px solid var(--hairline);
      border-radius: var(--radius-md);
      overflow: hidden;
      background-color: var(--paper);
      /* The drafting grid of the home opener: a coarse 120 px line over a fine 24 px one. */
      background-image:
        linear-gradient(var(--hairline) 1px, transparent 1px), linear-gradient(90deg, var(--hairline) 1px, transparent 1px),
        linear-gradient(var(--grid-fine) 1px, transparent 1px), linear-gradient(90deg, var(--grid-fine) 1px, transparent 1px);
      background-size: 120px 120px, 120px 120px, 24px 24px, 24px 24px;
      background-position: -1px -1px;
    }
    /* A design the page can't build right now: the last good drawing stays, dimmed like the model. */
    .dimmed {
      opacity: 0.5;
    }
    .tag {
      flex: none;
      box-sizing: border-box;
      padding: var(--space-16) var(--space-4);
      writing-mode: vertical-rl;
      transform: rotate(180deg);
      color: var(--orange-ink);
      font: 500 12px/16px var(--font-mono);
      letter-spacing: 0.04em;
    }
    .body {
      flex: 1;
      min-width: 0;
      padding: var(--space-16) var(--space-16) var(--space-8) var(--space-8);
    }
    figcaption {
      margin-top: var(--space-8);
      color: var(--graphite);
      font: 12px/16px var(--font-mono);
    }
  `,
})
export class FigureFrame {
  /** The figure's number on its page: FIG_01 is 1. Positional, never stored by a plan (DR-D10). */
  readonly number = input.required<number>();
  readonly caption = input.required<string>();
  readonly dimmed = input(false);
  /** The room the drawing may use, in pixels; 0 until measured. */
  readonly width = signal(0);
  protected readonly tag = () => `FIG_${String(this.number()).padStart(2, '0')}`;
  private readonly room = viewChild.required<ElementRef<HTMLElement>>('room');

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const room = this.room().nativeElement;
      const watch = new ResizeObserver(() => this.width.set(room.clientWidth));
      watch.observe(room);
      this.width.set(room.clientWidth);
      destroyRef.onDestroy(() => watch.disconnect());
    });
  }
}
