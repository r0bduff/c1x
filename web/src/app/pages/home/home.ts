import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PartsViewer } from '../../viewer/parts-viewer';
import { demoToteWall } from '../../viewer/demo-tote-wall';

/** One entry of the home page's plan switcher (not the API's plan summary). */
interface SwitcherPlan {
  name: string;
  /** Live plans can be configured; the rest are "in the shop". */
  live: boolean;
  path?: string;
}

interface ShopItem {
  letter: string;
  title: string;
  text: string;
}

/** An approved "Show us your build" submission. None exist yet, so the strip shows a "Be the first" card. */
export interface BuildStory {
  name: string; // "First name L."
  plan: string;
  size: string; // "5 × 5"
  quote: string;
  rating: number;
  photoUrl: string;
}

/** Tip-jar link (Buy Me a Coffee, Ko-fi, Stripe…). Config, not code: empty until Robert has an account. */
const TIP_URL = '';

/** Home page (docs/design/SPEC.md, "Home"; mockup: docs/design/mockups/home.mockup.html). */
@Component({
  selector: 'app-home',
  imports: [RouterLink, PartsViewer],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  // TEMPORARY: these come from the plan catalogue API (M2). Workbench and Lumber cart are placeholder names.
  protected readonly plans: SwitcherPlan[] = [
    { name: 'Tote wall', live: true, path: '/tote-wall' },
    { name: 'Workbench', live: false },
    { name: 'Lumber cart', live: false },
  ];

  protected readonly planIndex = signal(0);
  protected readonly current = computed(() => this.plans[this.planIndex()]);
  protected readonly caption = computed(() => {
    const i = this.planIndex();
    const plan = this.plans[i];
    const count = String(this.plans.length).padStart(2, '0');
    const parts = [`${String(i + 1).padStart(2, '0')} / ${count}`, plan.name];
    if (!plan.live) parts.push('in the shop');
    return parts.join(' · ');
  });

  // TEMPORARY demo geometry until the configure endpoint exists (see demo-tote-wall.ts).
  protected readonly model = demoToteWall();

  /** Desktop shifts the model right of the title; phones centre it. Tracks the one 900px breakpoint. */
  protected readonly wide = signal(false);

  protected readonly shopItems: ShopItem[] = [
    {
      letter: 'A',
      title: 'Cut list',
      text: 'Every board, every length, to the nearest 1/16 in. Grouped so you make each saw setting once.',
    },
    { letter: 'B', title: 'Shopping list', text: 'How many 2x4s to buy at the lengths your store stocks.' },
    { letter: 'C', title: 'Build steps', text: 'Numbered assembly steps that match the model, part for part.' },
    { letter: 'D', title: 'Share link', text: 'Your settings live in the URL. Send it and they get your exact build.' },
  ];

  /** Approved builds only, from moderation (not built yet). Never seed fake reviews. */
  protected readonly builds: BuildStory[] = [];
  /** The strip scrolls once there are enough cards to fill a row; below that it shows "Be the first". */
  protected readonly rolling = this.builds.length >= 3;

  protected readonly tipUrl = TIP_URL;

  constructor() {
    const query = window.matchMedia('(min-width: 900px)');
    this.wide.set(query.matches);
    const onChange = (e: MediaQueryListEvent) => this.wide.set(e.matches);
    query.addEventListener('change', onChange);
    inject(DestroyRef).onDestroy(() => query.removeEventListener('change', onChange));
  }

  protected pick(i: number): void {
    this.planIndex.set(i);
  }

  /** Arrows wrap around: past the last plan goes back to the first. */
  protected step(by: number): void {
    const n = this.plans.length;
    this.planIndex.update((i) => (i + by + n) % n);
  }

  protected stars(rating: number): string {
    return '★'.repeat(rating);
  }
}
