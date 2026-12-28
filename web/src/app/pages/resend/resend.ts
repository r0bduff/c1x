import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import type { PlanSummary } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';

/** The one answer, whether or not the address is known; Show us your build gives the same (EP-Site-Shell/ST-17 Req 8). */
export const LINK_ON_THE_WAY =
  'If that address has plans or a saved build here, a link is on the way. It can take a few minutes, and it sometimes lands in spam or promotions.';

@Component({
  selector: 'app-resend',
  imports: [RouterLink],
  templateUrl: './resend.html',
  styleUrl: './resend.css',
})
export class Resend {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly onTheWay = LINK_ON_THE_WAY;
  protected readonly state = signal<'ask' | 'sending' | 'done' | 'error'>('ask');

  private readonly plans = toSignal(inject(PlansService).plans$, { initialValue: [] as PlanSummary[] });
  /** Plans whose picture didn't load. */
  protected readonly missing = signal<string[]>([]);
  /** The first four plans with a picture, last first. */
  protected readonly fan = computed(() =>
    this.plans().map(({ id }) => id).filter((id) => !this.missing().includes(id)).slice(0, 4).reverse(),
  );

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
