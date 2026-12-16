import { Component } from '@angular/core';

/** The one place the "Last updated" date lives, for Legal and Privacy. Set it to the day the page goes live (CR-14 req 2). */
export const LAST_UPDATED = 'December 15, 2026';

/** The three addresses and what each is for (SS-D7, SS-D15). Legal, Privacy and Support all list these. */
export const CONTACTS = [
  { address: 'support@cutonce.build', purpose: 'Questions, something wrong in a plan, or a bug' },
  { address: 'robert@cutonce.build', purpose: 'Feedback, ideas for plans, or anything personal' },
  { address: 'info@cutonce.build', purpose: 'General and business questions' },
];

/** The Contact section both fine-print pages end with (CR-14): each address its own 44 px row, its purpose beside it. */
@Component({
  selector: 'app-contact-section',
  template: `
    <section class="text-page-section" id="contact" aria-labelledby="contact-h">
      <h2 id="contact-h">Contact</h2>
      <dl>
        @for (c of contacts; track c.address) {
          <div>
            <dt><a class="address" href="mailto:{{ c.address }}">{{ c.address }}</a></dt>
            <dd>{{ c.purpose }}</dd>
          </div>
        }
      </dl>
    </section>
  `,
  styles: `
    :host { display: block; }
    dl { margin: 0; border-top: 1px solid var(--hairline); }
    div { display: flex; flex-wrap: wrap; gap: 4px 24px; padding: 12px 0; border-bottom: 1px solid var(--hairline); }
    dt { flex: 0 0 220px; margin: 0; }
    dd { flex: 1 1 240px; margin: 0; display: flex; align-items: center; font-size: 17px; line-height: 27px; color: var(--graphite); }
    .address { display: inline-flex; align-items: center; min-height: 44px; font-family: var(--font-mono); font-weight: 500; font-size: 15px; color: var(--orange-ink); }
    .text-page-section { scroll-margin-top: var(--env-banner-height, 0px); }
  `,
})
export class ContactSection {
  protected readonly contacts = CONTACTS;
}
