import { Component, OnInit, inject } from '@angular/core';
import { HealthService } from './core/health.service';
import { RouterOutlet } from '@angular/router';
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

  ngOnInit(): void {
    // The app shell is created once per page load, so this is the one health call (ST-04 AC4).
    // Not awaited: the page renders straight away, and the banner or version appears if it answers.
    this.health.load();
  }
}
