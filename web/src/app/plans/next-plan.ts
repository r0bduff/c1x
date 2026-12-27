import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { PlanSummary } from '../api/models';
import { formatMoney } from '../core/format-money';
import { PlansService } from '../core/plans.service';
import { PlanPicture } from './plan-picture';

/** Another plan at the end of a page in the ink look: its drawing, name and price, all one link. */
@Component({
  selector: 'app-next-plan',
  imports: [PlanPicture, RouterLink],
  template: `
    <a [routerLink]="path()">
      <app-plan-picture [plan]="plan()" [named]="false" />
      <h3>{{ plan().name }}<span>{{ price() }}</span></h3>
    </a>
  `,
  styles: `
    a { display: block; text-decoration: none; }
    app-plan-picture { border: 2px solid var(--ink); border-radius: 14px; }
    h3 { display: flex; justify-content: space-between; gap: 14px; margin-top: 14px; font-size: clamp(21px, 1.7vw, 28px); line-height: 1.1; }
  `,
})
export class NextPlan {
  private readonly plans = inject(PlansService);
  readonly plan = input.required<PlanSummary>();
  protected readonly path = computed(() => this.plans.pagePath(this.plan()));
  protected readonly price = computed(() => {
    const cents = this.plan().priceNowCents;
    return cents == null ? 'Free' : formatMoney(cents).replace(/\.00$/, '');
  });
}
