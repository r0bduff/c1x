import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PlansApi } from '../../api/plans-api';
import type { Extent, Part } from '../../api/models';
import { PartsViewer } from '../../viewer/parts-viewer';

/** One entry of the home page's plan switcher (not the API's plan summary). */
interface SwitcherPlan {
  name: string;
  /** The API's plan id. Only live plans have one; the rest are "in the shop". */
  id?: string;
}

// MV-D6: stand-ins from the approved design until the catalog lists its own coming plans.
const COMING: SwitcherPlan[] = [{ name: 'Workbench' }, { name: 'Lumber cart' }];

/** A plan's default build as the viewer needs it: the parts and the engine's overall size of them. */
interface Build {
  parts: Part[];
  extent: Extent | null;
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
  private readonly api = inject(PlansApi);

  /** Live plans from the catalog, then the placeholders. Empty until the catalog answers. */
  protected readonly plans = signal<SwitcherPlan[]>([]);
  /** The catalog call failed or has no live plan. */
  private readonly noCatalog = signal(false);
  protected readonly planIndex = signal(0);
  protected readonly current = computed(
    (): SwitcherPlan | undefined => this.plans()[this.planIndex()],
  );
  protected readonly comingPicked = computed(() => !!this.current() && !this.current()!.id);
  protected readonly caption = computed(() => {
    const plan = this.current();
    if (!plan) return '';
    const two = (n: number) => String(n).padStart(2, '0');
    const parts = [`${two(this.planIndex() + 1)} / ${two(this.plans().length)}`, plan.name];
    if (!plan.id) parts.push('in the shop');
    return parts.join(' · ');
  });

  /** The live plan in the viewer. It stays there, scaled away, while a coming plan is picked. */
  protected readonly shown = signal<SwitcherPlan | undefined>(undefined);
  /** Default builds by plan id, kept once fetched. */
  private readonly models = signal<Record<string, Build | 'failed'>>({});
  private readonly asked = new Set<string>();
  private readonly model = computed(() => this.models()[this.shown()?.id ?? '']);
  protected readonly failed = computed(() => this.noCatalog() || this.model() === 'failed');
  /** Undefined while loading, so the viewer isn't there to apologise too early. */
  protected readonly build = computed((): Build | undefined => {
    const model = this.model();
    return this.failed() || model === 'failed' ? { parts: [], extent: null } : model;
  });

  /** Desktop shifts the model right of the title; phones centre it. Tracks the one 900px breakpoint. */
  protected readonly wide = signal(false);

  protected readonly shopItems: ShopItem[] = [
    {
      letter: 'A',
      title: 'Cut list',
      text: 'Every board, every length, to the nearest 1/16 in. Grouped so you make each saw setting once.',
    },
    {
      letter: 'B',
      title: 'Shopping list',
      text: 'How many 2x4s to buy at the lengths your store stocks.',
    },
    {
      letter: 'C',
      title: 'Build steps',
      text: 'Numbered assembly steps that match the model, part for part.',
    },
    {
      letter: 'D',
      title: 'Share link',
      text: 'Your settings live in the URL. Send it and they get your exact build.',
    },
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

    this.api.list().subscribe({
      next: (all) => {
        const live = all.filter((p) => p.status === 'live').map(({ id, name }) => ({ id, name }));
        if (live.length === 0) {
          this.noCatalog.set(true);
          return;
        }
        this.plans.set([...live, ...COMING]);
        this.pick(0);
      },
      error: () => this.noCatalog.set(true),
    });
  }

  protected pick(i: number): void {
    this.planIndex.set(i);
    const plan = this.plans()[i];
    if (!plan.id) return;
    this.shown.set(plan);
    this.load(plan.id);
  }

  /** Arrows wrap around: past the last plan goes back to the first. */
  protected step(by: number): void {
    const n = this.plans().length;
    this.pick((this.planIndex() + by + n) % n);
  }

  /** The plan's default build (MV-D2), asked for once. */
  private load(id: string): void {
    if (this.asked.has(id)) return;
    this.asked.add(id);
    const keep = (model: Build | 'failed') => this.models.update((m) => ({ ...m, [id]: model }));
    this.api.configure(id).subscribe({
      next: (result) =>
        keep(
          result.outcome === 'ok' && result.parts.length && result.extent
            ? { parts: result.parts, extent: result.extent }
            : 'failed',
        ),
      error: () => keep('failed'),
    });
  }

  protected stars(rating: number): string {
    return '★'.repeat(rating);
  }
}
