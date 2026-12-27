import { Component, ElementRef, afterNextRender, computed, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { formatMoney } from '../../core/format-money';
import { HealthService } from '../../core/health.service';
import { PlansService } from '../../core/plans.service';
import { CONTACTS, LAST_UPDATED } from '../fine-print/fine-print';

/**
 * Legal and privacy: Safety, Terms, Privacy and Contact; Paid plans when a paid plan is listed (PA-D10); Store links
 * and Email show outside production only (EP-Site-Shell/CR-14). The index stays in view and marks the part being read.
 */
@Component({
  selector: 'app-legal',
  imports: [RouterLink], // a bare href="#x" would resolve against <base href="/"> and leave the page
  templateUrl: './legal.html',
  styleUrl: './legal.css',
  host: { '(window:scroll)': 'mark()', '(window:resize)': 'mark()' },
})
export class Legal {
  protected readonly formatMoney = formatMoney;
  protected readonly updated = LAST_UPDATED;
  protected readonly contacts = CONTACTS;
  protected readonly health = inject(HealthService);
  protected readonly paid = toSignal(
    inject(PlansService).plans$.pipe(map((plans) => plans.some((p) => p.access === 'paid'))),
    { initialValue: false },
  );

  protected readonly parts = computed(() => [
    { id: 'safety', label: 'Safety' },
    { id: 'terms', label: 'Terms' },
    ...(this.paid() ? [{ id: 'paid', label: 'Paid plans' }] : []),
    ...(this.health.showDrafts() ? [{ id: 'store-links', label: 'Store links' }, { id: 'email', label: 'Email' }] : []),
    { id: 'privacy', label: 'Privacy' },
    { id: 'contact', label: 'Contact' },
  ]);
  /** The part being read; none above the first. */
  protected readonly current = signal<string | null>(null);
  private readonly index = viewChild.required<ElementRef<HTMLElement>>('index');

  constructor() {
    afterNextRender(() => this.mark());
  }

  protected mark(): void {
    const ids = this.parts().map(({ id }) => id).filter((id) => document.getElementById(id)); // none once the reader has left
    if (!ids.length) return;
    const atEnd = innerHeight + scrollY > document.documentElement.scrollHeight - 4;
    const reached = ids.filter((id) => document.getElementById(id)!.getBoundingClientRect().top < innerHeight * 0.35);
    const now = (scrollY > 0 && atEnd ? ids : reached).at(-1) ?? null;
    if (now === this.current()) return;
    this.current.set(now);
    // On a phone the index scrolls sideways: bring the marked link into it.
    const bar = this.index().nativeElement.firstElementChild as HTMLElement;
    const link = bar.children[this.parts().findIndex(({ id }) => id === now)] as HTMLElement | undefined;
    bar.scrollLeft = link ? link.offsetLeft - bar.offsetLeft - 60 : 0;
  }
}
