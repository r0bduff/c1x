import { NgTemplateOutlet } from '@angular/common';
import { Component, TemplateRef, contentChild, inject, input } from '@angular/core';
import { HealthService } from '../core/health.service';

/**
 * A draft section (EP-Site-Shell/CR-13, SS-D18). Draws the live value when there is one; otherwise, outside
 * production, draws the sample under a "Sample" tag; otherwise draws nothing and takes no space.
 *
 *     <app-draft-section [live]="build()?.checks" [sample]="checksSample">
 *       <ng-template let-checks> ...draw `checks`... </ng-template>
 *     </app-draft-section>
 */
@Component({
  selector: 'app-draft-section',
  imports: [NgTemplateOutlet],
  template: `
    @if (live() != null) {
      <ng-container [ngTemplateOutlet]="body()" [ngTemplateOutletContext]="{ $implicit: live() }" />
    } @else if (health.showDrafts() && sample() != null) {
      <div class="draft">
        <!-- Its own row above the section, so on a phone it never covers a heading. -->
        <span class="chip chip-shop sample-tag" role="note" aria-label="Sample data">Sample</span>
        <ng-container [ngTemplateOutlet]="body()" [ngTemplateOutletContext]="{ $implicit: sample() }" />
      </div>
    }
  `,
  styles: `
    /* No box of its own, so an empty draft section adds no flex gap to the page around it. */
    :host {
      display: contents;
    }
    .draft {
      display: flex;
      flex-direction: column;
    }
    .sample-tag {
      align-self: flex-end;
      margin-bottom: var(--space-8);
    }
  `,
})
export class DraftSection<T> {
  protected readonly health = inject(HealthService);
  readonly live = input<T | null | undefined>();
  readonly sample = input<T | null | undefined>();
  protected readonly body = contentChild.required(TemplateRef);
}
