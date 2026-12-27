import { Component, computed } from '@angular/core';
import { ShoppingList } from './shopping-list';

/** The shopping list as a receipt in the ink look (Robert, 2026-12-26: lumber first, then hardware). */
@Component({
  selector: 'app-receipt',
  templateUrl: './receipt.html',
  styleUrl: './receipt.css',
})
export class Receipt extends ShoppingList {
  /** The materials in two parts: the server's id for a board or a sheet is its stock at a length. */
  protected readonly lists = computed(() => {
    const lines = this.shopping().groups.filter((g) => g.key === 'materials').flatMap((g) => g.lines);
    return [
      { title: 'Lumber', lines: lines.filter((l) => l.id.includes('@')) },
      { title: 'Hardware', lines: lines.filter((l) => !l.id.includes('@')) },
    ].filter((list) => list.lines.length);
  });
  /** What the build holds: priced, but not in the estimate. */
  protected readonly held = computed(() => this.shopping().groups.filter((g) => g.key !== 'materials'));
}
