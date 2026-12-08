import { Component, DestroyRef, ElementRef, afterNextRender, inject, input } from '@angular/core';

/**
 * The full-width build banner shown above the site header outside production
 * (EP-Release-Pipeline/ST-04 Req 2), e.g. "UAT · 0.3.0-rc.2 · a1b2c3d", built-at as its tooltip.
 * Plain text, no links.
 *
 * It takes its own space at the top of the page (sticky, so it stays in view) and pushes the header
 * down rather than covering it. The home page's header is positioned over the grid opener, and
 * its link bar is fixed to the viewport, so the banner publishes its measured height as
 * `--env-banner-height` on <html> for the header to offset itself by. Until it is measured,
 * styles.css supplies the one-line height, so the first frame doesn't overlap either.
 */
@Component({
  selector: 'app-env-banner',
  template: `<div
    class="env-banner type-dimension"
    [attr.title]="builtAt() ? 'Built ' + builtAt() : null"
  >
    {{ text() }}
  </div>`,
  styleUrl: './env-banner.css',
})
export class EnvBanner {
  readonly text = input.required<string>();
  readonly builtAt = input('');

  constructor() {
    const host = inject(ElementRef<HTMLElement>).nativeElement as HTMLElement;
    const destroyRef = inject(DestroyRef);
    const root = host.ownerDocument.documentElement;
    const publish = () =>
      root.style.setProperty('--env-banner-height', `${host.getBoundingClientRect().height}px`);
    let observer: ResizeObserver | undefined;

    afterNextRender(() => {
      publish();
      if (typeof ResizeObserver === 'undefined') return;
      observer = new ResizeObserver(publish); // it wraps on narrow screens
      observer.observe(host);
    });

    destroyRef.onDestroy(() => {
      observer?.disconnect();
      root.style.removeProperty('--env-banner-height');
    });
  }
}
