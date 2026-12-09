import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  effect,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import type { ConfigureResponse, Extent, Part } from '../../api/models';
import { PartsViewer } from '../../viewer/parts-viewer';

/** One entry of the home page's plan switcher (not the API's plan summary). */
interface SwitcherPlan {
  name: string;
  /** The API's plan id. Only live plans have one; the rest are "in the shop". */
  id?: string;
}

// MV-D6: stand-ins from the approved design until the catalog lists its own coming plans.
const COMING: SwitcherPlan[] = [{ name: 'Workbench' }, { name: 'Lumber cart' }];

/** How long each showcase build stays on screen (ST-08). */
const SHOWCASE_MS = 6000;

/**
 * A build as the viewer needs it: the parts and the engine's overall size of them. A showcase build
 * (ST-08) also carries its preset's name and the headline summary values, in the API's own text.
 */
interface Build {
  parts: Part[];
  extent: Extent | null;
  name?: string;
  headline?: string;
}

/** The build a configure answer describes, or null when it has no model to draw. */
function toBuild(result: ConfigureResponse): Build | null {
  if (result.outcome !== 'ok' || !result.parts.length || !result.extent) return null;
  const headline = result.summary
    .flatMap((v) => (v.kind === 'single' && v.isHeadline ? [`${v.text} ${v.label.toLowerCase()}`] : []))
    .join(' · ');
  return { parts: result.parts, extent: result.extent, headline };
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

  /** Each plan's usable showcase builds, the default first (ST-08). Absent until fetched; one entry means no cycling. */
  private readonly cycles = signal<Record<string, Build[]>>({});
  private readonly cycle = computed(() => this.cycles()[this.shown()?.id ?? ''] ?? []);
  private readonly at = signal(0);
  private readonly reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  private readonly tabVisible = signal(!document.hidden);
  private readonly heroInView = signal(true);
  private readonly stage = viewChild.required<ElementRef<HTMLElement>>('stage');

  /** Undefined while loading, so the viewer isn't there to apologise too early. */
  protected readonly build = computed((): Build | undefined => {
    const model = this.model();
    if (this.failed() || model === 'failed') return { parts: [], extent: null };
    return this.cycle()[this.at()] ?? model;
  });
  /** "Five wide · 114 in wide · 25 totes": the build's name, then its headline values. Empty until the plan names it. */
  protected readonly buildCaption = computed(() => {
    const build = this.build();
    return build?.name ? [build.name, build.headline].filter(Boolean).join(' · ') : '';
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
    const destroyRef = inject(DestroyRef);
    destroyRef.onDestroy(() => query.removeEventListener('change', onChange));

    // The showcase only works while someone can see it (requirement 5): a hidden tab or a scrolled-past hero
    // fetches and changes nothing. The viewer itself already stops drawing and spinning in both cases.
    const onVisibility = () => this.tabVisible.set(!document.hidden);
    document.addEventListener('visibilitychange', onVisibility);
    destroyRef.onDestroy(() => document.removeEventListener('visibilitychange', onVisibility));
    afterNextRender(() => {
      const watcher = new IntersectionObserver(([entry]) => this.heroInView.set(entry.isIntersecting));
      watcher.observe(this.stage().nativeElement);
      destroyRef.onDestroy(() => watcher.disconnect());
    });

    const watching = computed(() => this.tabVisible() && this.heroInView());
    // Once the default build is drawn and someone is looking, fetch the plan's other builds, once.
    effect(() => {
      const id = this.shown()?.id;
      const model = this.model();
      if (!id || !model || model === 'failed' || !watching() || this.showcaseAsked.has(id)) return;
      this.showcaseAsked.add(id);
      untracked(() => this.loadShowcase(id, model));
    });
    // Every 6 s hand the viewer the next build. Pausing leaves `at` where it is, so it resumes from there.
    effect((onCleanup) => {
      const count = this.cycle().length;
      if (count < 2 || this.reduced || !watching() || this.comingPicked()) return;
      const timer = setInterval(() => this.at.update((i) => (i + 1) % count), SHOWCASE_MS);
      onCleanup(() => clearInterval(timer));
    });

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
    if (plan.id !== this.shown()?.id) this.at.set(0); // a coming plan in between keeps the live plan's place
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
      next: (result) => keep(toBuild(result) ?? 'failed'),
      error: () => keep('failed'),
    });
  }

  private readonly showcaseAsked = new Set<string>();

  /**
   * The plan's showcase (ST-08): the first preset is the default build already drawn; each other one is
   * configured once and kept. A preset that fails or comes back invalid is skipped, and a plan with fewer
   * than two usable builds simply doesn't cycle. Reduced motion draws only the first, still.
   */
  private loadShowcase(id: string, first: Build): void {
    const keep = (builds: Build[]) => this.cycles.update((c) => ({ ...c, [id]: builds }));
    this.api.get(id).subscribe({
      next: ({ showcase }) => {
        if (!showcase.length) return;
        const firstBuild = { ...first, name: showcase[0].name };
        const others = this.reduced ? [] : showcase.slice(1);
        if (!others.length) return keep([firstBuild]);
        forkJoin(
          others.map((preset) =>
            this.api.configure(id, { inputs: preset.inputs }).pipe(
              map((result) => {
                const build = toBuild(result);
                return build && { ...build, name: preset.name };
              }),
              catchError(() => of(null)),
            ),
          ),
        ).subscribe((builds) => keep([firstBuild, ...builds.filter((b) => b !== null)]));
      },
      // No showcase: the default build just stays, uncaptioned. Asking again waits for the next time the page comes into view.
      error: () => this.showcaseAsked.delete(id),
    });
  }

  protected stars(rating: number): string {
    return '★'.repeat(rating);
  }
}
