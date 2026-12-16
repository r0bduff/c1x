import { Component } from '@angular/core';
import { DraftSection } from '../../drafts/draft-section';

/**
 * Only for browser tests (EP-Site-Shell/CR-13): one draft section with no live value, one with a live value.
 * A draft page: the route doesn't match in production. Nothing links here. Delete once a real page uses the mechanism.
 */
@Component({
  selector: 'app-draft-test',
  imports: [DraftSection],
  template: `
    <main class="page-narrow">
      <p id="before">Before</p>
      <app-draft-section [sample]="'Sample words'">
        <ng-template let-text><section id="sample-section"><h2>Draft heading</h2><p>{{ text }}</p></section></ng-template>
      </app-draft-section>
      <app-draft-section live="Live words" [sample]="'Sample words'">
        <ng-template let-text><section id="live-section"><h2>Live heading</h2><p>{{ text }}</p></section></ng-template>
      </app-draft-section>
      <p id="after">After</p>
    </main>
  `,
})
export class DraftTest {}
