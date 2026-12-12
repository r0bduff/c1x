import { DestroyRef, Component, ElementRef, computed, inject, input, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import type { PlanSummary } from '../../api/models';
import { PlansService } from '../../core/plans.service';

/** The link bar. The Plans menu that opens from "Plans" is ST-04. */
const links = [
  { label: 'Home', path: '/' },
  { label: 'Plans', path: '/plans' },
  { label: 'About', path: '/about' },
];

/**
 * Site header (EP-Site-Shell/ST-03). Wide: logo left, a pill bar of links and "Plan your build" on the
 * right. Below 900 px (pure CSS) the links and the button sit behind a Menu pill that opens them under
 * the bar. The header sits in the page and scrolls away; `floating` lays it over the page's top instead.
 */
@Component({
  selector: 'app-site-header',
  imports: [RouterLink],
  templateUrl: './site-header.html',
  styleUrl: './site-header.css',
  host: { '(document:keydown.escape)': 'onEscape()' },
})
export class SiteHeader {
  private readonly router = inject(Router);
  private readonly plansService = inject(PlansService);

  /** Float over the top of the page: no background and no logo (the page shows its own). */
  readonly floating = input(false);

  protected readonly links = links;
  protected readonly open = signal(false);
  private readonly menuButton = viewChild.required<ElementRef<HTMLButtonElement>>('menuButton');

  /** The address without its query string or fragment, which never change what is current. */
  private readonly path = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map(() => this.pathOf()),
    ),
    { initialValue: this.pathOf() },
  );

  /** Empty until the list answers, and if it fails. */
  private readonly plans = toSignal(this.plansService.plans$, { initialValue: [] as PlanSummary[] });

  /** On a plan's page or any page under it (its build page). */
  protected readonly onPlanPage = computed(() => {
    const path = this.path();
    return this.plans()
      .map((plan) => this.plansService.pagePath(plan))
      .some((page) => path === page || path.startsWith(`${page}/`));
  });

  /** The link marked current; none on Legal, Support or an unknown address. */
  protected readonly currentPath = computed(() => {
    const path = this.path();
    if (path === '/' || path === '/about') return path;
    return path === '/plans' || this.onPlanPage() ? '/plans' : null;
  });

  /** The live plan's page when exactly one plan is live, otherwise the plans page (also while loading). */
  protected readonly planYourBuild = computed(() => {
    const live = this.plans().filter((plan) => plan.status === 'live');
    return live.length === 1 ? this.plansService.pagePath(live[0]) : '/plans';
  });

  constructor() {
    // Widening past the one breakpoint puts the Menu away.
    const wide = window.matchMedia('(min-width: 900px)');
    const onChange = (e: MediaQueryListEvent) => e.matches && this.open.set(false);
    wide.addEventListener('change', onChange);
    inject(DestroyRef).onDestroy(() => wide.removeEventListener('change', onChange));
  }

  protected toggle(): void {
    this.open.update((open) => !open);
  }

  protected close(): void {
    this.open.set(false);
  }

  protected onEscape(): void {
    if (!this.open()) return;
    this.open.set(false);
    this.menuButton().nativeElement.focus();
  }

  private pathOf(): string {
    return this.router.url.split(/[?#]/)[0];
  }
}
