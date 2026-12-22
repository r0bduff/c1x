import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HealthService } from '../../core/health.service';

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
  /** `v<version>` in production only (EP-Release-Pipeline/ST-04); the app shell starts the health call. */
  protected readonly build = inject(HealthService).build;
}
