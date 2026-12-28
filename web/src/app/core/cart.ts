import { Injectable, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { of, switchMap } from 'rxjs';
import { PlansService } from './plans.service';

type Inputs = Record<string, string>;
type Stored = { ids: string[]; sizes: Record<string, Inputs> };

/**
 * The cart (EP-Paid-Plans PA-D34): plan ids kept in this browser, each once. Names and prices always come from the plans
 * list, so a plan that is owned, free or gone isn't in it. `sizes` is the size each plan had when it was added; it stays
 * after buying, so My plans opens the plan at that size.
 */
@Injectable({ providedIn: 'root' })
export class Cart {
  private readonly plans = inject(PlansService);
  private readonly stored = signal<Stored>(read());
  private readonly list = toSignal(this.plans.plans$, { initialValue: [] });
  private readonly filled = computed(() => this.stored().ids.length > 0);
  /** Asked for only while something is in the cart. */
  private readonly owned = toSignal(
    toObservable(this.filled).pipe(switchMap((filled) => (filled ? this.plans.ownedPlanIds$ : of<string[]>([])))),
    { initialValue: [] as string[] },
  );

  readonly lines = computed(() => this.stored().ids.flatMap((id) => {
    const plan = this.list().find((p) => p.id === id);
    const forSale = plan?.status === 'live' && plan.access === 'paid' && plan.priceNowCents != null;
    return forSale && !this.owned().includes(id) ? [{ ...plan, priceNowCents: plan.priceNowCents! }] : [];
  }));
  readonly total = computed(() => this.lines().reduce((sum, plan) => sum + plan.priceNowCents, 0));
  /** Goes up each time a page asks for the cart to open; the header opens it. */
  readonly asked = signal(0);

  has(id: string | undefined): boolean {
    return this.lines().some((plan) => plan.id === id);
  }

  size(id: string): Inputs | undefined {
    return this.stored().sizes[id];
  }

  add(id: string, size: Inputs): void {
    this.change(({ ids, sizes }) => ({ ids: [...ids.filter((x) => x !== id), id], sizes: { ...sizes, [id]: size } }));
    this.open();
  }

  open(): void {
    this.asked.update((n) => n + 1);
  }

  remove(gone: string[]): void {
    this.change(({ ids, sizes }) => ({ ids: ids.filter((id) => !gone.includes(id)), sizes }));
  }

  private change(update: (stored: Stored) => Stored): void {
    const next = update(this.stored());
    this.stored.set(next);
    try {
      localStorage.setItem('c1x-cart', JSON.stringify(next));
    } catch {
      // Storage is blocked: the cart lasts for this visit.
    }
  }
}

function read(): Stored {
  try {
    const { ids, sizes } = JSON.parse(localStorage.getItem('c1x-cart') ?? '') as Partial<Stored>;
    if (Array.isArray(ids)) return { ids, sizes: sizes ?? {} };
  } catch {
    // Nothing kept yet, storage is blocked, or it isn't ours.
  }
  return { ids: [], sizes: {} };
}
