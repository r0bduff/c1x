import { Component, input } from '@angular/core';

/** The 50% off code ticket (EP-Site-Shell/ST-17 Req 1, SS-D25): the offer card on Home and the finish line uses it too. */
@Component({
  selector: 'app-code-ticket',
  template: `
    <div class="top">
      <span class="type-label eyebrow">{{ top() }}</span>
      <span class="big">50% off</span>
      <span class="type-label under">your next purchase</span>
    </div>
    <div class="stub"><span>Works once</span><span>Any plan</span></div>
  `,
  styles: `
    :host {
      display: block;
      overflow: hidden;
      background: var(--surface-raised);
      border: 1px solid var(--blade);
      border-radius: var(--radius-md);
    }
    .top { display: flex; flex-direction: column; gap: var(--space-4); padding: 20px 24px; }
    .eyebrow { color: var(--orange-ink); }
    .big { font-family: var(--font-display); font-weight: 800; font-size: 72px; line-height: 0.9; text-transform: uppercase; }
    .under { color: var(--graphite); }
    .stub {
      display: flex;
      justify-content: space-between;
      gap: var(--space-12);
      padding: 20px 24px;
      border-top: 2px dashed var(--border-strong);
      font-family: var(--font-mono);
      font-weight: 500;
      font-size: 14px;
      line-height: 20px;
    }
    @media (min-width: 900px) {
      :host { transform: rotate(2deg); }
      .big { font-size: 96px; }
    }
  `,
})
export class CodeTicket {
  readonly top = input.required<string>();
}
