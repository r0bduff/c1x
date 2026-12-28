import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import type { PlanSummary } from '../../api/models';
import { Cart } from '../../core/cart';
import { PlansService } from '../../core/plans.service';
import { CartPanel } from '../cart/cart-panel';

/** The link bar. */
const links = [
  { label: 'Home', path: '/' },
  { label: 'Plans', path: '/plans' },
  { label: 'About', path: '/about' },
];

/**
 * Site header (EP-Site-Shell/ST-03, ink look 2026-12-26): logo left, a pill bar of links right, and "Plan your build" on
 * Home and Plans. A phone has room for one of the two: Home shows the button, every other page the links. The cart button
 * is last, once something is in the cart. The header sits
 * in the page and scrolls away; on an ink page it floats over the page's own paper (styles/ink.css).
 */
@Component({
  selector: 'app-site-header',
  imports: [CartPanel, RouterLink],
  templateUrl: './site-header.html',
  styleUrl: './site-header.css',
})
export class SiteHeader {
  private readonly router = inject(Router);
  private readonly plansService = inject(PlansService);

  protected readonly cart = inject(Cart);
  protected readonly links = links;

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

  /** The one live plan's page, otherwise the plans page (also while loading). Null where the button isn't shown. */
  protected readonly planYourBuild = computed(() => {
    const live = this.plans().filter((plan) => plan.status === 'live');
    const to = live.length === 1 ? this.plansService.pagePath(live[0]) : '/plans';
    return ['/', '/plans'].includes(this.path()) && to !== this.path() ? to : null;
  });

  private pathOf(): string {
    return this.router.url.split(/[?#]/)[0];
  }
}
