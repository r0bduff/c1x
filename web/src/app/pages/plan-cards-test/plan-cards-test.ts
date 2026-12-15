import { Component } from '@angular/core';
import { PlanCards } from '../../plans/plan-cards';

/**
 * A page that only holds the plan cards, so browser tests can measure them at phone and desktop width
 * (EP-Home-and-About/ST-01.AC7). Nothing links here. ST-03 (Plans) and ST-06 (Home) put the cards on real pages;
 * this page can go then.
 */
@Component({
  selector: 'app-plan-cards-test',
  imports: [PlanCards],
  template: `<main class="page-wide"><app-plan-cards /></main>`,
  styles: `
    main {
      padding-block: var(--space-24);
    }
  `,
})
export class PlanCardsTest {}
