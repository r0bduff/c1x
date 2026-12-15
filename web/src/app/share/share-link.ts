import { DOCUMENT } from '@angular/common';
import { Component, DestroyRef, ElementRef, inject, input, signal, viewChild } from '@angular/core';

/**
 * "Share link" and its panel (EP-Plan-Page/ST-06): the design's address, copied in one press. The address is read from
 * the browser when the panel opens, because ST-04 keeps it in step with the design. A native modal dialog gives the
 * focus trap, Escape, the inert background and the return of focus to the button (req 5).
 */
@Component({
  selector: 'app-share-link',
  templateUrl: './share-link.html',
  styleUrl: './share-link.css',
})
export class ShareLink {
  private readonly doc = inject(DOCUMENT);
  /** The summary pill's text, for the sentence in the panel. */
  readonly summary = input('');
  protected readonly address = signal('');
  protected readonly copied = signal(false);
  protected readonly manual = signal(false);
  /** Only where the browser can share (req 4). */
  protected readonly canShare = typeof navigator !== 'undefined' && typeof navigator.share === 'function';
  /** Touch devices have no Ctrl+C to fall back on, so the button names the long press. */
  protected readonly touch = typeof matchMedia === 'function' && matchMedia('(pointer: coarse)').matches;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('panel');
  private readonly addressBox = viewChild.required<ElementRef<HTMLElement>>('addressBox');
  private timer?: ReturnType<typeof setTimeout>;

  constructor() {
    // Leaving the page (browser Back) while open removes the dialog without a close event: unlock scroll anyway.
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.timer);
      this.closed();
    });
  }

  protected open(): void {
    this.address.set(this.doc.location.href);
    this.copied.set(false);
    this.manual.set(false);
    this.dialog().nativeElement.showModal();
    this.doc.documentElement.style.overflow = 'hidden'; // page scroll is locked while open
  }

  protected closed(): void {
    this.doc.documentElement.style.overflow = '';
  }

  protected close(): void {
    this.dialog().nativeElement.close();
  }

  /** A tap on the backdrop lands on the dialog element itself; its card fills the rest. */
  protected backdrop(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement) this.close();
  }

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.address());
    } catch {
      // Refused: select the address for a hand copy, no error (AC3).
      this.manual.set(true);
      const range = this.doc.createRange();
      range.selectNodeContents(this.addressBox().nativeElement);
      const selection = this.doc.defaultView?.getSelection();
      selection?.removeAllRanges();
      selection?.addRange(range);
      return;
    }
    this.manual.set(false);
    this.copied.set(true);
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.copied.set(false), 2000);
  }

  protected share(): void {
    // Cancelling the share sheet rejects; nothing to report.
    navigator.share({ title: 'My Cut Once design', url: this.address() }).catch(() => undefined);
  }
}
