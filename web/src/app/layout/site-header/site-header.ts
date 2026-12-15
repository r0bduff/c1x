import {
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import type { PlanSummary } from '../../api/models';
import { PlansService } from '../../core/plans.service';

/** The link bar. */
const links = [
  { label: 'Home', path: '/' },
  { label: 'Plans', path: '/plans' },
  { label: 'About', path: '/about' },
];

/**
 * Site header (EP-Site-Shell/ST-03). Wide: logo left, a pill bar of links and "Plan your build" on the
 * right. Below 900 px (pure CSS) the links and the button sit behind a Menu pill that opens them under
 * the bar. The header sits in the page and scrolls away; `floating` lays it over the page's top instead.
 *
 * "Plans" is a plain link to /plans (CR-11); the plans list only points "Plan your build" and tells when a
 * plan's page is showing.
 */
@Component({
  selector: 'app-site-header',
  imports: [RouterLink],
  templateUrl: './site-header.html',
  styleUrl: './site-header.css',
  host: {
    '(document:keydown.escape)': 'onEscape($event)',
  },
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
  protected readonly plans = toSignal(this.plansService.plans$, { initialValue: [] as PlanSummary[] });

  /** On this plan's page or any page under it (its build page). */
  protected isHere(plan: PlanSummary): boolean {
    const page = this.plansService.pagePath(plan);
    return this.path() === page || this.path().startsWith(`${page}/`);
  }

  /** On any plan's page. */
  protected readonly onPlanPage = computed(() => this.plans().some((plan) => this.isHere(plan)));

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
    // Any move to another address (the Back button too) puts the Menu away.
    effect(() => {
      this.path();
      untracked(() => this.open.set(false));
    });

    // Widening past the one breakpoint puts the Menu away.
    const wide = window.matchMedia('(min-width: 900px)');
    const onChange = (e: MediaQueryListEvent) => {
      if (e.matches) this.open.set(false);
    };
    wide.addEventListener('change', onChange);
    inject(DestroyRef).onDestroy(() => wide.removeEventListener('change', onChange));
  }

  protected toggle(): void {
    this.open.update((open) => !open);
  }

  protected close(): void {
    this.open.set(false);
  }

  /** Escape that something else already handled (a pop-up, a field) is left to it. Focus goes back to the Menu button. */
  protected onEscape(event: Event): void {
    if (event.defaultPrevented || !this.open()) return;
    this.open.set(false);
    this.menuButton().nativeElement.focus();
  }

  private pathOf(): string {
    return this.router.url.split(/[?#]/)[0];
  }
}
