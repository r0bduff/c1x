import { Component, computed, input } from '@angular/core';
import type { ReferenceSnapshot } from '../api/models';

/**
 * The chosen catalogue row's facts under its select (EP-Plan-Page/ST-02 req 5), from the answer's reference data.
 * The one settings piece that knows a catalogue's fields, so the panel itself stays plan-free (ST-02.AC2).
 * Sizes show as the API's numbers until the fractions display step exists (EP-Configurator/ST-07).
 */
@Component({
  selector: 'app-catalog-facts',
  template: `
    @if (tote(); as t) {
      <p class="facts type-dimension">
        Rim width {{ t.rimWidth }} in · Depth {{ t.depth }} in · Height with lid {{ t.heightWithLid }} in
      </p>
      @if (t.verified) {
        <p class="hint">Measured from a real tote</p>
      }
    }
  `,
  styles: `
    :host {
      display: contents;
    }
    p {
      margin: 0;
    }
    .facts {
      color: var(--graphite);
    }
  `,
})
export class CatalogFacts {
  readonly catalog = input.required<string>();
  /** The catalogue input's key: the answer lists the rows it used by input key. */
  readonly inputKey = input.required<string>();
  /** The chosen row's id. A custom size, or a choice the answer hasn't caught up with, shows nothing. */
  readonly id = input.required<string>();
  readonly reference = input<ReferenceSnapshot | null>(null);

  protected readonly tote = computed(() => {
    const row = this.catalog() === 'totes' ? this.reference()?.totes[this.inputKey()] : undefined;
    return row?.id === this.id() ? row : null;
  });
}
