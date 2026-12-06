import { Component, OnInit, inject, signal } from '@angular/core';
import { HealthService } from './core/health.service';

@Component({
  selector: 'app-root',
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
