import { Injectable, signal } from '@angular/core';
import type { Shopping, ShoppingLine } from '../api/models';

export type StoreId = 'home-depot' | 'lowes';
/** The two stores the visitor can switch between (EP-Plan-Page/CR-12 req 1). */
export const STORES: { id: StoreId; name: string }[] = [
  { id: 'home-depot', name: 'Home Depot' },
  { id: 'lowes', name: "Lowe's" },
];
/** Names for the store ids a link can carry; an id not listed shows as sent. */
const STORE_NAMES: Record<string, string> = {
  'home-depot': 'Home Depot',
  lowes: "Lowe's",
  costco: 'Costco',
  'sams-club': "Sam's Club",
};
export const storeName = (id: string) => STORE_NAMES[id] ?? id;

const STORE_KEY = 'c1x-store';
const PRICES_KEY = 'c1x-prices';

const dollars = (digits: number) =>
  new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', minimumFractionDigits: digits, maximumFractionDigits: digits });
const exact = dollars(2);
const whole = dollars(0);
/** Cents as "$7.50". */
export const money = (cents: number) => exact.format(cents / 100);
/** Cents as a plain price box value, "7.50". */
export const priceText = (cents: number) => (cents / 100).toFixed(2);

/** What a price box holds as cents ("7.5", "$7.50", "1,200"); null when it isn't dollars and cents. */
export function parseDollars(text: string): number | null {
  const t = text.trim().replace(/^\$/, '').replace(/,/g, '');
  return /^(\d+\.?\d{0,2}|\.\d{1,2})$/.test(t) ? Math.round(parseFloat(t) * 100) : null;
}

/**
 * The visitor's own choices on the shopping list (EP-Plan-Page/CR-12): the store, and any prices they typed, each
 * kept in this browser so every plan page agrees. Prices are cents, by line id.
 */
@Injectable({ providedIn: 'root' })
export class ShoppingState {
  readonly store = signal<StoreId>(read(STORE_KEY) === 'lowes' ? 'lowes' : 'home-depot');
  readonly prices = signal<Record<string, number>>(readPrices());

  setStore(id: StoreId): void {
    this.store.set(id);
    write(STORE_KEY, id);
  }

  /** Keeps the visitor's price for a line; the server's own price is no edit. */
  setPrice(line: ShoppingLine, cents: number): void {
    const next = { ...this.prices() };
    if (cents === line.priceEach) delete next[line.id];
    else next[line.id] = cents;
    this.save(next);
  }

  reset(): void {
    this.save({});
  }

  /** The line's price each: the visitor's, else the server's guess; 0 on a line with no price (CR-37), so it adds nothing. */
  priceOf(line: ShoppingLine): number {
    if (line.priceEach === null) return 0;
    const prices = this.prices();
    return Object.hasOwn(prices, line.id) ? prices[line.id] : line.priceEach;
  }

  /** Any of the visitor's prices is on this list. */
  edited(shopping: Shopping): boolean {
    return shopping.groups.some((g) => g.lines.some((l) => Object.hasOwn(this.prices(), l.id)));
  }

  /**
   * The estimate in cents. Untouched, it is the server's; with the visitor's prices it is the one sum the page makes,
   * quantity × price over the materials lines (CR-12 req 5).
   */
  estimate(shopping: Shopping): number {
    if (!this.edited(shopping)) return shopping.estimate;
    return shopping.groups
      .filter((g) => g.key === 'materials')
      .flatMap((g) => g.lines)
      .reduce((sum, l) => sum + l.quantity * this.priceOf(l), 0);
  }

  /** "About $142": whole dollars. */
  estimateText(shopping: Shopping): string {
    return 'About ' + whole.format(Math.round(this.estimate(shopping) / 100));
  }

  private save(prices: Record<string, number>): void {
    this.prices.set(prices);
    write(PRICES_KEY, JSON.stringify(prices));
  }
}

// Storage can be off (private mode, blocked): the page then keeps the choice for this visit only.
function read(key: string): string | null {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}

function write(key: string, value: string): void {
  try {
    localStorage.setItem(key, value);
  } catch {
    /* kept in memory only */
  }
}

function readPrices(): Record<string, number> {
  try {
    const saved: unknown = JSON.parse(read(PRICES_KEY) ?? '{}');
    if (!saved || typeof saved !== 'object') return {};
    return Object.fromEntries(Object.entries(saved).filter(([, v]) => Number.isInteger(v) && (v as number) >= 0));
  } catch {
    return {};
  }
}
