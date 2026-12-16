import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import type { PlanSummary } from '../../api/models';
import { HealthService } from '../../core/health.service';
import { PlansService } from '../../core/plans.service';

/**
 * Site footer (EP-Site-Shell/ST-05): brand block, the plans the API lists, the site's pages, help and legal
 * links, and the bottom line. Nothing here names a plan; the Plans column is whatever the shared list holds.
 */
@Component({
  selector: 'app-site-footer',
  imports: [RouterLink],
  templateUrl: './site-footer.html',
  styleUrl: './site-footer.css',
})
export class SiteFooter {
  private readonly plansService = inject(PlansService);

  /** Empty until the list answers, and if it fails: then only "All plans →" shows. */
  protected readonly plans = toSignal(this.plansService.plans$, { initialValue: [] as PlanSummary[] });

  /** `v<version>` in production only (EP-Release-Pipeline/ST-04); the app shell starts the health call. */
  private readonly health = inject(HealthService);
  protected readonly build = this.health.build;

  /** The draft pages' links (Resend, Corrections) show outside production only (CR-14, SS-D18). */
  protected readonly drafts = this.health.showDrafts;

  protected pagePath(plan: PlanSummary): string {
    return this.plansService.pagePath(plan);
  }
}
