import { Component, DestroyRef, ElementRef, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { PlansService } from '../../core/plans.service';
import { canDrawInk } from '../../ink/can-draw-ink';

/** EP-Home-and-About/ST-02, in the ink look (HA-D20): Robert's story beside the wall it started with, and the support address. */
@Component({
  selector: 'app-about',
  imports: [RouterLink],
  templateUrl: './about.html',
  styleUrl: './about.css',
})
export class About {
  private readonly plans = inject(PlansService);
  /** The words stay; they are a link while there is an offer (EP-Site-Shell/ST-19 Req 6, 7). */
  protected readonly offer = toSignal(this.plans.offer$, { initialValue: false });
  /** No drawing in this browser: a picture of the wall. */
  protected readonly picture = signal(false);

  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private gone = false;
  private scene?: { dispose(): void };

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.gone = true;
      this.scene?.dispose();
    });
    afterNextRender(() => void this.draw());
  }

  private async draw(): Promise<void> {
    try {
      if (!canDrawInk()) throw new Error('no 3D');
      const { createAboutScene } = await import('./about-scene');
      if (!this.gone) this.scene = createAboutScene(this.canvas().nativeElement);
    } catch {
      if (!this.gone) this.picture.set(true);
    }
  }
}
