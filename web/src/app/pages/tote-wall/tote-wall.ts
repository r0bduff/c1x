import { Component, DestroyRef, computed, inject, linkedSignal, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Router, RouterLink, convertToParamMap } from '@angular/router';
import { PartsViewer } from '../../viewer/parts-viewer';
import {
  DEFAULT_PARAMS,
  PartGroup,
  TOTE_RACK_PARAMETERS,
  ToteRackKey,
  ToteRackParameter,
  clampParam,
  demoInches,
  demoToteWall,
} from '../../viewer/demo-tote-wall';
import { ViewerPreset } from '../../viewer/viewer-box';

type Values = Record<ToteRackKey, number>;

/** Bays and rows always show in the URL; everything else only when it differs from the default. */
const ALWAYS_IN_URL: ToteRackKey[] = ['bays', 'rows'];

function readValues(query: ParamMap): Values {
  const values = {} as Values;
  for (const p of TOTE_RACK_PARAMETERS) {
    const raw = query.get(p.key);
    values[p.key] = raw === null ? p.default : clampParam(p, Number(raw));
  }
  return values;
}

function toQuery(values: Values): Record<string, number> {
  const query: Record<string, number> = {};
  for (const p of TOTE_RACK_PARAMETERS) {
    if (ALWAYS_IN_URL.includes(p.key) || values[p.key] !== p.default) query[p.key] = values[p.key];
  }
  return query;
}

/**
 * Tote wall configurator (docs/design/SPEC.md, "Configurator"; mockup: configurator.mockup.html).
 * Settings live in the URL query (ADR 6): /tote-wall?bays=5&rows=5&rackDepth=24, so the address bar is the share link.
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

  /** The URL is the source of truth. `values` follows it, but updates at once on a click, so held steppers don't lag. */
  private readonly query = toSignal(this.route.queryParamMap, { requireSync: true });
  protected readonly values = linkedSignal(() => readValues(this.query()));
  protected readonly parameters = TOTE_RACK_PARAMETERS;
  protected readonly tote = DEFAULT_PARAMS.tote;

  protected readonly model = computed(() => demoToteWall(this.values()));
  protected readonly bays = computed(() => this.values().bays);
  protected readonly rows = computed(() => this.values().rows);
  protected readonly totes = computed(() => this.bays() * this.rows());
  protected readonly width = computed(() => this.model().overallWidth);
  protected readonly widthText = computed(() => demoInches(this.width()));
  protected readonly heightText = computed(() => demoInches(this.model().overallHeight));
  protected readonly railRows = computed(() => this.model().railTops.map((top) => demoInches(top)));
  protected readonly topRail = computed(() => this.railRows()[this.railRows().length - 1]);
  // TEMPORARY rule: warnings are validation messages from the API (ADR 7). This stands in for "top row above 6 ft".
  protected readonly isDefault = computed(() => TOTE_RACK_PARAMETERS.every((p) => this.values()[p.key] === p.default));
  protected readonly highTopRow = computed(() => this.model().railTops[this.rows() - 1] > 72);

  /** The part group spotlighted in the viewer and the parts list (null = none). */
  protected readonly selected = signal<string | null>(null);
  protected readonly selectedPart = computed(() => this.model().parts.find((p) => p.group === this.selected()) ?? null);
  /** Labels of the parameters that resize the selected part; their fields get marked in the settings panel. */
  protected readonly driving = computed(() => new Set(this.selectedPart()?.drivenBy ?? []));

  protected readonly shareUrl = computed(() => {
    const query = new URLSearchParams(Object.entries(toQuery(this.values())).map(([k, v]) => [k, String(v)]));
    return `${location.host}/tote-wall?${query}`;
  });
  /** Copy link feedback. 'failed' = no clipboard access (plain-http hosts, denied permission): the URL gets selected instead. */
  protected readonly copyState = signal<'idle' | 'copied' | 'failed'>('idle');
  protected readonly copyLabel = { idle: 'Copy link', copied: 'Copied', failed: 'Link selected' } as const;
  protected readonly copyAnnouncement = {
    idle: '',
    copied: 'Link copied',
    failed: "Couldn't copy. The link is selected; copy it yourself.",
  } as const;
  private copyTimer: ReturnType<typeof setTimeout> | undefined;

  protected readonly view = signal<ViewerPreset>('iso');
  protected readonly views: { id: ViewerPreset; label: string }[] = [
    { id: 'iso', label: '3D' },
    { id: 'front', label: 'Front' },
    { id: 'side', label: 'Side' },
  ];
  private readonly viewer = viewChild.required(PartsViewer);

  // Press and hold a stepper to keep stepping: one step at once, then repeats after a short pause.
  private holdTimer: ReturnType<typeof setTimeout> | undefined;
  private held = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.stopHold();
      clearTimeout(this.copyTimer);
    });
  }

  protected display(p: ToteRackParameter, value: number): string {
    return p.unit === 'count' ? String(value) : demoInches(value);
  }

  protected atLimit(p: ToteRackParameter, direction: 1 | -1): boolean {
    const value = this.values()[p.key];
    return direction < 0 ? value <= p.min : value >= p.max;
  }

  /** Step a parameter and write every value to the URL; the model recomputes from it. */
  protected step(p: ToteRackParameter, direction: 1 | -1): void {
    const current = this.values();
    const next = clampParam(p, current[p.key] + direction * p.step);
    if (next === current[p.key]) return this.stopHold();
    const values = { ...current, [p.key]: next };
    this.values.set(values);
    this.router.navigate([], { queryParams: toQuery(values), replaceUrl: true }); // don't fill Back with every click
  }

  protected startHold(p: ToteRackParameter, direction: 1 | -1, event: PointerEvent): void {
    if (event.button !== 0) return;
    this.stopHold();
    this.held = false;
    const repeat = (delay: number) => {
      this.holdTimer = setTimeout(() => {
        this.held = true;
        this.step(p, direction);
        repeat(70);
      }, delay);
    };
    repeat(400);
  }

  protected stopHold(): void {
    clearTimeout(this.holdTimer);
    this.holdTimer = undefined;
  }

  /** A click is one step, unless it ends a press-and-hold that already stepped. Keyboard clicks always step. */
  protected click(p: ToteRackParameter, direction: 1 | -1): void {
    this.stopHold();
    if (this.held) {
      this.held = false;
      return;
    }
    this.step(p, direction);
  }

  protected reset(): void {
    const values = readValues(convertToParamMap({}));
    this.values.set(values);
    this.router.navigate([], { queryParams: toQuery(values), replaceUrl: true });
  }

  /** Clicking a part (in 3D or in the list) spotlights its group; clicking it again, or empty space, clears it. */
  protected pick(group: string | null): void {
    this.selected.set(group === this.selected() ? null : group);
  }

  protected size(part: PartGroup): string {
    if (part.context) return `${demoInches(part.width)} × ${demoInches(part.length)} × ${demoInches(part.thickness)} tall`;
    return `${demoInches(part.thickness, false)} × ${demoInches(part.width, false)} × ${demoInches(part.length)}`;
  }

  protected setView(preset: ViewerPreset): void {
    this.view.set(preset);
    this.viewer().setView(preset);
  }

  protected resetCamera(): void {
    this.setView('iso');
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
