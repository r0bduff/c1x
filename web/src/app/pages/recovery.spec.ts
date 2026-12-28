import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../app.routes';

describe('ST-08 recovery failures', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  function submit(harness: RouterTestingHarness): void {
    const form = harness.routeNativeElement!.querySelector('form')!;
    form.querySelector('input')!.value = 'builder@example.com';
    form.dispatchEvent(new Event('submit', { cancelable: true }));
  }

  it('ST08_AC5 a network error lets the visitor retry and an HTTP reply shows the generic confirmation', async () => {
    const harness = await RouterTestingHarness.create('/resend');
    http.expectOne('/api/v1/plans').flush([]);
    submit(harness);
    http.expectOne('/api/v1/plans-back').error(new ProgressEvent('error'));
    harness.detectChanges();
    expect(harness.routeNativeElement!.querySelector('[role=status]')!.textContent).toContain("That didn't send. Try again.");

    submit(harness);
    http.expectOne('/api/v1/plans-back').flush('rate limited', { status: 429, statusText: 'Too Many Requests' });
    harness.detectChanges();
    expect(harness.routeNativeElement!.querySelector('[role=status]')!.textContent).toContain('If that address has plans or a saved build here');
  });
});
