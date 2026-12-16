// EP-Home-and-About/ST-02: the About page and the coffee card, in a unit test. Layout and anchors are in e2e/about.spec.ts.
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { CoffeeCard } from '../../about/coffee-card';

describe('About', () => {
  async function open(): Promise<HTMLElement> {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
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

  it('ST02_AC2_no_tip_link_says_the_jar_opens_soon_and_has_no_button', async () => {
    const card = (await open()).querySelector('app-coffee-card')!;
    expect(card.textContent).toContain('The tip jar opens soon.');
    expect(card.querySelector('a')).toBeNull();
  });

  it('ST02_AC2_a_tip_link_gives_a_button_that_opens_it_in_a_new_tab', () => {
    const fixture = TestBed.createComponent(CoffeeCard);
    (fixture.componentInstance as unknown as { tipUrl: string }).tipUrl = 'https://tip.example/robert';
    fixture.detectChanges();
    const a = fixture.nativeElement.querySelector('a') as HTMLAnchorElement;
    expect(a.textContent).toBe('Buy me a coffee');
    expect(a.getAttribute('href')).toBe('https://tip.example/robert');
    expect(a.target).toBe('_blank');
    expect(a.rel).toContain('noopener');
    expect(fixture.nativeElement.textContent).not.toContain('The tip jar opens soon.');
  });

  it('ST02_AC3_the_coffee_card_has_the_coffee_anchor', async () => {
    expect((await open()).querySelector('#coffee')!.tagName).toBe('APP-COFFEE-CARD');
  });

  it('ST02_AC4_the_support_address_is_a_mail_link', async () => {
    const link = (await open()).querySelector('a.address') as HTMLAnchorElement;
    expect(link.getAttribute('href')).toBe('mailto:support@cutonce.build');
    expect(link.textContent).toBe('support@cutonce.build');
  });

  it('ST02_AC5_headings_run_h1_then_h2_and_no_placeholder_text', async () => {
    const page = await open();
    expect([...page.querySelectorAll('h1,h2,h3,h4')].map((h) => h.tagName)).toEqual(['H1', 'H2', 'H2']);
    expect([...page.querySelectorAll('h2')].map((h) => h.textContent)).toEqual([
      'Fueled by coffee.',
      'Questions or a plan idea?',
    ]);
    expect(page.textContent).not.toContain('[Your tip link]');
  });

  it('ST02_AC6_source_order_is_story_photo_coffee_questions', async () => {
    const order = [...(await open()).querySelector('main')!.children].map((e) => e.className.split(' ')[0] || e.tagName);
    expect(order).toEqual(['story-block', 'photo', 'coffee-slot', 'questions']);
  });
});
