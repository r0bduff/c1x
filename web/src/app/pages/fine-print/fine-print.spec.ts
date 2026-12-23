// Privacy is a section of Legal (EP-Paid-Plans/ST-05). Sizes, environments and the 404s are measured in the browser
// (e2e/fine-print.spec.ts).
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { routes } from '../../app.routes';
import { PlansService } from '../../core/plans.service';

describe('fine-print pages', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting(), { provide: PlansService, useValue: { plans$: of([]) } }],
    });
  });

  it('ST05_AC3 /privacy opens the Privacy section of Legal', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/privacy');
    expect(TestBed.inject(Router).url).toBe('/legal#privacy');
    expect(harness.routeNativeElement?.querySelector('#privacy h2')?.textContent).toBe('Privacy');
  });
});
