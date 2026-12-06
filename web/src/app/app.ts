import { Component, OnInit, inject, signal } from '@angular/core';
import { HealthService } from './core/health.service';
import { RouterLink, RouterOutlet } from '@angular/router';
import { SiteHeader } from './layout/site-header/site-header';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, SiteHeader],
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly health = inject(HealthService);

  /** Text shown on the page. The template re-renders whenever this signal is set. */
  protected readonly apiStatus = signal('checking…');

  ngOnInit(): void {
    this.health.getHealth().subscribe({
      next: (response) => this.apiStatus.set(response.status),
      error: () => this.apiStatus.set('unreachable'),
    });
  }
}
