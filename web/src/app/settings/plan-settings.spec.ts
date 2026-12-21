// EP-Plan-Page/ST-02: settings built from the plan's inputs. The tote wall comes from the recorded API answers;
// the generic cases use a made-up plan. AC2's "names no tote-wall key or label" half is scripts/viewer-generic.test.mjs.
import { ComponentFixture, TestBed } from '@angular/core/testing';
import type { Check, ConfigureResponse, InputNotice, PlanDetail, PlanInput, ValidationMessage } from '../api/models';
import defaultJson from '../../testing/fixtures/tote-wall-default.json';
import overHeightJson from '../../testing/fixtures/tote-wall-over-height.json';
import detailJson from '../../testing/fixtures/tote-wall-plan.json';
import { HealthService } from '../core/health.service';
import { PlanSettings } from './plan-settings';

const build = defaultJson as unknown as ConfigureResponse;
const overHeight = overHeightJson as unknown as ConfigureResponse;
const toteWall = detailJson as unknown as PlanDetail;
/** The default build's checks with the one warning passed: nothing to show. */
const allOk: Check[] = build.checks.map((c) => ({ ...c, status: 'ok' as const }));

const base = { group: 'Main', help: null, visibleWhen: null } as const;
const num = { type: 'number', unit: 'in', optional: false } as const;
const madeUp: PlanDetail = {
  ...toteWall,
  id: 'made-up',
  name: 'Made-up plan',
  groups: [
    { name: 'Main', collapsed: false },
    { name: 'Extras', collapsed: true },
  ],
  catalogs: {
    totes: [{ ...toteWall.catalogs.totes![0], id: 'box-a', displayName: 'Box A (Shop)' }],
  },
  inputs: [
    { ...base, ...num, key: 'width', label: 'Width', order: 1, min: 10, max: 20, step: 0.5, default: 12, help: 'How wide.' },
    {
      ...base,
      type: 'choice',
      key: 'finish',
      label: 'Finish',
      order: 2,
      default: 'oil',
      options: [
        { value: 'oil', label: 'Oil' },
        { value: 'paint', label: 'Paint' },
      ],
    },
    { ...base, type: 'bool', key: 'feet', label: 'Feet', order: 3, default: false },
    { ...base, type: 'catalog-ref', key: 'box', label: 'Box', order: 4, catalog: 'totes', allowCustom: true, default: 'box-a' },
    {
      ...base,
      ...num,
      key: 'boxSize',
      label: 'Box size',
      order: 5,
      min: 1,
      max: 9,
      step: 1,
      default: 4,
      visibleWhen: { key: 'box', value: 'custom' },
    },
    { ...base, ...num, key: 'limit', label: 'Limit', order: 6, min: 30, max: 90, step: 1, default: null, optional: true },
    { ...base, type: 'bool', key: 'glue', label: 'Glue', group: 'Extras', order: 7, default: true },
  ],
};

describe('PlanSettings', () => {
  let fixture: ComponentFixture<PlanSettings>;
  let el: HTMLElement;

  function show(
    plan: PlanDetail,
    values: Record<string, string> = {},
    notices: InputNotice[] = [],
    { drafts = false }: { drafts?: boolean } = {},
  ) {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [{ provide: HealthService, useValue: { showDrafts: () => drafts } }] });
    fixture = TestBed.createComponent(PlanSettings);
    fixture.componentRef.setInput('plan', plan);
    fixture.componentRef.setInput('values', values);
    fixture.componentRef.setInput('notices', notices);
    fixture.componentRef.setInput('reference', build.reference);
    fixture.detectChanges();
    el = fixture.nativeElement;
  }
  const values = () => fixture.componentInstance.values();
  const text = (e: Element | null) => e!.textContent!.replace(/\s+/g, ' ').trim();
  const control = (key: string) => el.querySelector<HTMLElement>(`[data-key="${key}"]`);
  const box = (key: string) => el.querySelector<HTMLInputElement>(`#value-${key}`)!;
  const button = (name: string) =>
    [...el.querySelectorAll<HTMLButtonElement>('button')].find((b) => (b.getAttribute('aria-label') ?? text(b)) === name)!;
  const press = (name: string) => {
    button(name).click();
    fixture.detectChanges();
  };
  const type = (key: string, typed: string, how: 'change' | 'enter' = 'change') => {
    box(key).value = typed;
    box(key).dispatchEvent(how === 'change' ? new Event('change') : new KeyboardEvent('keydown', { key: 'Enter' }));
    fixture.detectChanges();
  };
  const pick = (key: string, value: string) => {
    const select = box(key);
    select.value = value;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  };
  const byKey = (plan: PlanDetail, key: string) => plan.inputs.find((i) => i.key === key)!;

  it('ST02_AC1 shows exactly the tote wall’s inputs, in its groups and order, with its labels, help and units', () => {
    show(toteWall, build.inputs);
    const shown = toteWall.groups.flatMap((g) =>
      toteWall.inputs.filter((i) => i.group === g.name && !i.visibleWhen).sort((a, b) => a.order - b.order),
    );

    expect([...el.querySelectorAll('legend')].map(text)).toEqual(toteWall.groups.map((g) => g.name));
    expect([...el.querySelectorAll('[data-key]')].map((c) => c.getAttribute('data-key'))).toEqual(shown.map((i) => i.key));
    expect([...el.querySelectorAll('.label')].map(text)).toEqual(shown.map((i) => i.label));
    expect([...el.querySelectorAll('.control .hint[id^="help-"]')].map(text)).toEqual(shown.filter((i) => i.help).map((i) => i.help));
    for (const i of shown.filter((i): i is Extract<PlanInput, { type: 'number' }> => i.type === 'number' && !i.optional)) {
      expect(text(control(i.key)!.querySelector('.stepper')).includes(' in')).toBe(i.unit === 'in');
      expect(box(i.key).value).toBe(build.inputs[i.key]);
    }
    // Collapsed groups start closed behind "More options".
    for (const [index, g] of toteWall.groups.entries()) {
      expect(el.querySelector<HTMLElement>(`#group-${index}`)!.hidden).toBe(g.collapsed);
    }
    expect(el.querySelectorAll('button.more')).toHaveLength(toteWall.groups.filter((g) => g.collapsed).length);
    expect(button('More options, Build').getAttribute('aria-expanded')).toBe('false');
  });

  it('ST02_AC2 each input type draws its control from a made-up plan', () => {
    show(madeUp);

    expect(box('width').getAttribute('inputmode')).toBe('decimal');
    expect(box('width').value).toBe('12');
    expect(button('Decrease Width')).toBeTruthy();
    expect(button('Increase Width')).toBeTruthy();
    expect(text(control('width')!.querySelector('.hint'))).toBe('How wide.');

    const segments = control('finish')!.querySelectorAll<HTMLButtonElement>('.segmented button');
    expect([...segments].map(text)).toEqual(['Oil', 'Paint']);
    expect([...segments].map((s) => s.getAttribute('aria-pressed'))).toEqual(['true', 'false']);

    const flag = control('feet')!.querySelector<HTMLInputElement>('input[role="switch"]')!;
    expect(flag.checked).toBe(false);

    expect([...(box('box') as unknown as HTMLSelectElement).options].map((o) => o.text)).toEqual(['Box A (Shop)', 'Custom size']);
    expect(text(control('limit')!.querySelector('button.set'))).toBe('+ Set a max');

    // Choosing writes the shared values; nothing else changes.
    control('finish')!.querySelectorAll<HTMLButtonElement>('.segmented button')[1].click();
    flag.click();
    fixture.detectChanges();
    expect(values()).toEqual({ finish: 'paint', feet: 'true' });
  });

  it('ST02_AC3 + and − move by the plan’s step and stop at its limits, disabled and announced there', () => {
    show(madeUp, { width: '19' });
    const said = () => text(el.querySelector('[aria-live]'));

    press('Increase Width');
    expect(values()['width']).toBe('19.5');
    expect(said()).toBe('Width 19.5');
    press('Increase Width');
    expect(values()['width']).toBe('20');
    expect(button('Increase Width').getAttribute('aria-disabled')).toBe('true');
    expect(said()).toBe('Width 20, the maximum');
    press('Increase Width');
    expect(values()['width']).toBe('20');
    expect(said()).toBe('Width is at its maximum');

    fixture.componentRef.setInput('values', { width: '10.5' });
    fixture.detectChanges();
    expect(button('Decrease Width').getAttribute('aria-disabled')).toBe('false');
    press('Decrease Width');
    expect(values()['width']).toBe('10');
    expect(button('Decrease Width').getAttribute('aria-disabled')).toBe('true');
    expect(said()).toBe('Width 10, the minimum');

    // A value between steps moves to the next step in the pressed direction, never past it.
    for (const [from, name, to] of [
      ['12.26', 'Increase Width', '12.5'],
      ['12.74', 'Decrease Width', '12.5'],
    ]) {
      fixture.componentRef.setInput('values', { width: from });
      fixture.detectChanges();
      press(name);
      expect(values()['width'], `${from} ${name}`).toBe(to);
    }

    // The tote wall's Bays, by its own step and limit.
    const bays = byKey(toteWall, 'bays') as Extract<PlanInput, { type: 'number' }>;
    show(toteWall, build.inputs);
    for (let n = Number(build.inputs['bays']); n < bays.max + 2; n++) press(`Increase ${bays.label}`);
    expect(values()['bays']).toBe(String(bays.max));
  });

  it('ST02_AC4 typed text goes into the values unchanged; the box then shows what the engine used, with its notice', () => {
    const gap = byKey(toteWall, 'gap');
    for (const [typed, how] of [
      ['1 1/2', 'change'],
      ['1.5', 'enter'],
      ['3/4', 'change'],
      ['abc', 'enter'],
    ] as const) {
      show(toteWall, build.inputs);
      expect(() => type('gap', typed, how)).not.toThrow();
      expect(values()['gap']).toBe(typed);
      expect(box('gap').value).toBe(typed); // never blanked while the engine answers

      // The engine's answer (ST-03 puts it here): the value it used, and a notice when it changed what was typed.
      const used = typed === '3/4' ? '0.75' : '1.5';
      const notices: InputNotice[] =
        typed === 'abc'
          ? [{ inputKey: 'gap', kind: 'invalid', message: `${gap.label}: isn't a number`, rawValue: 'abc', usedValue: used }]
          : [];
      fixture.componentRef.setInput('values', { ...build.inputs, gap: used });
      fixture.componentRef.setInput('notices', notices);
      fixture.detectChanges();
      expect(box('gap').value).toBe(used);
      expect([...control('gap')!.querySelectorAll('.notice')].map(text)).toEqual(notices.map((n) => n.message));
    }
  });

  it('ST02_AC5 Custom shows the custom measurements; a named tote hides them and drops them from the values', () => {
    show(toteWall, build.inputs);
    const tote = byKey(toteWall, 'tote');
    const custom = toteWall.inputs.filter((i) => i.visibleWhen?.key === tote.key);
    const keys = () => [...el.querySelectorAll('[data-key]')].map((c) => c.getAttribute('data-key'));
    expect(custom.length).toBeGreaterThan(0);
    expect(keys()).not.toContain(custom[0].key);

    pick(tote.key, 'custom');
    expect(values()[tote.key]).toBe('custom');
    expect(keys()).toEqual(expect.arrayContaining(custom.map((i) => i.key)));
    expect(custom.map((i) => box(i.key).value)).toEqual(custom.map((i) => String((i as { default: unknown }).default)));
    press(`Increase ${custom[0].label}`);
    expect(values()[custom[0].key]).toBeDefined();

    pick(tote.key, build.inputs[tote.key]);
    for (const i of custom) {
      expect(keys()).not.toContain(i.key);
      expect(Object.keys(values())).not.toContain(i.key);
    }
  });

  it('CR11_AC8 the line under the catalogue choice is the response’s facts and note; a custom size shows none', () => {
    const chosen = build.reference.choices['tote'];
    expect(chosen.id).toBe(build.inputs['tote']);
    show(toteWall, build.inputs);
    const facts = () => text(control('tote')!.querySelector('.facts'));
    const note = () => control('tote')!.querySelector('.facts + .hint');
    expect(facts()).toBe(chosen.facts.map((f) => `${f.label} ${f.text}`).join(' · '));
    expect(facts()).toBe('Rim width 20 1/4" · Depth 30" · Height with lid 14 1/2"');
    expect(text(note())).toBe('Measured from a real tote');

    fixture.componentRef.setInput('reference', { ...build.reference, choices: { tote: { ...chosen, note: null } } });
    fixture.detectChanges();
    expect(note()).toBeNull();

    pick('tote', 'custom');
    expect(control('tote')!.querySelector('.facts')).toBeNull();
  });

  describe('CR-11 size panel', () => {
    const noSizes: PlanDetail = { ...toteWall, commonSizes: [], shortName: undefined };
    const sizes = () => [...el.querySelectorAll<HTMLButtonElement>('.size')];
    const withChecks = (checks: Check[]) => {
      fixture.componentRef.setInput('checks', checks);
      fixture.detectChanges();
    };

    it('CR11_AC1 no commonSizes: UAT draws the sample with its tag, production draws nothing', () => {
      show(noSizes, build.inputs, [], { drafts: true });
      expect(sizes().map(text)).toEqual(['Closet3 x 4, 12 totes', 'Default4 x 5, 20 totes', 'Garage5 x 4, 20 totes', 'Basement5 x 5, 25 totes']);
      expect(text(el.querySelector('[role=note]'))).toBe('Sample');

      show(noSizes, build.inputs);
      expect(el.querySelector('.sizes')).toBeNull();
      expect(el.querySelector('.size-grid')).toBeNull();
      expect(text(el.querySelector('h2'))).toBe('Size your build');
    });

    it('CR11_AC2 a common size sets exactly its inputs, keeps the rest, and shows pressed when they match', () => {
      show(toteWall, { ...build.inputs, gap: '2', mounting: 'wall' });
      expect(el.querySelector('[role=note]')).toBeNull(); // live sizes carry no tag
      expect(text(el.querySelector('#sizes-label'))).toBe('Start from a common size');
      press('Closet, 3 x 4, 12 totes');
      expect(values()).toEqual({ ...build.inputs, gap: '2', mounting: 'wall', bays: '3', rows: '4' });
      expect(sizes().map((s) => s.getAttribute('aria-pressed'))).toEqual(['true', 'false', 'false', 'false']);
      press('Garage, 5 x 4, 20 totes');
      expect(values()).toEqual({ ...build.inputs, gap: '2', mounting: 'wall', bays: '5', rows: '4' });
      expect(sizes().map((s) => s.getAttribute('aria-pressed'))).toEqual(['false', 'false', 'true', 'false']);
    });

    it('CR11_AC3 a failing check shows its title and detail, in the order sent, after the controls', () => {
      show(toteWall, overHeight.inputs);
      withChecks(overHeight.checks);
      const rows = [...el.querySelectorAll('.warning')];
      expect(rows.map((r) => text(r.querySelector('.warning-title')))).toEqual([
        'Warning: Top row needs a step stool',
        'Warning: Too tall for your ceiling',
      ]);
      expect(text(rows[1].querySelector('.hint'))).toBe('12 1/2" over');
      expect(text(rows[1].querySelector('.badge'))).toBe('×');
      expect(text(rows[0].querySelector('.badge'))).toBe('!');
      expect(el.querySelector('.control:last-of-type')!.compareDocumentPosition(rows[0]) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    });

    it('CR11_AC4 with nothing to warn about there is no list and no empty box', () => {
      show(toteWall, build.inputs);
      withChecks(allOk);
      expect(el.querySelector('.warnings')).toBeNull();
      expect(el.querySelector('.warning')).toBeNull();
    });

    it('CR11_AC5 a fix pill sets the fix’s inputs; a check without a fix has no sentence or pill', () => {
      show(toteWall, overHeight.inputs);
      withChecks(overHeight.checks);
      const rows = [...el.querySelectorAll('.warning')];
      expect(rows[0].querySelector('button, .fix-text')).toBeNull();
      expect(text(rows[1].querySelector('.fix-text'))).toBe('Drop to 4 rows to clear your 72" ceiling.');
      press('Drop a row');
      expect(values()).toEqual({ ...overHeight.inputs, rows: '4' });
    });

    it('CR11_AC6 a choice of two options draws as Segmented with the current one pressed; five or more stay pills', () => {
      show(toteWall, { ...build.inputs, mounting: 'wall' });
      const mounting = control('mounting')!;
      expect([...mounting.querySelectorAll('.segmented button')].map(text)).toEqual(['Free-standing, braced', 'Screwed to the wall']);
      expect([...mounting.querySelectorAll('.segmented button')].map((b) => b.getAttribute('aria-pressed'))).toEqual(['false', 'true']);
      (mounting.querySelectorAll('.segmented button')[0] as HTMLButtonElement).click();
      expect(values()['mounting']).toBe('freestanding');

      const five = {
        ...madeUp,
        inputs: madeUp.inputs.map((i) =>
          i.key === 'finish' && i.type === 'choice'
            ? { ...i, options: ['a', 'b', 'c', 'd', 'e'].map((v) => ({ value: v, label: v })) }
            : i,
        ),
      } as PlanDetail;
      show(five);
      expect(control('finish')!.querySelector('.segmented')).toBeNull();
      expect(control('finish')!.querySelectorAll('[role="radiogroup"] input')).toHaveLength(5);
    });

    it('CR11_AC7 a failing input’s error stays under the input and not in the warnings list', () => {
      show(toteWall, build.inputs);
      const error: ValidationMessage = { severity: 'error', code: 'X', message: 'Too many bays', inputKey: 'bays' } as ValidationMessage;
      fixture.componentRef.setInput('errors', [error]);
      withChecks(allOk);
      expect(text(control('bays')!.querySelector('.error'))).toBe('Too many bays');
      expect(el.querySelector('.warnings')).toBeNull();
    });

    it('CR11 a collapsed group’s button names the group, so two of them don’t read alike', () => {
      show(madeUp);
      expect(button('More options, Extras').textContent!.trim()).toBe('More options');
    });
  });

  it('ST02_AC6 an optional number starts as "+ Set a max", opens at the plan’s start value, and × removes it', () => {
    for (const plan of [toteWall, madeUp]) {
      const optional = plan.inputs.find((i) => i.type === 'number' && i.optional) as Extract<PlanInput, { type: 'number' }>;
      show(plan);
      expect(el.querySelector(`#value-${optional.key}`)).toBeNull();

      press('+ Set a max');
      TestBed.tick(); // focus moves after render
      expect(values()[optional.key]).toBe(String(optional.default ?? optional.min));
      expect(box(optional.key).value).toBe(String(optional.default ?? optional.min));
      expect(document.activeElement).toBe(box(optional.key));

      press(`Clear ${optional.label}`);
      TestBed.tick();
      expect(optional.key in values()).toBe(false);
      expect(document.activeElement).toBe(button('+ Set a max'));
    }
  });

  it('ST02_AC7 a collapsed group starts closed, opens when pressed, and starts open when a value in it is changed', () => {
    show(madeUp);
    const more = () => button('More options, Extras');
    const extras = () => el.querySelector<HTMLElement>(`#${more().getAttribute('aria-controls')}`)!;
    expect(more().getAttribute('aria-expanded')).toBe('false');
    expect(extras().hidden).toBe(true);
    press('More options, Extras');
    expect(more().getAttribute('aria-expanded')).toBe('true');
    expect(extras().hidden).toBe(false);
    expect(control('glue')).toBeTruthy();
    press('More options, Extras');
    expect(extras().hidden).toBe(true);

    show(madeUp, { glue: 'true' }); // at its default: still closed
    expect(extras().hidden).toBe(true);
    show(madeUp, { glue: 'false' });
    expect(more().getAttribute('aria-expanded')).toBe('true');
    expect(extras().hidden).toBe(false);

    // A value the engine threw away comes back at the default with a notice: the group opens so the notice shows.
    const notice: InputNotice = { inputKey: 'glue', kind: 'invalid', message: 'Glue: not yes or no', rawValue: 'maybe', usedValue: 'true' };
    show(madeUp, { glue: 'true' }, [notice]);
    expect(extras().hidden).toBe(false);
    expect(text(control('glue')!.querySelector('.notice'))).toBe(notice.message);
  });
});
