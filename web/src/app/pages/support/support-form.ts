import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EMPTY, from, map, switchMap } from 'rxjs';
import type { PlanSummary } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';

/** The part of Cloudflare Turnstile's browser API the form uses. */
interface Turnstile {
  render(el: HTMLElement, options: Record<string, unknown>): string;
  reset(id: string): void;
  remove(id: string): void;
}
declare global {
  interface Window {
    turnstile?: Turnstile;
  }
}

/** Adds Turnstile's script the first time this page is opened, so no other page loads it. */
function loadTurnstile(): Promise<Turnstile> {
  return new Promise((resolve, reject) => {
    if (window.turnstile) return resolve(window.turnstile);
    const script = document.createElement('script');
    script.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
    script.onload = () => (window.turnstile ? resolve(window.turnstile) : reject(new Error('Turnstile missing')));
    script.onerror = () => {
      script.remove();
      reject(new Error('Turnstile blocked'));
    };
    document.head.append(script);
  });
}

/** The Support page's form (EP-Paid-Plans/ST-05, board `Support`): posts to ST-11's endpoint with a spam check. */
@Component({
  selector: 'app-support-form',
  imports: [RouterLink],
  templateUrl: './support-form.html',
  styleUrls: ['../recovery.css', './support-form.css'],
})
export class SupportForm {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly check = viewChild<ElementRef<HTMLElement>>('check');

  protected readonly topic = signal('question');
  protected readonly refund = computed(() => this.topic() === 'refund');
  protected readonly paidPlans = toSignal(
    inject(PlansService).plans$.pipe(map((plans) => plans.filter((p) => p.access === 'paid' && p.released))),
    { initialValue: [] as PlanSummary[] },
  );
  protected readonly sending = signal(false);
  protected readonly done = signal('');
  protected readonly problem = signal('');

  private token: string | null = null;
  private widget?: { turnstile: Turnstile; id: string };

  constructor() {
    this.loadSpamCheck();
    this.destroyRef.onDestroy(() => this.removeSpamCheck());
  }

  /** An empty site key means no check (local runs). A failure leaves the slot empty; the next Send tries again. */
  private loadSpamCheck(): void {
    this.api.supportConfig().pipe(
      switchMap(({ turnstileSiteKey: sitekey }) =>
        sitekey ? from(loadTurnstile()).pipe(map((turnstile) => ({ turnstile, sitekey }))) : EMPTY),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      next: ({ turnstile, sitekey }) => {
        const el = this.check()?.nativeElement;
        if (!el || this.widget) return;
        const forget = () => {
          this.token = null;
        };
        const id = turnstile.render(el, {
          sitekey,
          // The flexible widget needs 300 px, which a 360 px phone's card doesn't have. The form is measured: the empty slot is hidden.
          size: el.parentElement!.clientWidth < 300 ? 'compact' : 'flexible',
          callback: (token: string) => (this.token = token),
          'expired-callback': forget,
          'error-callback': forget,
        });
        this.widget = { turnstile, id };
      },
      error: () => {},
    });
  }

  private removeSpamCheck(): void {
    this.widget?.turnstile.remove(this.widget.id);
    this.widget = undefined;
  }

  protected send(event: Event): void {
    event.preventDefault();
    if (this.sending()) return;
    const data = new FormData(event.target as HTMLFormElement);
    const field = (name: string) => String(data.get(name) ?? '');

    const sent = this.token;
    this.token = null;
    this.sending.set(true);
    this.problem.set('');
    this.api.sendSupport({
      topic: this.topic(),
      email: field('email'),
      planId: this.refund() ? field('planId') : null,
      message: field('message'),
      turnstileToken: sent,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ message }) => {
        this.removeSpamCheck();
        this.done.set(message);
      },
      error: ({ error }: HttpErrorResponse) => {
        // A problem has `detail`; a rejected field has `errors`. A network failure has neither.
        const rejected = Object.values<string[]>(error?.errors ?? {})[0]?.[0];
        this.problem.set(error?.detail ?? rejected ?? "That didn't send. Try again.");
        this.sending.set(false);
        // A token works once. With none sent, the check is still running, and a reset would start it over.
        if (!this.widget) this.loadSpamCheck();
        else if (sent) this.widget.turnstile.reset(this.widget.id);
      },
    });
  }
}
