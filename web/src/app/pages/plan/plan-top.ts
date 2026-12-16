// What the top half of the plan page draws, worked out from the answers (EP-Plan-Page/CR-10). Nothing here names a plan.
import type { ConfigureResponse, PlanDetail } from '../../api/models';
import { ASSEMBLY_SAMPLE, type AssemblyNote, LETTERS_SAMPLE, type LetterRow } from '../../drafts/samples/assembly';
import { GLANCE_SAMPLE, type GlanceFact } from '../../drafts/samples/glance';

/** The configure response, plus the fields EP-Plan-Engine/CR-27 adds before the generated client has them. */
export type Answer = ConfigureResponse & { glance?: GlanceFact[]; assembly?: AssemblyNote[] };

export interface GlanceCell extends GlanceFact {
  /** From a sample file, so it carries the "Sample" tag (SS-D18). */
  sample?: boolean;
}

/**
 * The glance strip in the board's order: Size, Holds, Time, Skill, then what the server sends as `glance` (a fact with a
 * key already here replaces it), then, outside production, the sample cells for the keys still missing.
 */
export function glanceCells(detail: PlanDetail | null, result: Answer | null, drafts: boolean): GlanceCell[] {
  const cells: GlanceCell[] = [];
  const e = result?.extent;
  if (e) cells.push({ key: 'size', value: `${e.widthText} × ${e.heightText} × ${e.depthText}` });
  // The plan's own marks for this cell come with CR-27; until then, a count (Size already shows the lengths) or the first single.
  const singles = (result?.summary ?? []).flatMap((v) => (v.kind === 'single' ? [v] : []));
  const holds = singles.find((v) => v.unit === 'count') ?? singles[0];
  if (holds) cells.push({ key: 'holds', value: `${holds.text} ${holds.label}` });
  if (detail) cells.push({ key: 'time', value: detail.time }, { key: 'skill', value: detail.skillText });
  for (const fact of result?.glance ?? []) {
    const at = cells.findIndex((c) => c.key === fact.key);
    if (at >= 0) cells[at] = fact;
    else cells.push(fact);
  }
  if (drafts) cells.push(...GLANCE_SAMPLE.filter((s) => !cells.some((c) => c.key === s.key)).map((s) => ({ ...s, sample: true })));
  return cells;
}

/** One lettered part for "How it goes together": its name (the first part's), how many, and the plan's sentence. */
export interface AssemblyRow extends LetterRow {
  text?: string;
}

/** The letters of the cut parts in letter order (A to Z, then AA), each once, with the count; reference parts have none. */
export function letterRows(result: Answer | null): LetterRow[] {
  const rows = new Map<string, LetterRow>();
  for (const p of result?.parts ?? []) {
    if (p.role !== 'cut' || !p.letter) continue;
    const row = rows.get(p.letter);
    if (row) row.count++;
    else rows.set(p.letter, { letter: p.letter, name: p.name, count: 1 });
  }
  return [...rows.values()].sort((a, b) => a.letter.length - b.letter.length || a.letter.localeCompare(b.letter));
}

/**
 * The rows to draw and whether they are a sample. Live letters win. The plan's sentences are the response's `assembly`;
 * without it, outside production, the sample sentences (flagged by `noteSample`).
 */
export function assembly(result: Answer | null, drafts: boolean) {
  const live = letterRows(result);
  const notes = result?.assembly ?? (drafts ? ASSEMBLY_SAMPLE : []);
  const base = live.length ? live : drafts ? LETTERS_SAMPLE : [];
  const rows: AssemblyRow[] = base.map((r) => ({ ...r, text: notes.find((n) => n.letters.includes(r.letter))?.text }));
  return { rows, sample: !live.length && rows.length > 0, noteSample: !result?.assembly && drafts };
}

/** The build page is live for this answer: its steps have captions and it has a board layout (EP-Builds-and-Guide ST-01 req 1). */
export function buildLive(result: ConfigureResponse | null): boolean {
  return !!result && result.steps.length > 0 && result.steps.every((s) => !!s.caption) && result.boardLayout.length > 0;
}
