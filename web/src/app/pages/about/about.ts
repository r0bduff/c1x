import { Component, DestroyRef, ElementRef, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { PlansService } from '../../core/plans.service';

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
  /** No drawing in this browser, or no answer to draw: a picture of the finished wall. */
  protected readonly picture = signal(false);

  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly story = viewChild.required<ElementRef<HTMLElement>>('story');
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
      const { canDrawInk } = await import('../../ink/ink-stage');
      if (!canDrawInk()) throw new Error('no 3D');
      const [{ createAboutScene }, answer] = await Promise.all([import('./about-scene'), firstValueFrom(this.plans.defaultBuild('tote-wall'))]);
      if (this.gone) return;
      if (answer?.outcome !== 'ok') throw new Error('no parts');
      const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
      this.scene = createAboutScene(this.canvas().nativeElement, this.story().nativeElement, answer, still);
    } catch {
      if (!this.gone) this.picture.set(true);
    }
  }
}
