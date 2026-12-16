// EP-Site-Shell/CR-14: the parts of the fine-print pages that need no layout. Sizes, environments and the 404s are
// measured in the browser (e2e/fine-print.spec.ts).
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { newestFirst } from '../../drafts/samples/corrections';
import { Resend } from '../resend/resend';

describe('fine-print pages', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
  });

  it.each(['/legal#privacy-h', '/legal#privacy', '/legal#privacy-anything'])('CR14_AC4 %s opens /privacy', async (url) => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Privacy');
  });

  it('CR14_AC4 /legal with another fragment stays on Legal', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/legal#terms');
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe('Legal');
  });

  it('CR14_AC7 corrections are listed newest first and the list given is left as it was', () => {
    const given = [
      { date: '2026-11-02', text: 'older' },
      { date: '2026-12-01', text: 'newest' },
      { date: '2026-11-20', text: 'middle' },
    ];
    expect(newestFirst(given).map((c) => c.text)).toEqual(['newest', 'middle', 'older']);
    expect(given[0].text).toBe('older');
  });

  it('CR14_AC6 pressing Send it again shows the confirmation and makes no request', async () => {
    const fixture = TestBed.createComponent(Resend);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('[role=status]')).toBeNull();
    el.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    fixture.detectChanges();
    expect(el.querySelector('[role=status]')?.textContent).toContain('its unlock link is on the way');
    expect(el.querySelector('form')).toBeNull();
    TestBed.inject(HttpTestingController).verify();
  });
});
