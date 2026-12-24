import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CodeTicket } from '../pages/share-build/ticket';

/** EP-Site-Shell/ST-19 Req 1: the offer, in the same words wherever it shows. */
export const OFFER_WORDS = "Show us your build and we'll give you a code for 50% off your next purchase!";

/**
 * The offer card (ST-19 Req 2), on the finish line and Home. The page that draws it decides whether there is an offer
 * (`PlansService.offer$`). On the finish line it takes the plan and the build page's address to `/share`.
 */
@Component({
  selector: 'app-share-offer',
  imports: [RouterLink, CodeTicket],
  template: `
    <div class="words">
      @if (level() === 2) {
        <h2 class="display">{{ words }}</h2>
      } @else {
        <h3 class="display">{{ words }}</h3>
      }
      <a class="btn btn-orange" routerLink="/share" [queryParams]="query()">Show us your build</a>
    </div>
    <app-code-ticket top="Built one?" />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-24);
      padding: var(--space-20);
      border: 1px solid var(--hairline);
      border-radius: var(--radius-lg);
      background-color: var(--paper);
      background-image:
        linear-gradient(var(--hairline) 1px, transparent 1px),
        linear-gradient(90deg, var(--hairline) 1px, transparent 1px),
        linear-gradient(var(--grid-fine) 1px, transparent 1px),
        linear-gradient(90deg, var(--grid-fine) 1px, transparent 1px);
      background-size: 120px 120px, 120px 120px, 24px 24px, 24px 24px;
      background-position: -1px -1px;
    }
    .words { display: flex; flex-direction: column; align-items: flex-start; gap: var(--space-20); min-width: 0; }
    h2, h3 { margin: 0; font-size: 30px; line-height: 1; }
    @media (min-width: 900px) {
      :host { flex-direction: row; align-items: center; justify-content: space-between; gap: var(--space-32); padding: var(--space-32); }
      h2, h3 { max-width: 620px; font-size: 40px; }
      app-code-ticket { width: 340px; flex: none; }
    }
  `,
})
export class ShareOffer {
  readonly level = input<2 | 3>(2);
  readonly plan = input<string>();
  readonly build = input<string>();
  protected readonly words = OFFER_WORDS;
  protected readonly query = computed(() => ({ plan: this.plan(), build: this.build() }));
}
