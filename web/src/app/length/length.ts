import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

// The forms the engine writes a length in (PE-D5, PE-D24): `91 1/2"`, `7' 7 1/2"`, `7' 1/2"`, `3/4"`, `8'`, `114"`, `-1/2"`.
const LENGTH = /^-?(?:\d+'(?: (?:\d+(?: \d+\/\d+)?|\d+\/\d+)")?|(?:\d+(?: \d+\/\d+)?|\d+\/\d+)")$/;
// Splits the fraction off the end. The space after a digit is kept apart (it is hidden on screen, not removed);
// the space after the feet mark stays in `before`.
const FRACTION = /^(.*?)(?:(?<=\d)( ))?(\d+)\/(\d+)"$/;

export interface BuiltUp {
  before: string;
  gap: string;
  numerator: string;
  denominator: string;
}

/** The pieces of a length text that has a fraction in it; null for anything else (not a length, or no fraction). */
export function builtUp(text: string): BuiltUp | null {
  if (!LENGTH.test(text)) return null;
  const m = FRACTION.exec(text);
  return m ? { before: m[1], gap: m[2] ?? '', numerator: m[3], denominator: m[4] } : null;
}

/** A number of inches as a tape measure reads it, to the nearest 1/16": the engine's InchFormatter, for the lengths it sends as numbers only. */
export function inchText(inches: number): string {
  let top = Math.round(inches * 16);
  const whole = Math.floor(top / 16);
  top %= 16;
  let bottom = 16;
  while (top && top % 2 === 0) {
    top /= 2;
    bottom /= 2;
  }
  const fraction = top ? `${top}/${bottom}` : '';
  return `${[whole || '', fraction].filter(Boolean).join(' ') || '0'}"`;
}

/**
 * ST-07's one display step: draws an API length text with its fraction built up (`91½"`, `2⁵⁄₁₆"`), the same for every
 * denominator, in the text around it. Anything that isn't a length is shown as received.
 * The plain text stays in the page (the slash and the digits are real characters), so copying gives the API text,
 * and the accessible name is the API text unchanged. No ready-made fraction characters (PE-D26).
 *
 * Usage: <app-length [text]="summary.text" />
 */
@Component({
  selector: 'app-length',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // On one line: spaces between the pieces would show on screen and be copied.
  template: `@if (parts(); as p) {<span class="len" role="img" [attr.aria-label]="text()">{{ p.before }}<span class="gap">{{ p.gap }}</span><span class="frac"><span class="num">{{ p.numerator }}</span><span class="slash">/</span><span class="den">{{ p.denominator }}</span></span>"</span>} @else {<span>{{ text() }}</span>}`,
  styles: `
    .gap {
      font-size: 0; /* the space before the fraction is dropped from the drawing, kept for copying */
    }
    .len {
      white-space: nowrap; /* a length never breaks across lines, whole number and fraction together */
    }
    .num,
    .den,
    .slash {
      display: inline-block;
      line-height: 1;
    }
    .num,
    .den {
      font-size: 0.7em; /* 9.8 px at the 14 px dimension style: above the 9 px floor on phones */
      position: relative;
    }
    .num {
      top: -0.5em;
    }
    .den {
      top: 0.3em;
    }
    .slash {
      font-size: 0.8em;
    }
  `,
})
export class Length {
  readonly text = input.required<string>();
  protected readonly parts = computed(() => builtUp(this.text()));
}
