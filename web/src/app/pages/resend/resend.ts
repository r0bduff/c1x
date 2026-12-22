import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { PlansApi } from '../../api/plans-api';

@Component({
  selector: 'app-resend',
  imports: [RouterLink],
  templateUrl: './resend.html',
  styleUrl: '../recovery.css',
})
export class Resend {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly state = signal<'ask' | 'sending' | 'done' | 'error'>('ask');

  protected send(event: Event, email: string): void {
    event.preventDefault();
    if (this.state() === 'sending' || this.state() === 'done') return;

    this.state.set('sending');
    this.api.plansBack(email).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.state.set('done'),
      error: (error) => this.state.set(error.status === 0 ? 'error' : 'done'),
    });
  }
}
