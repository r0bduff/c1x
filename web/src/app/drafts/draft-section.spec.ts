// EP-Site-Shell/CR-13: what a draft section draws for each environment and live value. The sizes and the tag's
// place are measured in the browser tests (e2e/drafts.spec.ts); jsdom has no layout.
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HealthService } from '../core/health.service';
import { DraftSection } from './draft-section';

@Component({
  imports: [DraftSection],
  template: `<app-draft-section [live]="live" sample="sample words"><ng-template let-v><p>{{ v }}</p></ng-template></app-draft-section>`,
})
class Host {
  live: string | null = null;
}

function render(showDrafts: boolean, live: string | null) {
  TestBed.configureTestingModule({ providers: [{ provide: HealthService, useValue: { showDrafts: () => showDrafts } }] });
  const fixture = TestBed.createComponent(Host);
  fixture.componentInstance.live = live;
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('DraftSection', () => {
  it('CR13_AC3_production_with_no_live_value_draws_nothing', () => {
    expect(render(false, null).querySelector('app-draft-section')!.innerHTML.trim()).not.toContain('<');
  });

  it('CR13_AC4_outside_production_with_no_live_value_draws_the_sample_and_its_tag', () => {
    const el = render(true, null);
    expect(el.querySelector('p')!.textContent).toBe('sample words');
    expect(el.querySelector('[role=note]')!.textContent).toBe('Sample');
    expect(el.querySelector('[role=note]')!.getAttribute('aria-label')).toBe('Sample data');
  });

  it.each([true, false])('CR13_AC5_a_live_value_is_drawn_with_no_tag (drafts shown: %s)', (showDrafts) => {
    const el = render(showDrafts, 'live words');
    expect(el.querySelector('p')!.textContent).toBe('live words');
    expect(el.querySelector('[role=note]')).toBeNull();
  });
});
