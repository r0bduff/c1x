// EP-Configurator/ST-07: lengths drawn as built-up fractions, from the story's Examples table.
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Length, builtUp, inchText } from './length';

describe('inchText', () => {
  it('ST11_AC1 writes a number of inches as the engine does', () => {
    expect([81.5, 30, 1.6875, 0.5, 0, 1.96875, 2.25].map(inchText)).toEqual(['81 1/2"', '30"', '1 11/16"', '1/2"', '0"', '2"', '2 1/4"']);
  });
});

@Component({ imports: [Length], template: `<app-length [text]="text" />` })
class Host {
  text = '';
}

// API text → what shows: the visible text before the fraction, the numerator and the denominator (null: no fraction, shown as sent).
const examples: [string, { before: string; num: string; den: string } | null][] = [
  ['91 1/2"', { before: '91', num: '1', den: '2' }],
  ['7\' 7 1/2"', { before: "7' 7", num: '1', den: '2' }],
  ['7\' 1/2"', { before: "7' ", num: '1', den: '2' }], // the space after the feet mark stays
  ['13 3/8"', { before: '13', num: '3', den: '8' }],
  ['2 5/16"', { before: '2', num: '5', den: '16' }],
  ['3/4"', { before: '', num: '3', den: '4' }],
  ["8'", null],
  ['114"', null],
  ['-1/2"', { before: '-', num: '1', den: '2' }],
  ['20 totes', null],
  ['15.8 sq ft', null],
];

function draw(text: string): HTMLElement {
  const fixture = TestBed.createComponent(Host);
  fixture.componentInstance.text = text;
  fixture.detectChanges();
  return fixture.nativeElement.querySelector('app-length');
}

describe('ST-07 fractions on screen', () => {
  it.each(examples)('ST07_AC1 %s is drawn as the table says', (api, shows) => {
    const el = draw(api);
    if (!shows) {
      expect(el.textContent).toBe(api);
      expect(el.querySelector('.frac')).toBeNull();
      return;
    }
    expect(el.querySelector('.num')!.textContent).toBe(shows.num);
    expect(el.querySelector('.den')!.textContent).toBe(shows.den);
    const drawn = el.querySelector('[role="img"]')!;
    const visible = [...drawn.childNodes]
      .filter((n) => !(n instanceof HTMLElement && (n.matches('.gap') || n.matches('.frac'))))
      .map((n) => n.textContent)
      .join('');
    expect(visible).toBe(shows.before + '"');
    expect(el.textContent).not.toMatch(/[½¼¾⅛⅜⅝⅞]/); // never the ready-made characters
  });

  it('ST07_AC1 text that is not exactly a length is never taken apart', () => {
    for (const text of ['1/2', '91 1/2', '91 1/2" wide', '1 1/2 in', '', '7\'  1/2"', '1/2/3"', '0.5"']) {
      expect(builtUp(text), text).toBeNull();
    }
  });

  it.each(examples.map(([api]) => api))('ST07_AC4 %s keeps the API text as its name and as its copied text', (api) => {
    const el = draw(api);
    expect(el.textContent).toBe(api); // what selecting and copying gives
    const named = el.querySelector('[role="img"]');
    if (named) expect(named.getAttribute('aria-label')).toBe(api);
  });
});
