import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { PlansService } from '../core/plans.service';
import { PlanCard } from './plan-card';

/**
 * Every plan the API lists, as cards (EP-Home-and-About/ST-01). The Plans page and the Home page put this where
 * their cards go. While the list loads the area holds its height; if the list fails (the shared service gives an
 * empty list then) it says so where the cards would be.
 */
@Component({
  selector: 'app-plan-cards',
  imports: [PlanCard],
  template: `
    @if (plans(); as list) {
      @if (list.length) {
        <ul class="cards">
          @for (plan of list; track plan.id; let i = $index) {
            <li><app-plan-card [plan]="plan" [number]="i + 1" /></li>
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
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-32);
      list-style: none;
      margin: 0;
      padding: 0;
    }
    li {
      flex: 1 1 300px;
      min-width: 0;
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
  /** Undefined while the list loads. */
  protected readonly plans = toSignal(inject(PlansService).plans$);
}
