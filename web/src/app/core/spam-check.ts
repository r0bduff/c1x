import { DestroyRef, ElementRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, from, map, switchMap } from 'rxjs';
import { PlansApi } from '../api/plans-api';

/** The part of Cloudflare Turnstile's browser API the forms use. */
interface Turnstile {
  render(el: HTMLElement, options: Record<string, unknown>): string;
  reset(id: string): void;
  remove(id: string): void;
}
declare global {
  interface Window {
    turnstile?: Turnstile;
  }
}

/** Adds Turnstile's script the first time a form with the check is opened, so no other page loads it. */
function loadTurnstile(): Promise<Turnstile> {
  return new Promise((resolve, reject) => {
    if (window.turnstile) return resolve(window.turnstile);
    const script = document.createElement('script');
    script.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
    script.onload = () => (window.turnstile ? resolve(window.turnstile) : reject(new Error('Turnstile missing')));
    script.onerror = () => {
      script.remove();
      reject(new Error('Turnstile blocked'));
    };
    document.head.append(script);
  });
}

/**
 * The spam check on the support and Show us your build forms (EP-Paid-Plans/ST-11 req 2). Call it in a component's field
 * initialiser with the element the check is drawn in, then `load` once that element is on the page.
 */
export function injectSpamCheck(slot: () => ElementRef<HTMLElement> | undefined) {
  const api = inject(PlansApi);
  const destroyRef = inject(DestroyRef);
  let token: string | null = null;
  let widget: { turnstile: Turnstile; id: string } | undefined;

  /** An empty site key means no check (local runs). A failure leaves the slot empty; the next Send tries again. */
  const load = (): void => {
    api.supportConfig().pipe(
      switchMap(({ turnstileSiteKey: sitekey }) =>
        sitekey ? from(loadTurnstile()).pipe(map((turnstile) => ({ turnstile, sitekey }))) : EMPTY),
      takeUntilDestroyed(destroyRef),
    ).subscribe({
      next: ({ turnstile, sitekey }) => {
        const el = slot()?.nativeElement;
        if (!el || widget) return;
        const forget = () => {
          token = null;
        };
        const id = turnstile.render(el, {
          sitekey,
          // The flexible widget needs 300 px, which a 360 px phone's card doesn't have. The form is measured: the empty slot is hidden.
          size: el.parentElement!.clientWidth < 300 ? 'compact' : 'flexible',
          callback: (passed: string) => (token = passed),
          'expired-callback': forget,
          'error-callback': forget,
        });
        widget = { turnstile, id };
      },
      error: () => {},
    });
  };

  const remove = (): void => {
    widget?.turnstile.remove(widget.id);
    widget = undefined;
  };
  destroyRef.onDestroy(remove);

  return {
    load,
    remove,
    /** The token to send, forgotten at once: it works only once. */
    take(): string | null {
      const passed = token;
      token = null;
      return passed;
    },
    /** A fresh check after a failed send. With no token sent the check is still running, and a reset would start it over. */
    again(sent: string | null): void {
      if (!widget) load();
      else if (sent) widget.turnstile.reset(widget.id);
    },
  };
}
