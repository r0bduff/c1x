/**
 * The plan page's Finishing notes until the plan detail carries them (EP-Plan-Page/CR-13, SS-D18). The shape is the
 * `finishing` field EP-Plan-Engine/CR-27 adds to the plan detail: { title, text }. Delete the sample, and the interface
 * once the generated client has the field.
 */
export interface FinishingNote {
  title: string;
  text: string;
}

/** The board's three lines. Sample words only. */
export const FINISHING_SAMPLE: FinishingNote[] = [
  { title: 'Leave it bare.', text: "It's a storage rack, and the totes do the work." },
  { title: 'Smooth the edges.', text: 'Knock off sharp edges and splinters on the front uprights with sandpaper, where hands and totes rub.' },
  { title: 'Painting or sealing?', text: 'Let pressure-treated lumber dry out first, and do it before the totes go in.' },
];
