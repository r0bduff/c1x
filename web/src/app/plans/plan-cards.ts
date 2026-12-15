import { Component, input } from '@angular/core';
import type { PlanSummary } from '../api/models';
import { PlanCard } from './plan-card';

/**
 * The plans as cards in a list (EP-Home-and-About/CR-07). The page hands over the plan list: undefined while it
 * loads (the area holds its height), empty when it failed (the shared service gives an empty list then), where the
 * area says so instead. `featureFree` spans free plans' cards two columns on wide screens (the Plans page).
 */
@Component({
  selector: 'app-plan-cards',
  imports: [PlanCard],
  template: `
    @if (plans(); as list) {
      @if (list.length) {
        <ul class="cards">
          @for (plan of list; track plan.id) {
            <li [class.featured]="featureFree() && plan.access === 'free'">
              <app-plan-card
                [plan]="plan"
                [form]="form()"
                [level]="level()"
                [featured]="featureFree() && plan.access === 'free'"
              />
            </li>
          }
        </ul>
      } @else {
        <p class="notice" role="status">The plans are taking a break. Try again in a moment.</p>
      }
    } @else {
      <div class="holding" aria-busy="true"></div>
    }
  `,
  styles: `
    :host {
      display: block;
    }
    .cards {
      display: grid;
      grid-template-columns: 1fr;
      gap: var(--space-32);
      list-style: none;
      margin: 0;
      padding: 0;
    }
    li {
      min-width: 0;
    }
    @media (min-width: 900px) {
      .cards {
        grid-template-columns: repeat(3, 1fr);
      }
      li.featured {
        grid-column: span 2;
      }
    }
    .holding,
    .notice {
      min-height: 480px;
    }
    .notice {
      display: grid;
      place-items: center;
      margin: 0;
      text-align: center;
      font-size: 17px;
      line-height: 26px;
      color: var(--graphite);
    }
  `,
})
export class PlanCards {
  readonly plans = input.required<PlanSummary[] | undefined>();
  readonly form = input<'plans' | 'home'>('plans');
  readonly level = input<2 | 3>(2);
  readonly featureFree = input(false);
}
