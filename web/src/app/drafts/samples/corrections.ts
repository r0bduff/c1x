/**
 * The corrections list the Corrections page reads (EP-Site-Shell/CR-14, SS-D18). The 0.7.0 money epic defines the real
 * field; until the generated client has it, this hand-made shape and sample stand in. Delete both then.
 */
export interface Correction {
  /** ISO date the fix was written down, e.g. 2026-12-01. */
  date: string;
  /** What changed, the sizes it affects, and what to do if parts are already cut. */
  text: string;
}

export interface PlanCorrections {
  planName: string;
  /** The plan's page, or null while the plan has none. */
  path: string | null;
  corrections: Correction[];
}

/** The board's entries: three plans, none with a correction yet. */
export const correctionsSample: PlanCorrections[] = [
  { planName: 'Tote storage wall', path: '/tote-wall', corrections: [] },
  { planName: 'Power tool and battery wall', path: null, corrections: [] },
  { planName: 'File cabinet workbench', path: null, corrections: [] },
];

/** Newest first, so the latest fix leads each plan's list. */
export function newestFirst(corrections: Correction[]): Correction[] {
  return [...corrections].sort((a, b) => b.date.localeCompare(a.date));
}
