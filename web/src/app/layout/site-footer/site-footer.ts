import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { HealthService } from '../../core/health.service';
import { PlansService } from '../../core/plans.service';

/**
 * Site footer (EP-Site-Shell/ST-05, trimmed by EP-Paid-Plans/ST-05 to the `Footer` board): brand block, the site's
 * pages and the bottom line. It lists no single plan.
 */
@Component({
  selector: 'app-site-footer',
  imports: [RouterLink],
  templateUrl: './site-footer.html',
  styleUrl: './site-footer.css',
})
export class SiteFooter {
  /** "Show us your build" joins the Plans column while there is an offer (EP-Site-Shell/ST-19). */
  protected readonly offer = toSignal(inject(PlansService).offer$, { initialValue: false });
  /** `v<version>` in production only (EP-Release-Pipeline/ST-04); the app shell starts the health call. */
  protected readonly build = inject(HealthService).build;
}
