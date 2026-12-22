import type { PlanDetail } from '../../api/models';

/** The price in cents for the UAT draft page that borrows a free plan. */
export const PAID_SAMPLE_PRICE_CENTS = 1000;

export const PRICE_NOTES_SAMPLE: string[] = ['Half off until the first build is done'];

export const CAUTION_SAMPLE: NonNullable<PlanDetail['caution']> = {
  title: 'Check first',
  items: ['The wall needs studs you can screw into, 16 in apart.', 'Measure the wall before you cut: the plan is sized to it.'],
};

export const INCLUDES_SAMPLE: PlanDetail['includes'] = [
  { figure: '28', text: 'parts in 9 kinds, lettered to the exploded view' },
  { figure: '14', text: 'build steps, each one played in the 3D model' },
  { figure: '6', text: 'boards to buy, plus glue and screws' },
  { figure: '$120', text: 'for the wood and hardware at this size' },
];
