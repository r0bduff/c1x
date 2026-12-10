import { Component, DestroyRef, computed, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { PartsViewer } from '../../viewer/parts-viewer';
import { ViewerPreset } from '../../viewer/viewer-types';

/**
 * Tote wall page (docs/design/SPEC.md, "Configurator"; mockup: configurator.mockup.html).
 * Shows the plan's default build: every number and message comes from the configure endpoint, and the
 * summary is drawn from whatever it returns. Adjusting (form, URL state) comes with EP-Configurator.
 */
@Component({
  selector: 'app-tote-wall',
  imports: [RouterLink, PartsViewer],
  templateUrl: './tote-wall.html',
  styleUrl: './tote-wall.css',
})
export class ToteWall {
  /** Undefined while loading, null when there is no model to show (MV-D5). */
  protected readonly result = toSignal(
    inject(PlansApi)
      .configure('tote-wall')
      .pipe(
        map((r) => (r.outcome === 'ok' && r.parts.length ? r : null)),
        catchError(() => of(null)),
      ),
  );
  protected readonly singles = computed(
    () => this.result()?.summary.filter((v) => v.kind === 'single') ?? [],
  );
  protected readonly tables = computed(
    () => this.result()?.summary.filter((v) => v.kind === 'table') ?? [],
  );
  protected readonly warnings = computed(
    () => this.result()?.validation.filter((m) => m.severity === 'warning') ?? [],
  );

  // shortcut: the default build is the only build, so the link has no settings; EP-Configurator adds them.
  protected readonly shareUrl = `${location.host}/tote-wall`;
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
  /** Not there while loading. */
  private readonly viewer = viewChild(PartsViewer);

  protected setView(preset: ViewerPreset): void {
    this.view.set(preset);
    this.viewer()?.setView(preset);
  }

  protected async copyLink(urlEl: HTMLElement): Promise<void> {
    try {
      // navigator.clipboard only exists on secure origins (https, localhost), and writeText rejects if permission is denied.
      await navigator.clipboard.writeText(`${location.protocol}//${this.shareUrl}`);
      this.copyState.set('copied');
    } catch {
      getSelection()?.selectAllChildren(urlEl); // fall back: select the text so the person can copy it themselves
      this.copyState.set('failed');
    }
    clearTimeout(this.copyTimer);
    this.copyTimer = setTimeout(() => this.copyState.set('idle'), 2500);
  }
}
