import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, afterNextRender, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';
import type { PlanSummary } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';
import { injectSpamCheck } from '../../core/spam-check';

/** The Support page's form (EP-Paid-Plans/ST-05, board `Support`): posts to ST-11's endpoint with a spam check. */
@Component({
  selector: 'app-support-form',
  templateUrl: './support-form.html',
  styleUrl: './support-form.css',
})
export class SupportForm {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly check = viewChild<ElementRef<HTMLElement>>('check');

  private readonly route = inject(ActivatedRoute).snapshot;
  /** `/support?message=` starts the message: the build pages' "Report a problem". */
  protected readonly message = this.route.queryParamMap.get('message') ?? '';
  /** `/support#refund` opens on a refund. */
  protected readonly topic = signal(this.route.fragment === 'refund' ? 'refund' : 'question');
  protected readonly refund = computed(() => this.topic() === 'refund');
  protected readonly paidPlans = toSignal(
    inject(PlansService).plans$.pipe(map((plans) => plans.filter((p) => p.access === 'paid' && p.released))),
    { initialValue: [] as PlanSummary[] },
  );
  protected readonly sending = signal(false);
  protected readonly done = signal('');
  protected readonly problem = signal('');

  private readonly spam = injectSpamCheck(this.check);

  constructor() {
    this.spam.load();
    // A started message is why they came: show the form, not the top of the page.
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    if (this.message) afterNextRender(() => host.scrollIntoView?.());
  }

  protected send(event: Event): void {
    event.preventDefault();
    if (this.sending()) return;
    const data = new FormData(event.target as HTMLFormElement);
    const field = (name: string) => String(data.get(name) ?? '');

    const sent = this.spam.take();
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
        this.spam.remove();
        this.done.set(message);
      },
      error: ({ error }: HttpErrorResponse) => {
        // A problem has `detail`; a rejected field has `errors`. A network failure has neither.
        const rejected = Object.values<string[]>(error?.errors ?? {})[0]?.[0];
        this.problem.set(error?.detail ?? rejected ?? "That didn't send. Try again.");
        this.sending.set(false);
        this.spam.again(sent);
      },
    });
  }
}
