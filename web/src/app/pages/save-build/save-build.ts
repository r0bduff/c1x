import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PlansApi } from '../../api/plans-api';
import { injectBuildSource } from '../build/build-source';
import { buildSize } from '../build/saved-progress';
import { NotFound } from '../not-found/not-found';

@Component({
  selector: 'app-save-build',
  imports: [RouterLink, NotFound],
  templateUrl: './save-build.html',
  styleUrls: ['../recovery.css', './save-build.css'],
})
export class SaveBuildPage {
  private readonly api = inject(PlansApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly source = injectBuildSource();
  protected readonly sending = signal(false);
  protected readonly invalid = signal(false);
  protected readonly error = signal('');

  protected clearError(): void {
    this.invalid.set(false);
    this.error.set('');
  }

  protected save(event: Event, address: string): void {
    event.preventDefault();
    const result = this.source.result();
    if (this.sending() || !result || this.source.card()?.access !== 'free') return;
    const email = address.trim();
    this.clearError();
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      this.invalid.set(true);
      this.error.set('Enter your email first, like name@example.com. The build guide needs it.');
      return;
    }

    const queryParams = this.route.snapshot.queryParams;
    this.sending.set(true);
    this.api.saveBuild({ ...buildSize(result.plan, this.source.query()), email }).pipe(
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      // The device interceptor stores any key before navigation. The guide checks access through /me.
      next: () => void this.router.navigate(['/', result.plan.id, 'build'], { queryParams, replaceUrl: true }),
      error: (error) => {
        this.sending.set(false);
        this.error.set(error.status === 429 ? 'Too many builds saved. Try again in an hour.' : 'Your build couldn’t be saved. Try again.');
      },
    });
  }
}
