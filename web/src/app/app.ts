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
    // TODO(Robert): call this.health.getHealth() and subscribe.
    //  - On success: set apiStatus to the status from the response.
    //  - On error (API down, 404, 500): set apiStatus to something like 'unreachable'.
    //    Hint: subscribe({ next: ..., error: ... }).
    this.health.getHealth()
  }
}
