import { Component, DestroyRef, ElementRef, effect, inject, signal, untracked, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { NavigationStart, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { Cart } from '../../core/cart';
import { formatMoney } from '../../core/format-money';
import { PlanPicture } from '../../plans/plan-picture';

/**
 * The header's cart button and the cart it opens (EP-Paid-Plans PA-D34): a dropdown, or the whole screen on a phone. It is
 * a native popover, so Escape, a press outside and the return of focus come with it. Nothing is drawn for an empty cart.
 */
@Component({
  selector: 'app-cart',
  imports: [PlanPicture],
  templateUrl: './cart-panel.html',
  styleUrl: './cart-panel.css',
})
export class CartPanel {
  private readonly api = inject(PlansApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');
  protected readonly cart = inject(Cart);
  protected readonly money = formatMoney;
  protected readonly top = signal(0);
  protected readonly isOpen = signal(false);
  protected readonly busy = signal(false);
  protected readonly note = signal('');
  private shown = this.cart.asked();

  constructor() {
    effect(() => {
      const asked = this.cart.asked();
      const panel = this.panel()?.nativeElement;
      if (!panel || asked === this.shown) return;
      this.shown = asked;
      untracked(() => panel.showPopover?.());
    });
    inject(Router).events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationStart) this.panel()?.nativeElement.hidePopover?.();
    });
  }

  protected count(): string {
    const n = this.cart.lines().length;
    return `${n} ${n === 1 ? 'plan' : 'plans'}`;
  }

  /** Under the button, or at the top of the screen when the header has scrolled away. */
  protected place(): void {
    this.top.set(Math.max(16, this.host.getBoundingClientRect().bottom + 12));
  }

  protected toggled(event: Event): void {
    const open = (event as ToggleEvent).newState === 'open';
    this.isOpen.set(open);
    if (!open) this.note.set('');
  }

  protected checkOut(): void {
    this.busy.set(true);
    this.note.set('');
    this.api.checkout(this.cart.lines().map((plan) => plan.id)).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: ({ url }) => window.location.assign(url),
      error: (error: HttpErrorResponse) => {
        const refused: string[] = error.status === 409 ? (error.error?.planIds ?? []) : [];
        const names = this.cart.lines().filter((plan) => refused.includes(plan.id)).map((plan) => plan.name);
        this.note.set(names.length
          ? `${names.join(', ')} left your cart: already yours or no longer for sale.`
          : "Checkout didn't open. Try again.");
        this.cart.remove(refused);
      },
    });
  }
}
