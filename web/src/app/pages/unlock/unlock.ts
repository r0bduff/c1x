import { Location } from '@angular/common';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { PlansApi } from '../../api/plans-api';

const triesKey = 'c1x-confirm-tries';
const maxTries = 5;
const hour = 60 * 60 * 1000;
type Attempts = { count: number; firstTry: number };

@Component({
  selector: 'app-unlock',
  imports: [RouterLink],
  templateUrl: './unlock.html',
  styleUrl: '../recovery.css',
})
export class Unlock {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly token = inject(ActivatedRoute).snapshot.paramMap.get('token');
  private readonly attempts = signal<Attempts | null>(null);
  private memoryOnly = false;
  private timer?: ReturnType<typeof setTimeout>;

  protected readonly state = signal<'checking' | 'ask' | 'sending' | 'ok' | 'error' | 'missing'>('checking');
  protected readonly triesLeft = computed(() => maxTries - (this.attempts()?.count ?? 0));

  constructor() {
    this.refreshAttempts();
    this.destroyRef.onDestroy(() => clearTimeout(this.timer));
    const location = inject(Location);
    if (!this.token) {
      this.state.set('missing');
      return;
    }

    location.replaceState('/unlock', '', location.getState());
    this.api.checkUnlock(this.token).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ joined }) => this.state.set(joined ? 'ok' : 'ask'),
      error: (error) => this.handleError(error.status, 'ask'),
    });
  }

  protected confirm(event: Event, email: string): void {
    event.preventDefault();
    if (!this.token || (this.state() !== 'ask' && this.state() !== 'error')) return;
    this.refreshAttempts();
    if (!this.triesLeft()) return;

    this.state.set('sending');
    const submittedAt = Date.now();
    this.api.confirmUnlock(this.token, email).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ matched }) => {
        // The API omits matched on success. The device interceptor stores any key before this runs.
        if (matched === false) {
          this.refreshAttempts();
          this.recordAttempts(Math.min(maxTries, (this.attempts()?.count ?? 0) + 1), submittedAt);
        }
        this.state.set(matched === false ? 'ask' : 'ok');
      },
      error: (error) => this.handleError(error.status, 'error'),
    });
  }

  private handleError(status: number, fallback: 'ask' | 'error'): void {
    if (status === 429) {
      this.refreshAttempts();
      this.recordAttempts(maxTries, Date.now());
    }
    this.state.set(status === 429 ? 'ask' : fallback);
  }

  private recordAttempts(count: number, startedAt: number): void {
    const attempts = { count, firstTry: this.attempts()?.firstTry ?? startedAt };
    try {
      localStorage.setItem(triesKey, JSON.stringify(attempts));
      this.memoryOnly = false;
    } catch {
      // Keep counting for this visit if browser storage is unavailable.
      this.memoryOnly = true;
    }
    this.showAttempts(attempts);
  }

  private refreshAttempts(): void {
    let attempts = this.attempts();
    if (!this.memoryOnly) {
      try {
        const saved: Attempts | null = JSON.parse(localStorage.getItem(triesKey) ?? 'null');
        if (saved && Number.isInteger(saved.count) && saved.count > 0 && saved.count <= maxTries &&
            Number.isFinite(saved.firstTry)) attempts = saved;
      } catch {
        // Keep the in-memory count if storage is unavailable or unreadable.
      }
    }
    this.showAttempts(attempts);
  }

  private showAttempts(attempts: Attempts | null): void {
    clearTimeout(this.timer);
    const remaining = attempts ? attempts.firstTry + hour - Date.now() : 0;
    this.attempts.set(remaining > 0 ? attempts : null);
    if (remaining > 0) this.timer = setTimeout(() => this.refreshAttempts(), remaining);
  }
}
