import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { SupportForm } from './support-form';

describe('SupportForm', () => {
  afterEach(() => delete window.turnstile);

  it('ST05_AC1 a refusal shows the server\'s words, a network error the retry line, and each try gets a fresh token', async () => {
    let pass: (token: string) => void = () => {};
    const reset = vi.fn();
    window.turnstile = {
      render: (_el, options) => {
        pass = options['callback'] as typeof pass;
        return 'w';
      },
      reset,
      remove: vi.fn(),
    };
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SupportForm);
    await fixture.whenStable();
    http.expectOne('/api/v1/support/config').flush({ turnstileSiteKey: 'key' });
    http.expectOne('/api/v1/plans').flush([]);
    await new Promise((done) => setTimeout(done)); // the script promise
    const el = fixture.nativeElement as HTMLElement;
    const form = el.querySelector('form')!;
    const send = () => form.dispatchEvent(new Event('submit'));
    const problem = async () => {
      await fixture.whenStable();
      return el.querySelector('.problem')?.textContent?.trim();
    };

    pass('first');
    send();
    send(); // still sending: nothing more goes out
    const refused = http.expectOne('/api/v1/support');
    expect(refused.request.body.turnstileToken).toBe('first');
    refused.flush({ detail: "The spam check didn't pass. Try again." }, { status: 400, statusText: 'Bad Request' });
    expect(await problem()).toBe("The spam check didn't pass. Try again.");
    expect(reset).toHaveBeenCalledWith('w');

    send();
    const offline = http.expectOne('/api/v1/support');
    expect(offline.request.body.turnstileToken).toBeNull();
    offline.error(new ProgressEvent('error'));
    expect(await problem()).toBe("That didn't send. Try again.");
    expect(reset).toHaveBeenCalledTimes(1); // no token was used, so the running check isn't restarted
    http.verify();
  });

  it('DF013 ?message= starts the message box', async () => {
    const snapshot = { fragment: null, queryParamMap: convertToParamMap({ message: 'Tote wall, step 4' }) };
    TestBed.configureTestingModule({
      providers: [{ provide: ActivatedRoute, useValue: { snapshot } }, provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(SupportForm);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('textarea')!.value).toBe('Tote wall, step 4');
  });
});
