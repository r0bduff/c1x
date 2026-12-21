import type { PlanDetail } from '../../api/models';

/** The board's three lines. Sample words only. */
export const FINISHING_SAMPLE: NonNullable<PlanDetail['finishing']> = [
  { title: 'Leave it bare.', text: "It's a storage rack, and the totes do the work." },
  { title: 'Smooth the edges.', text: 'Knock off sharp edges and splinters on the front uprights with sandpaper, where hands and totes rub.' },
  { title: 'Painting or sealing?', text: 'Let pressure-treated lumber dry out first, and do it before the totes go in.' },
];
