import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Length } from './length';

type Token = { kind: 'text' | 'length' | 'letter'; text: string };

/** A step's sentence in pieces: plain words, lengths to draw with built-up fractions, and part letters ("(A)", "(D, E)"). */
export function tokens(text: string): Token[] {
  return text
    .split(/(\([A-Z]{1,2}(?:, [A-Z]{1,2})*\)|(?:\d+ )?\d+\/\d+"|\d+")/)
    .filter(Boolean)
    .flatMap((t): Token[] =>
      /^\([A-Z,\s]+\)$/.test(t) ? t.slice(1, -1).split(', ').map((text) => ({ kind: 'letter', text }))
      : [{ kind: /^\d.*"$/.test(t) ? 'length' : 'text', text: t }]);
}

/** A plan's sentence with its fractions built up and its part letters in circles that can be pointed at. */
@Component({
  selector: 'app-plan-text',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Length],
  // On one line: spaces between the pieces would show on screen.
  template: `@for (t of parts(); track $index) {@switch (t.kind) {@case ('letter') {<button type="button" class="lt" [attr.data-letter]="t.text" [attr.aria-label]="'Show part ' + t.text">{{ t.text }}</button>}@case ('length') {<app-length [text]="t.text" />}@default {{{ t.text }}}}}`,
})
export class PlanText {
  readonly text = input.required<string>();
  protected readonly parts = computed(() => tokens(this.text()));
}
