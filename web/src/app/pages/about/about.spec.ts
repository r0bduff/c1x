// EP-Home-and-About/ST-02: the About page, in a unit test. Layout is in e2e/about.spec.ts.
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';

describe('About', () => {
  async function open(): Promise<HTMLElement> {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes)] });
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/about');
    return harness.routeNativeElement!;
  }

  it('ST02_AC1_is_routed_with_one_h1_and_the_story', async () => {
    const page = await open();
    expect(routes.find((r) => r.path === 'about')!.title).toBe('About · Cut Once');
    expect([...page.querySelectorAll('h1')].map((h) => h.textContent)).toEqual(['About']);
    expect(page.textContent).not.toContain('Measure twice');
    expect(page.querySelector('.story')!.textContent).toContain('C1X started with one wall of tote shelving');
    expect(page.querySelector('.sign-off')!.textContent).toBe('Thanks,Robert');
    expect(page.textContent).not.toContain('— Robert');
  });

  it('CR10_AC1_AC2_four_paragraphs_and_a_mail_link_for_robert', async () => {
    const page = await open();
    expect(page.querySelectorAll('.story').length).toBe(4);
    expect(page.querySelector('.story')!.textContent).toContain('so I built a prototype of the tool');
    expect(page.textContent).not.toContain('so I built the tool to do it.');
    expect(page.querySelectorAll('.story a').length).toBe(1);
    expect(page.querySelector('.story a')!.getAttribute('href')).toBe('mailto:robert@cutonce.build');
  });

  it('ST02_AC4_the_support_address_is_a_mail_link', async () => {
    const link = (await open()).querySelector('main a.btn') as HTMLAnchorElement;
    expect(link.getAttribute('href')).toBe('mailto:support@cutonce.build');
    expect(link.textContent).toBe('support@cutonce.build');
  });

  it('ST02_AC5_headings_run_h1_then_h2_and_no_placeholder_text', async () => {
    const page = await open();
    expect([...page.querySelectorAll('h1,h2,h3,h4')].map((h) => h.tagName)).toEqual(['H1', 'H2']);
    expect([...page.querySelectorAll('h2')].map((h) => h.textContent)).toEqual(['Questions or a plan idea?']);
    expect(page.textContent).not.toContain('[Your tip link]');
  });

  it('CR11_AC3_source_order_is_story_drawing_questions', async () => {
    const order = [...(await open()).querySelectorAll('main .head, main .wall, main .words, main .questions')].map((e) => e.className.split(' ')[0]);
    expect(order).toEqual(['head', 'wall', 'words', 'questions']);
  });
});
