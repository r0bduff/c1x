import { DOCUMENT, NgTemplateOutlet } from '@angular/common';
import { Component, DestroyRef, ElementRef, inject, input, signal, viewChild } from '@angular/core';

/**
 * "Share link" and its panel (EP-Plan-Page/ST-06): the design's address, copied in one press. The address is read from
 * the browser when the panel opens, because ST-04 keeps it in step with the design. A native modal dialog gives the
 * focus trap, Escape, the inert background and the return of focus to the button (req 5). With `inline` it is drawn as a
 * section of the page instead, with no button or dialog (EP-Plan-Page/CR-13); on a desktop the "Share link" button
 * scrolls to that section when the page has it, rather than opening the dialog.
 */
@Component({
  selector: 'app-share-link',
  imports: [NgTemplateOutlet],
  templateUrl: './share-link.html',
  styleUrl: './share-link.css',
})
export class ShareLink {
  private readonly doc = inject(DOCUMENT);
  /** The summary pill's text, for the sentence in the panel. */
  readonly summary = input('');
  /** Draw the panel as a page section ("Share this build") instead of a button and its dialog. */
  readonly inline = input(false);
  protected readonly address = signal('');
  protected readonly copied = signal(false);
  protected readonly manual = signal(false);
  /** Only where the browser can share (req 4). */
  protected readonly canShare = typeof navigator !== 'undefined' && typeof navigator.share === 'function';
  /** Touch devices have no Ctrl+C to fall back on, so the button names the long press. */
  protected readonly touch = typeof matchMedia === 'function' && matchMedia('(pointer: coarse)').matches;
  private readonly dialog = viewChild<ElementRef<HTMLDialogElement>>('panel');
  private readonly addressBox = viewChild.required<ElementRef<HTMLElement>>('addressBox');
  private timer?: ReturnType<typeof setTimeout>;

  constructor() {
    // Leaving the page (browser Back) while open removes the dialog without a close event: unlock scroll anyway.
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.timer);
      this.closed();
    });
  }

  /** The address shown and copied: the dialog's is read when it opens; the inline one is always the page's current address (ST-04). */
  protected shownAddress(): string {
    return this.inline() ? this.designAddress() : this.address();
  }

  private designAddress(): string {
    // The checkout return can still be waiting for its first claim response.
    const url = new URL(this.doc.location.href);
    if (url.searchParams.has('session_id')) url.searchParams.delete('session_id');
    return url.href;
  }

  protected open(): void {
    // A desktop has the section in the page (the plan page draws it): go there rather than cover the page.
    const section = matchMedia('(min-width: 900px)').matches ? this.doc.getElementById('share-build') : null;
    if (section) {
      section.scrollIntoView();
      section.focus({ preventScroll: true });
      return;
    }
    this.address.set(this.designAddress());
    this.copied.set(false);
    this.manual.set(false);
    this.dialog()!.nativeElement.showModal();
    this.doc.documentElement.style.overflow = 'hidden'; // page scroll is locked while open
  }

  protected closed(): void {
    this.doc.documentElement.style.overflow = '';
  }

  protected close(): void {
    this.dialog()?.nativeElement.close();
  }

  /** A tap on the backdrop lands on the dialog element itself; its card fills the rest. */
  protected backdrop(event: MouseEvent): void {
    if (event.target === this.dialog()?.nativeElement) this.close();
  }

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.shownAddress());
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
    navigator.share({ title: 'My Cut Once design', url: this.shownAddress() }).catch(() => undefined);
  }
}
