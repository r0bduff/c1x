import { Component, DestroyRef, computed, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PartsViewer } from '../../viewer/parts-viewer';
import { demoInches, demoToteWall } from '../../viewer/demo-tote-wall';
import { ViewerPreset } from '../../viewer/viewer-box';

// TEMPORARY: limits come from the plan's parameter schema via the API (ADR 2, M2).
const BAYS = { min: 1, max: 8, default: 5 };
const ROWS = { min: 1, max: 6, default: 5 };

function clamp(value: number, limits: { min: number; max: number; default: number }): number {
  if (!Number.isFinite(value)) return limits.default;
  return Math.min(limits.max, Math.max(limits.min, Math.round(value)));
}

/**
 * Tote wall configurator (docs/design/SPEC.md, "Configurator"; mockup: configurator.mockup.html).
 * Settings live in the URL query (ADR 6): /tote-wall?bays=5&rows=5, so the address bar is the share link.
 * PREVIEW: everything numeric comes from demo-tote-wall.ts until the configure endpoint exists.
 */
@Component({
  selector: 'app-tote-wall',
  imports: [RouterLink, PartsViewer],
  templateUrl: './tote-wall.html',
  styleUrl: './tote-wall.css',
})
export class ToteWall {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  /** The URL is the source of truth: read bays/rows from it, clamped to the allowed range. */
  private readonly query = toSignal(this.route.queryParamMap, { requireSync: true });
  protected readonly bays = computed(() => clamp(Number(this.query().get('bays') ?? BAYS.default), BAYS));
  protected readonly rows = computed(() => clamp(Number(this.query().get('rows') ?? ROWS.default), ROWS));
  protected readonly limits = { bays: BAYS, rows: ROWS };

  protected readonly model = computed(() => demoToteWall(this.bays(), this.rows()));
  protected readonly totes = computed(() => this.bays() * this.rows());
  protected readonly width = computed(() => this.model().overallWidth);
  protected readonly widthText = computed(() => demoInches(this.width()));
  protected readonly railRows = computed(() => this.model().railTops.map((top) => demoInches(top)));
  protected readonly topRail = computed(() => this.railRows()[this.railRows().length - 1]);
  // TEMPORARY rule: warnings are validation messages from the API (ADR 7). This stands in for "top row above 6 ft".
  protected readonly highTopRow = computed(() => this.model().railTops[this.rows() - 1] > 72);

  protected readonly shareUrl = computed(
    () => `${location.host}/tote-wall?bays=${this.bays()}&rows=${this.rows()}`,
  );
  /** Copy link feedback. 'failed' = no clipboard access (plain-http hosts, denied permission): the URL gets selected instead. */
  protected readonly copyState = signal<'idle' | 'copied' | 'failed'>('idle');
  protected readonly copyLabel = { idle: 'Copy link', copied: 'Copied', failed: 'Link selected' } as const;
  protected readonly copyAnnouncement = {
    idle: '',
    copied: 'Link copied',
    failed: "Couldn't copy. The link is selected; copy it yourself.",
  } as const;
  private copyTimer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.copyTimer));
  }

  protected readonly view = signal<ViewerPreset>('iso');
  protected readonly views: { id: ViewerPreset; label: string }[] = [
    { id: 'iso', label: '3D' },
    { id: 'front', label: 'Front' },
    { id: 'side', label: 'Side' },
  ];
  private readonly viewer = viewChild.required(PartsViewer);

  /** Stepper buttons: write the new value to the URL; everything else recomputes from it. */
  protected change(key: 'bays' | 'rows', by: number): void {
    const next = clamp((key === 'bays' ? this.bays() : this.rows()) + by, this.limits[key]);
    this.router.navigate([], {
      queryParams: { bays: this.bays(), rows: this.rows(), [key]: next },
      replaceUrl: true, // don't fill the Back button with every click
    });
  }

  protected setView(preset: ViewerPreset): void {
    this.view.set(preset);
    this.viewer().setView(preset);
  }

  protected async copyLink(urlEl: HTMLElement): Promise<void> {
    try {
      // navigator.clipboard only exists on secure origins (https, localhost), and writeText rejects if permission is denied.
      await navigator.clipboard.writeText(`${location.protocol}//${this.shareUrl()}`);
      this.copyState.set('copied');
    } catch {
      getSelection()?.selectAllChildren(urlEl); // fall back: select the text so the person can copy it themselves
      this.copyState.set('failed');
    }
    clearTimeout(this.copyTimer);
    this.copyTimer = setTimeout(() => this.copyState.set('idle'), 2500);
  }
}
