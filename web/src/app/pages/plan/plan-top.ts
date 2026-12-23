// What the top half of the plan page draws, worked out from the answers (EP-Plan-Page/CR-10). Nothing here names a plan.
import type { ConfigureResponse, PlanDetail, PlanSummary } from '../../api/models';
import { formatMoney } from '../../core/format-money';
import { areaName } from '../../plans/areas';
import { defaultText } from '../../settings/plan-settings';
import { ASSEMBLY_SAMPLE, LETTERS_SAMPLE, type LetterRow } from '../../drafts/samples/assembly';
import { GLANCE_SAMPLE } from '../../drafts/samples/glance';

type GlanceCellFact = NonNullable<ConfigureResponse['glance']>[number];

export interface GlanceCell extends GlanceCellFact {
  /** From a sample file, so it carries the "Sample" tag (SS-D18). */
  sample?: boolean;
}

/**
 * The glance strip in the board's order: Size, Holds, Time, Skill, then what the server sends as `glance` (a fact with a
 * key already here replaces it), then, outside production, the sample cells for the keys still missing.
 */
export function glanceCells(detail: PlanDetail | null, result: ConfigureResponse | null, drafts: boolean): GlanceCell[] {
  const cells: GlanceCell[] = [];
  const e = result?.extent;
  if (e) cells.push({ key: 'size', value: `${e.widthText} × ${e.heightText} × ${e.depthText}` });
  const singles = (result?.summary ?? []).flatMap((v) => (v.kind === 'single' ? [v] : []));
  const marked = singles.filter((v) => v.showInHolds);
  const fallback = singles.find((v) => v.unit === 'count') ?? singles[0];
  const holds = marked.length ? marked : fallback ? [fallback] : [];
  if (holds.length) cells.push({ key: 'holds', value: holds.map((v) => v.text + ' ' + v.label).join(' · ') });
  if (detail) cells.push({ key: 'time', value: detail.time }, { key: 'skill', value: detail.skillText });
  for (const fact of result?.glance ?? []) {
    const at = cells.findIndex((c) => c.key === fact.key);
    if (at >= 0) cells[at] = fact;
    else cells.push(fact);
  }
  if (drafts) cells.push(...GLANCE_SAMPLE.filter((s) => !cells.some((c) => c.key === s.key)).map((s) => ({ ...s, sample: true })));
  return cells;
}

/** One lettered part for "How it goes together": its name (what the parts of that letter share), how many, and the plan's sentence. */
export interface AssemblyRow extends LetterRow {
  text?: string;
}

/**
 * One name for the parts that share a letter. Parts of a kind are numbered or sided ("Upright 1, back", "Left rail, bay 2
 * row 1"): drop locations and keep the shared words. When a cut serves different jobs and no words match, name each job.
 */
export function commonName(names: string[]): string {
  const heads = names.map((n) => n.split(',')[0]);
  const words = heads.map((h) => h.split(' '));
  const same = words.every((w) => w.length === words[0].length);
  const text = same ? words[0].filter((w, i) => words.every((row) => row[i] === w)).join(' ') : '';
  return (text || [...new Set(heads)].join(' / ')).replace(/^./, (c) => c.toUpperCase());
}

/** The letters of the cut parts in letter order (A to Z, then AA), each once, with the count; reference parts have none. */
export function letterRows(result: ConfigureResponse | null): LetterRow[] {
  const names = new Map<string, string[]>();
  for (const p of result?.parts ?? []) if (p.role === 'cut' && p.letter) names.set(p.letter, [...(names.get(p.letter) ?? []), p.name]);
  return [...names]
    .map(([letter, all]) => ({ letter, name: commonName(all), count: all.length }))
    .sort((a, b) => a.letter.length - b.letter.length || a.letter.localeCompare(b.letter));
}

/**
 * The rows to draw and whether they are a sample. Live letters win. The plan's sentences are the response's `assembly`;
 * without it, outside production, the sample sentences (flagged by `noteSample`).
 */
export function assembly(result: ConfigureResponse | null, drafts: boolean) {
  const live = letterRows(result);
  const notes = result?.assembly ?? (drafts ? ASSEMBLY_SAMPLE : []);
  const base = live.length ? live : drafts ? LETTERS_SAMPLE : [];
  const rows: AssemblyRow[] = base.map((r) => ({ ...r, text: notes.find((n) => n.letters.includes(r.letter))?.text }));
  return { rows, sample: !live.length && rows.length > 0, noteSample: !result?.assembly && drafts };
}

/** The address's query for the design an answer built: defaults left out, unknown keys dropped (ST-04). The plan and build pages share it. */
export function designQuery(answer: ConfigureResponse | null, detail: PlanDetail | null): Record<string, string> {
  if (!answer || !detail) return {};
  return Object.fromEntries(
    Object.entries(answer.inputs).filter(([key, value]) => {
      const input = detail.inputs.find((i) => i.key === key);
      return input && value !== defaultText(input);
    }),
  );
}

/** The kicker over a plan's name: what it costs and where it belongs. */
export function kickerText(card: PlanSummary | undefined): string {
  if (!card) return '';
  const price = card.priceNowCents == null ? 'Free plan' : formatMoney(card.priceNowCents);
  return `${price} · ${areaName(card.area)}`;
}

/** The build page is live for this answer: it has captioned steps (uncaptioned ones aren't drawn, ST-02.AC8) and a board or sheet layout (EP-Builds-and-Guide ST-01 req 1, ST-11 req 5). */
export function buildLive(result: ConfigureResponse | null): boolean {
  return !!result && result.steps.some((s) => !!s.caption) && !!(result.boardLayout?.length || result.sheetLayout?.length);
}
