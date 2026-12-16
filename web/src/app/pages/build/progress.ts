import { DestroyRef, effect, inject, signal } from '@angular/core';

/** What a build keeps on this device (ST-04): the buy-list ticks, the finished step numbers and the last step shown. */
export interface Stored {
  have: string[];
  done?: number[];
  last?: number;
  [other: string]: unknown;
}

export function readStored(key: string | null): Stored {
  try {
    const value = key ? JSON.parse(localStorage.getItem(key) ?? 'null') : null;
    return value && typeof value === 'object' && Array.isArray(value.have) ? value : { ...value, have: [] };
  } catch {
    return { have: [] }; // private browsing or damaged text: start with nothing ticked
  }
}

export function writeStored(key: string, value: Stored): void {
  try {
    localStorage.setItem(key, JSON.stringify(value));
  } catch {
    // shortcut: a full or blocked store loses the ticks on reload; the page still works.
  }
}

/** Merge a change into what's kept, so the build page and the player never overwrite each other's fields. */
export function updateStored(key: string, change: Partial<Stored>): void {
  writeStored(key, { ...readStored(key), ...change });
}

export function clearStored(key: string): void {
  try {
    localStorage.removeItem(key);
  } catch {
    // nothing kept to clear
  }
}

const GARAGE = 'c1x-garage';

function readGarage(): boolean {
  try {
    return localStorage.getItem(GARAGE) === '1';
  } catch {
    return false;
  }
}

const garageOn = signal(readGarage());

/**
 * Garage mode (ST-04 req 5): call from a page's constructor. While that page lives and garage mode is on, the document
 * is `data-theme="dark"`; it is taken off for printing and when the page goes.
 */
export function injectGarage() {
  const root = document.documentElement;
  const apply = (on: boolean) => (on ? root.setAttribute('data-theme', 'dark') : root.removeAttribute('data-theme'));
  effect(() => apply(garageOn()));
  const before = () => apply(false);
  const after = () => apply(garageOn());
  window.addEventListener('beforeprint', before);
  window.addEventListener('afterprint', after);
  inject(DestroyRef).onDestroy(() => {
    window.removeEventListener('beforeprint', before);
    window.removeEventListener('afterprint', after);
    apply(false);
  });
  return {
    on: garageOn.asReadonly(),
    toggle: () => {
      const next = !garageOn();
      garageOn.set(next);
      try {
        localStorage.setItem(GARAGE, next ? '1' : '0');
      } catch {
        // private mode: the setting lasts this visit
      }
    },
  };
}
