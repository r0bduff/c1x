import { Component, Injector, afterNextRender, computed, inject, input, model, signal } from '@angular/core';
import type { Check, InputGroup, InputNotice, PlanDetail, PlanInput, ReferenceSnapshot, ValidationMessage } from '../api/models';
import { DraftSection } from '../drafts/draft-section';
import { commonSizesSample } from '../drafts/samples/common-sizes';
import { Length } from '../length/length';

type NumberInput = Extract<PlanInput, { type: 'number' }>;
type Values = Record<string, string>;

/** The shopping list's "Fix the problem under …" line names this panel too. */
export function settingsHeading(plan: PlanDetail | null): string {
  return 'Size your ' + (plan?.shortName || 'build');
}

/** The board's marks for a check that isn't passed: the icon and what a screen reader hears first (a failure is also a warning). */
const MARKS = { warn: { icon: '!', say: 'Warning: ' }, fail: { icon: '×', say: 'Warning: ' } } as const;

/** The engine's reserved catalogue value for "the person enters the sizes" (EP-Plan-Engine ST-04). */
const CUSTOM = 'custom';
/** The input types this panel draws. A repeating group has no control yet: no plan declares one. */
const DRAWN = new Set<PlanInput['type']>(['number', 'choice', 'bool', 'catalog-ref']);

/**
 * The plan's settings (EP-Plan-Page/ST-02): one control per input the plan declares, in its groups and order, with
 * its labels, help, limits and steps. Nothing here names a plan or an input. `values` is the page's one set of
 * current values (input key → text): the controls write it, the engine's answer fills it, and a hidden input is
 * never in it (PE-D10). Typed text goes in exactly as typed; the engine reads it (CLAUDE.md decision 3).
 */
@Component({
  selector: 'app-plan-settings',
  imports: [DraftSection, Length],
  templateUrl: './plan-settings.html',
  styleUrl: './plan-settings.css',
})
export class PlanSettings {
  readonly plan = input.required<PlanDetail>();
  protected readonly heading = computed(() => settingsHeading(this.plan()));
  readonly values = model<Values>({});
  /** The engine's text for a value, shown in its box in place of the value (`1 1/2` for `1.5`); + and − use the value. */
  readonly inputText = input<Values>({});
  /** The engine's notices from its latest answer, each shown under the input it names. */
  readonly notices = input<InputNotice[]>([]);
  /** The engine's errors from its latest answer, each shown under the input it names (ST-03 req 5). */
  readonly errors = input<ValidationMessage[]>([]);
  /** The latest answer's catalogue facts, shown under a catalogue select (CR-34). */
  readonly reference = input<ReferenceSnapshot | null>(null);
  /** The latest answer's checks; the ones that aren't passed show at the bottom of the panel (CR-11 req 3). */
  readonly checks = input<Check[]>([]);
  /** A paid plan before buying: the common sizes only, no steppers and no More options (CR-14 req 3). */
  readonly preview = input(false);
  protected readonly sample = commonSizesSample;

  private readonly injector = inject(Injector);
  /** Groups the person opened or closed; the rest follow `changed` (ST-02 req 4). */
  private readonly toggled = signal<Record<string, boolean>>({});
  /** The last stepper change, read out by screen readers. */
  protected readonly said = signal('');

  /** The plan's groups in its order, each with its shown inputs in their order; empty groups are left out. */
  protected readonly groups = computed(() => {
    const values = this.values();
    const inputs = [...this.plan().inputs].sort((a, b) => a.order - b.order);
    return this.plan()
      .groups.map((group) => ({
        group,
        inputs: inputs.filter((i) => i.group === group.name && DRAWN.has(i.type) && this.shown(i, values)),
      }))
      .filter((g) => g.inputs.length);
  });

  /** The plan's common sizes; null while it has none, so the draft section shows its sample (UAT only). */
  protected readonly commonSizes = computed(() => (this.plan().commonSizes.length ? this.plan().commonSizes : null));

  /** Every check that isn't passed, in the order sent, with its mark. */
  protected readonly warnings = computed(() =>
    this.checks().flatMap((check) => (check.status === 'ok' ? [] : [{ check, mark: MARKS[check.status] }])),
  );

  protected isOpen(group: InputGroup): boolean {
    return !group.collapsed || (this.toggled()[group.name] ?? this.changed(group));
  }

  protected toggle(group: InputGroup): void {
    this.toggled.update((t) => ({ ...t, [group.name]: !this.isOpen(group) }));
  }

  /** The text a control shows: its current value, else the plan's default. */
  protected text(i: PlanInput): string {
    return this.values()[i.key] ?? defaultText(i) ?? '';
  }

  protected noticesFor(i: PlanInput): InputNotice[] {
    return this.notices().filter((n) => n.inputKey === i.key);
  }

  protected errorsFor(i: PlanInput): ValidationMessage[] {
    return this.errors().filter((e) => e.inputKey === i.key);
  }

  protected options(i: Extract<PlanInput, { type: 'catalog-ref' }>) {
    return (this.plan().catalogs as Record<string, { id: string; displayName: string }[] | null>)[i.catalog] ?? [];
  }

  protected readonly custom = CUSTOM;

  /** A choice of two to four options draws as the design system's Segmented; more stay pills. */
  protected segmented(i: Extract<PlanInput, { type: 'choice' }>): boolean {
    return i.options.length >= 2 && i.options.length <= 4;
  }

  /** The catalogue facts for a chosen row; none for a custom size or a row the answer hasn't caught up with. */
  protected facts(i: PlanInput) {
    const row = this.reference()?.choices[i.key];
    return row && row.id === this.text(i) ? row : null;
  }

  /** The common size whose inputs are all the current values shows as pressed. */
  protected matches(inputs: Record<string, string>): boolean {
    return Object.entries(inputs).every(([key, value]) => {
      const input = this.plan().inputs.find((i) => i.key === key);
      return (this.values()[key] ?? (input && defaultText(input))) === value;
    });
  }

  /** A common size or a check's fix: sets exactly the inputs it lists, keeps every other value. */
  protected apply(inputs: Record<string, string>): void {
    const next: Values = { ...this.values(), ...inputs };
    for (const i of this.plan().inputs) if (!this.shown(i, next)) delete next[i.key];
    this.values.set(next);
  }

  /** Writes one value (undefined clears it) and drops every input that is now hidden (ST-02 req 3). */
  protected set(key: string, value: string | undefined): void {
    const next: Values = { ...this.values() };
    if (value === undefined) delete next[key];
    else next[key] = value;
    for (const i of this.plan().inputs) if (!this.shown(i, next)) delete next[i.key];
    this.values.set(next);
  }

  /** A typed value, sent exactly as typed when the box is left or Enter is pressed. */
  protected commit(i: PlanInput, text: string): void {
    if (this.values()[i.key] !== text) this.set(i.key, text);
  }

  protected atMin(i: NumberInput): boolean {
    return this.number(i) <= i.min;
  }

  protected atMax(i: NumberInput): boolean {
    return this.number(i) >= i.max;
  }

  /** + or −: one plan step, on the plan's step grid, never past its limits (ST-02 req 1.1). */
  protected step(i: NumberInput, direction: 1 | -1): void {
    if (direction > 0 ? this.atMax(i) : this.atMin(i)) {
      this.said.set(`${i.label} is at its ${direction > 0 ? 'maximum' : 'minimum'}`);
      return;
    }
    // The next grid point in the pressed direction; 1e-9 keeps a value already on the grid from counting as between.
    const at = (this.number(i) - i.min) / i.step;
    const steps = direction > 0 ? Math.floor(at + 1e-9) + 1 : Math.ceil(at - 1e-9) - 1;
    const next = Math.min(i.max, Math.max(i.min, i.min + steps * i.step));
    this.set(i.key, String(+next.toFixed(6))); // toFixed: 0.1-style steps would add float dust
    const limit = this.atMax(i) ? ', the maximum' : this.atMin(i) ? ', the minimum' : '';
    this.said.set(`${i.label} ${this.text(i)}${limit}`);
  }

  /** "+ Set a max": the stepper appears at the plan's default, else its minimum, and the box takes focus. */
  protected start(i: NumberInput): void {
    this.set(i.key, String(i.default ?? i.min));
    this.focusAfterRender(`value-${i.key}`);
  }

  /** ×: the optional value is gone, and focus goes back to "+ Set a max". */
  protected clear(i: NumberInput): void {
    this.set(i.key, undefined);
    this.focusAfterRender(`start-${i.key}`);
  }

  /** The stepper's starting point: the value when it is a plain number (the engine's own answers always are). */
  private number(i: NumberInput): number {
    const text = this.text(i).trim();
    // shortcut: typed text like "1 1/2" steps from the default until the engine's answer replaces it (ST-03).
    return text !== '' && Number.isFinite(Number(text)) ? Number(text) : (i.default ?? i.min);
  }

  /** An input not at its default, or with a notice, which keeps its collapsed group open so nothing is hidden. */
  private changed(group: InputGroup): boolean {
    const values = this.values();
    const noticed = new Set([...this.notices(), ...this.errors()].map((n) => n.inputKey));
    return this.plan().inputs.some(
      (i) => i.group === group.name && ((i.key in values && values[i.key] !== defaultText(i)) || noticed.has(i.key)),
    );
  }

  /** Not hidden by the plan's "shown when" rule, judged against `values`. */
  private shown(i: PlanInput, values: Values): boolean {
    const when = i.visibleWhen;
    if (!when) return true;
    const other = this.plan().inputs.find((o) => o.key === when.key);
    return (values[when.key] ?? (other && defaultText(other))) === when.value;
  }

  private focusAfterRender(id: string): void {
    afterNextRender(() => document.getElementById(id)?.focus(), { injector: this.injector });
  }
}

/** The plan's default for an input as text; none for an input with no default. */
export function defaultText(i: PlanInput): string | undefined {
  return i.type === 'repeating-group' || i.default === null ? undefined : String(i.default);
}
