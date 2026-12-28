import { Component, ElementRef, inject, signal } from '@angular/core';
import { PdfBox } from './pdf-box';

/** The PDF box in the ink look: two buttons, and the email box when it is needed. */
@Component({
  selector: 'app-take-it',
  template: `
    <div class="take">
      <button type="button" class="btn" [disabled]="busy()" (click)="download()">Download the PDF</button>
      @if (owned()) {
        <button type="button" class="btn second" [disabled]="busy()" (click)="send($event)">Email it to me</button>
      } @else {
        <button type="button" class="btn second" [attr.aria-expanded]="asking()" (click)="ask()">Email it to me</button>
      }
    </div>
    @if (!owned()) {
      <form novalidate [hidden]="!asking()" (submit)="send($event)">
        <label class="sr-only" for="plan-email">Your email</label>
        <input #email id="plan-email" type="email" name="email" placeholder="Your email" autocomplete="email" aria-describedby="pdf-msg" [attr.aria-invalid]="invalid()" (input)="clear()" />
        <button type="submit" class="btn" [disabled]="busy()">Email it</button>
      </form>
    }
    <p id="pdf-msg" role="status" [class.problem]="problem()">{{ message() }}</p>
  `,
  styles: `
    .take { display: flex; flex-wrap: wrap; gap: 10px; }
    .btn.second { background: var(--surface-raised); color: var(--ink); }
    form { display: flex; gap: 8px; max-width: 430px; margin-top: 12px; }
    input { flex: 1; min-width: 0; min-height: 48px; padding: 0 20px; border: 0; border-radius: 999px; background: var(--surface-raised); color: inherit; font: inherit; }
    p { min-height: 1.45em; margin-top: 12px; }
    p.problem { font-weight: 600; }
    @media (max-width: 480px) { .take .btn { flex: 1; padding: 0 12px; white-space: nowrap; } }
  `,
})
export class TakeIt extends PdfBox {
  protected readonly asking = signal(false);
  private readonly root = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected ask(): void {
    this.asking.update((a) => !a);
    if (this.asking()) setTimeout(() => this.root.querySelector('input')?.focus());
  }
  protected override askAgain(message: string): void {
    this.asking.set(true);
    super.askAgain(message);
    setTimeout(() => this.root.querySelector('input')?.focus());
  }
}
