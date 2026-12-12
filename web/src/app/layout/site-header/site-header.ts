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
import { NgTemplateOutlet } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import type { PlanSummary } from '../../api/models';
import { PlansService } from '../../core/plans.service';

/** The link bar. The Plans link carries the plans menu (ST-04). */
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
 * Plans menu (ST-04): the plans from the shared list, each with a status chip. Wide: a panel that a
 * separate toggle button opens (a disclosure, never hover). Phone: the same list sits under the "Plans"
 * row inside the open Menu.
 */
@Component({
  selector: 'app-site-header',
  imports: [RouterLink, NgTemplateOutlet],
  templateUrl: './site-header.html',
  styleUrl: './site-header.css',
  host: {
    '(document:keydown.escape)': 'onEscape($event)',
    '(document:click)': 'onDocumentClick($event)',
    // Where the panel hangs was worked out for the old width; reopening works it out again.
    '(window:resize)': 'plansOpen.set(false)',
  },
})
export class SiteHeader {
  private readonly router = inject(Router);
  private readonly plansService = inject(PlansService);

  /** Float over the top of the page: no background and no logo (the page shows its own). */
  readonly floating = input(false);

  protected readonly links = links;
  protected readonly open = signal(false);
  /** The wide plans panel. Never opened by hover or focus; on a phone the toggle is hidden and this stays false. */
  protected readonly plansOpen = signal(false);
  private readonly menuButton = viewChild.required<ElementRef<HTMLButtonElement>>('menuButton');
  /** Hang the panel from the pill's right edge, not its left (set each time it opens). */
  protected readonly alignEnd = signal(false);
  private readonly plansItem = viewChild<ElementRef<HTMLElement>>('plansItem');
  private readonly plansPanel = viewChild<ElementRef<HTMLElement>>('plansPanel');
  private readonly plansToggle = viewChild<ElementRef<HTMLButtonElement>>('plansToggle');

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
    const page = this.pagePath(plan);
    return this.path() === page || this.path().startsWith(`${page}/`);
  }

  protected pagePath(plan: PlanSummary): string {
    return this.plansService.pagePath(plan);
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

    // Crossing the one breakpoint either way puts the plans panel away; widening also puts the Menu away.
    const wide = window.matchMedia('(min-width: 900px)');
    const onChange = (e: MediaQueryListEvent) => {
      this.plansOpen.set(false);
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

  protected togglePlans(): void {
    if (!this.plansOpen()) {
      // The panel hangs from the pill's left edge; if that runs it off the screen (the pill sits near the right
      // when "Plan your build" is hidden), it hangs from the pill's right edge instead. The panel is not drawn
      // yet, but its computed width is its CSS width.
      const pill = this.plansItem()?.nativeElement;
      const panel = this.plansPanel()?.nativeElement;
      const width = panel ? parseFloat(getComputedStyle(panel).width) : 0;
      this.alignEnd.set(!!pill && pill.getBoundingClientRect().left + width > document.documentElement.clientWidth - 16);
    }
    this.plansOpen.update((open) => !open);
  }

  /** A row was chosen: the plans panel and the phone Menu both go away. */
  protected pick(): void {
    this.plansOpen.set(false);
    this.close();
  }

  /** Escape that something else already handled (a pop-up, a field) is left to it. Focus goes back to what opened it. */
  protected onEscape(event: Event): void {
    if (event.defaultPrevented) return;
    if (this.plansOpen()) {
      this.plansOpen.set(false);
      this.plansToggle()?.nativeElement.focus();
    } else if (this.open()) {
      this.open.set(false);
      this.menuButton().nativeElement.focus();
    }
  }

  /** A click anywhere outside the Plans pill and its panel closes the panel. */
  protected onDocumentClick(event: Event): void {
    if (this.plansOpen() && !this.plansItem()?.nativeElement.contains(event.target as Node)) {
      this.plansOpen.set(false);
    }
  }

  /** Focus moving to something outside the Plans pill and its panel closes the panel. */
  protected onPlansFocusOut(event: FocusEvent): void {
    const next = event.relatedTarget as Node | null;
    if (next && !this.plansItem()?.nativeElement.contains(next)) this.plansOpen.set(false);
  }

  private pathOf(): string {
    return this.router.url.split(/[?#]/)[0];
  }
}
