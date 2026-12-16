import { Component, OnInit, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs';
import { HealthService } from './core/health.service';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { EnvBanner } from './layout/env-banner/env-banner';
import { SiteFooter } from './layout/site-footer/site-footer';
import { SiteHeader } from './layout/site-header/site-header';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, SiteHeader, SiteFooter, EnvBanner],
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly health = inject(HealthService);

  /** The running build (EP-Release-Pipeline/ST-04): a banner outside production, the version in production's footer. */
  protected readonly build = this.health.build;

  /**
   * Home's opener (EP-Home-and-About/ST-04) carries its own logo and sits right at the top, so on Home the header
   * floats over it (EP-Site-Shell/ST-03 requirement 7). The address the page was opened on says it before the first
   * navigation ends, so a deep link never flashes the wrong header.
   */
  protected readonly atHome = toSignal(
    inject(Router).events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects.split(/[?#]/)[0] === '/'),
    ),
    { initialValue: location.pathname === '/' },
  );

  ngOnInit(): void {
    // The app shell is created once per page load, so this is the one health call (ST-04 AC4).
    // Not awaited: the page renders straight away, and the banner or version appears if it answers.
    this.health.load();
  }
}
