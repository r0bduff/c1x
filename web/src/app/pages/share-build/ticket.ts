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
    /* The ink look's ticket (SS-D27); the older one above is for the build page's finish line. */
    :host-context(.ink) { justify-self: center; width: min(100%, 430px); border-width: 2px; border-radius: 12px; transform: rotate(3deg); }
    :host-context(.ink) .top { display: block; padding: 24px 28px; }
    :host-context(.ink) :is(.eyebrow, .under) { color: inherit; font: inherit; letter-spacing: 0; text-transform: none; }
    :host-context(.ink) .big { display: block; font: 700 clamp(56px, 7.4vw, 112px) / 0.95 var(--big); letter-spacing: -0.045em; text-transform: none; }
    :host-context(.ink) .stub { padding: 24px 28px; border-top-color: var(--ink); font: 400 15px/1.45 var(--text); }
    @media (min-width: 900px) {
      :host-context(app-share-offer) { transform: rotate(2deg); }
      :host-context(app-share-offer) .big { font-size: 96px; }
    }
  `,
})
export class CodeTicket {
  readonly top = input.required<string>();
}
