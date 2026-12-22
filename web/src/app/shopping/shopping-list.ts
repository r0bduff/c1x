import { Component, inject, input } from '@angular/core';
import type { Shopping, ShoppingLine } from '../api/models';
import { formatMoney } from '../core/format-money';
import { STORES, ShoppingState, parseDollars, priceText, storeName } from './shopping-state';

/**
 * The shopping list (EP-Plan-Page/CR-12): one table per group of the response's `shopping`, a store switch, prices the
 * visitor can change and the estimate that follows them. It adds nothing of its own to the list: every line, price and
 * link is the server's until the visitor types over a price.
 */
@Component({
  selector: 'app-shopping-list',
  templateUrl: './shopping-list.html',
  styleUrl: './shopping-list.css',
})
export class ShoppingList {
  protected readonly state = inject(ShoppingState);
  protected readonly stores = STORES;
  protected readonly formatMoney = formatMoney;
  protected readonly priceText = priceText;
  readonly shopping = input.required<Shopping>();
  /** The build fails: the tables give way to a line pointing at the size panel. */
  readonly failed = input(false);
  /** The size panel's heading, for that line. */
  readonly heading = input.required<string>();

  /** The line's link for the chosen store, else its first link; none when it has none. */
  protected link(line: ShoppingLine): { url: string; name: string } | null {
    const found = line.links.find((l) => l.store === this.state.store()) ?? line.links[0];
    return found ? { url: found.url, name: storeName(found.store) } : null;
  }

  /** What was typed in a price box: kept when it is dollars and cents, otherwise the box goes back to the price. */
  protected setPrice(line: ShoppingLine, event: Event): void {
    const box = event.target as HTMLInputElement;
    const cents = parseDollars(box.value);
    if (cents !== null) this.state.setPrice(line, cents);
    box.value = priceText(this.state.priceOf(line));
  }
}
