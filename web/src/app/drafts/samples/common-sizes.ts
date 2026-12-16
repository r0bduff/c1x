import type { CommonSize } from '../../api/models';

/** The Plan board's four tote wall sizes, drawn on UAT while a plan sends no `commonSizes` (CR-11, SS-D18). */
export const commonSizesSample: CommonSize[] = [
  { name: 'Closet', label: '3 x 4, 12 totes', inputs: { bays: '3', rows: '4' } },
  { name: 'Default', label: '4 x 5, 20 totes', inputs: { bays: '4', rows: '5' } },
  { name: 'Garage', label: '5 x 4, 20 totes', inputs: { bays: '5', rows: '4' } },
  { name: 'Basement', label: '5 x 5, 25 totes', inputs: { bays: '5', rows: '5' } },
];
