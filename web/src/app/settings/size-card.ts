import { NgTemplateOutlet } from '@angular/common';
import { Component, computed } from '@angular/core';
import type { PlanInput } from '../api/models';
import { PlanText } from '../length/plan-text';
import { PlanSettings } from './plan-settings';

/**
 * The settings as the card beside the model in the ink look. What the build holds, how many, and a choice between a few
 * ways are on the card; the rest, and the common sizes, are under More options. It names no plan or input.
 */
@Component({
  selector: 'app-size-card',
  imports: [NgTemplateOutlet, PlanText],
  templateUrl: './size-card.html',
  styleUrl: './size-card.css',
})
export class SizeCard extends PlanSettings {
  private readonly shownInputs = computed(() => this.groups().flatMap((g) => g.inputs));
  protected readonly main = computed(() => {
    const front = this.shownInputs().filter((i) => this.isMain(i));
    return [...front.filter((i) => this.picks(i)), ...front.filter((i) => !this.picks(i))];
  });
  protected readonly more = computed(() => this.shownInputs().filter((i) => !this.isMain(i)));
  /** Open while something under it isn't the plan's own value, or needs a look. */
  protected readonly moreOpen = computed(() => {
    const flagged = new Set([...this.notices(), ...this.errors()].map((n) => n.inputKey));
    return this.more().some((i) => flagged.has(i.key));
  });

  /** A list to pick from, and the sizes that show when "Custom size" is picked in it. */
  private picks(i: PlanInput): boolean {
    const when = this.plan().inputs.find((o) => o.key === i.visibleWhen?.key);
    return i.type === 'catalog-ref' || when?.type === 'catalog-ref';
  }
  private isMain(i: PlanInput): boolean {
    return this.picks(i) || (i.type === 'choice' && this.segmented(i)) || this.counts(i);
  }
  protected counts(i: PlanInput): boolean {
    return i.type === 'number' && i.unit === 'count';
  }
  /** An option's name up to its first comma: the card is narrow and the drawing shows the rest. */
  protected short(label: string): string {
    return label.split(',')[0];
  }
  protected ended(text: string): string {
    return /[.!?]$/.test(text) ? text : text + '.';
  }
  /** A box left empty clears an optional value. */
  protected typed(i: PlanInput, text: string): void {
    if (i.type === 'number' && i.optional && !text.trim()) this.set(i.key, undefined);
    else this.commit(i, text);
  }
}
