import type { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { PlansApi } from '../../api/plans-api';
import { isEmail } from '../../core/email';

export type PdfRequest = { version: number; inputs: Record<string, string> };
export type PdfOffer = { planId: string; request: PdfRequest; owned: boolean };

const DOWNLOADING = 'Your PDF is downloading: this size, the shopping list, the cut list and the build steps.';
const NEEDS_EMAIL = 'Enter your email to get the PDF.';
const EMAILED = 'We’ve emailed it to you. Check your inbox.';
const BAD_EMAIL = 'Enter an email address like name@example.com.';
const TOO_MANY = 'Too many tries. Try again in an hour.';
/** The download's limit is by the minute, the email's by the hour (ST-08, ST-12). */
const TOO_MANY_PDFS = 'Too many tries. Try again in a minute.';
const NO_PDF = 'The PDF couldn’t be made just now. Try Email it to me instead.';
const NOT_SENT = 'That didn’t send. Try again.';

/**
 * The plan page's PDF box (EP-Builds-and-Guide/ST-13): download or email the PDF of the size on screen. The free plan's
 * needs an email once; an owned plan's needs none. A plan that is paid for and not owned gets no box at all.
 */
@Component({
  selector: 'app-pdf-box',
  templateUrl: './pdf-box.html',
  styleUrl: './plan-tail.css',
})
export class PdfBox {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);

  readonly planId = input.required<string>();
  /** The size on screen: the version and inputs of the model being shown. */
  readonly request = input.required<PdfRequest>();
  readonly owned = input(false);

  private readonly field = viewChild<ElementRef<HTMLInputElement>>('email');
  protected readonly busy = signal(false);
  protected readonly message = signal('');
  protected readonly problem = signal(false);
  protected readonly invalid = signal(false);

  protected download(): void {
    if (this.busy()) return;
    this.start();
    const request = this.request();
    this.api.pdf(this.planId(), request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (pdf) => this.saveFile(pdf),
      // The only 403 here is PDF_NEEDS_EMAIL, and only the free plan answers it.
      error: (error: HttpErrorResponse) =>
        error.status === 403 && !this.owned()
          ? this.emailThenDownload(request)
          : this.fail(error.status === 429 ? TOO_MANY_PDFS : NO_PDF),
    });
  }

  private emailThenDownload(request: PdfRequest): void {
    const email = this.typed();
    if (!isEmail(email)) return this.askAgain(email ? BAD_EMAIL : NEEDS_EMAIL);

    // The device key in the answer is stored by the interceptor, so the second call carries it.
    this.api.emailPdf(this.planId(), { ...request, email }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () =>
        this.api.pdf(this.planId(), request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
          next: (pdf) => this.saveFile(pdf),
          error: (error: HttpErrorResponse) => {
            // Saved with this email on another device (PA-D18): the email just sent is the way in.
            if (error.status === 403) this.say(EMAILED);
            else this.fail(error.status === 429 ? TOO_MANY_PDFS : NO_PDF);
          },
        }),
      error: (error: HttpErrorResponse) => this.emailFailed(error),
    });
  }

  protected send(event: Event): void {
    event.preventDefault();
    if (this.busy()) return;
    this.start();
    const owned = this.owned();
    const email = this.typed();
    if (!owned && !isEmail(email)) return this.askAgain(BAD_EMAIL);

    this.api.emailPdf(this.planId(), owned ? this.request() : { ...this.request(), email })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () =>
          this.say(owned
            ? 'On its way to the email you bought with: the PDF and the link to this build.'
            : `On its way to ${email}: the PDF and a link to your build.`),
        error: (error: HttpErrorResponse) => this.emailFailed(error),
      });
  }

  protected clear(): void {
    this.message.set('');
    this.invalid.set(false);
  }

  private typed(): string {
    return this.field()?.nativeElement.value.trim() ?? '';
  }

  private start(): void {
    this.clear();
    this.busy.set(true);
  }

  private say(message: string, problem = false): void {
    this.busy.set(false);
    this.problem.set(problem);
    this.message.set(message);
  }

  private fail(message: string): void {
    this.say(message, true);
  }

  /** The email box is what's wrong: say so and put the person in it. */
  protected askAgain(message: string): void {
    this.invalid.set(true);
    this.fail(message);
    this.field()?.nativeElement.focus();
  }

  private emailFailed(error: HttpErrorResponse): void {
    if (error.error?.code === 'EMAIL_INVALID') this.askAgain(BAD_EMAIL);
    else this.fail(error.status === 429 ? TOO_MANY : NOT_SENT);
  }

  private saveFile(pdf: Blob): void {
    const url = URL.createObjectURL(pdf);
    const link = document.createElement('a');
    link.href = url;
    link.download = `cutonce-${this.planId()}.pdf`;
    document.body.append(link);
    link.click();
    link.remove();
    // Not at once: Safari reads the file after the click returns.
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
    this.say(DOWNLOADING);
  }
}
