// EP-Site-Shell/CR-13: the one "is production" signal draft sections and draft routes read.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HealthService } from './health.service';

describe('HealthService environment', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const service = TestBed.inject(HealthService);
    service.load();
    return { service, call: TestBed.inject(HttpTestingController).expectOne('/api/v1/health') };
  }

  it('CR13_AC6_is_production_until_health_answers', () => {
    const { service } = setup();
    expect(service.isProduction()).toBe(true);
    expect(service.showDrafts()).toBe(false);
  });

  it('CR13_AC6_stays_production_if_health_fails', () => {
    const { service, call } = setup();
    call.error(new ProgressEvent('error'));
    expect(service.showDrafts()).toBe(false);
  });

  it.each([
    ['Production', false],
    ['production', false],
    ['UAT', true],
    ['Development', true],
  ])('CR13_AC3_AC4_%s shows drafts: %s', (environment, shows) => {
    const { service, call } = setup();
    call.flush({ status: 'ok', environment });
    expect(service.showDrafts()).toBe(shows);
  });
});
